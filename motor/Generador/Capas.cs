namespace OpenArsenal.Motor.Generador
{
	/// <summary>Lectores y filtros pequeños de las capas del generador: la rejilla (DAT_004ca1c0), la capa de zonas (DAT_004ca1c4) y la lista de zonas
	/// (DAT_004ca100, un nodo por zona con su celda inicial, su tamaño y un byte +4).</summary>
	public static class Capas
	{
		/// <summary>FUN_00431eb3: deja en cada palabra de la capa de zonas solo los bits de <paramref name="mascara"/>.</summary>
		public static void FiltrarZonas(Mundo m, int mascara)
		{
			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
					m.Zonas.Y(x, y, mascara);
		}

		/// <summary>FUN_00431f07: el nodo de la zona de la celda (el número de zona = su byte bajo; la zona 0 es el nodo vacío que abre la lista).</summary>
		public static (int X, int Y, int Tamano, int Marca) NodoDeZona(Mundo m, int x, int y)
		{
			var z = m.Zonas.Cruda(x, y) & 0xff;
			if (z == 0 || z > m.Zonas.Lista.Count)
				return (0, 0, 0, 0);
			var n = m.Zonas.Lista[z - 1];
			return (n.X, n.Y, n.Tamano, 0);
		}

		/// <summary>FUN_00431f56: false si la zona no tiene marca y su tamaño es menor de 0x191.</summary>
		public static bool ZonaValida(Mundo m, int x, int y)
		{
			var n = NodoDeZona(m, x, y);
			return !(n.Marca == 0 && n.Tamano < 0x191);
		}

		/// <summary>FUN_00431f7a: el tamaño de la zona de la celda.</summary>
		public static int TamanoDeZona(Mundo m, int x, int y) => NodoDeZona(m, x, y).Tamano;

		/// <summary>FUN_00432018: ¿la celda es de la zona de agua mayor (DAT_004c9954)?</summary>
		public static bool EsMar(Mundo m, int x, int y) => (m.Zonas.Cruda(x, y) & 0xff) == m.Zonas.Mar;

		/// <summary>FUN_00435ce7: el bit alto de la palabra de zona de la celda.</summary>
		public static int BitAltoDeZona(Mundo m, int x, int y) => m.Zonas.Cruda(x, y) >> 15;

		/// <summary>FUN_00435d0b: ¿el tile (byte bajo de la rejilla) de la celda está en el conjunto de la mina (0x4c8e28)?</summary>
		public static bool TileDeMina(Mundo m, int x, int y) => Partida.TileDeMina(m.CeldaCruda(x, y) & 0xff);

		/// <summary>FUN_00435d3a: con la celda de referencia (rx, ry) que no sea de costa, ¿el tile de (x, y) es de agua de barco (0x4c8c58) o de costa?</summary>
		public static bool AguaOCostaJuntoA(Mundo m, int x, int y, int rx, int ry)
		{
			if (Logica.Construccion.Colocacion.EsCosta(m.CeldaCruda(rx, ry) & 0xff))
				return false;
			var t = m.CeldaCruda(x, y) & 0xff;
			return m.PasableTile(0x13, t) || Logica.Construccion.Colocacion.EsCosta(t);
		}

		static int Banda(Mundo m, int x, int y) => Logica.Terreno.TerrenoMutable.Banda(m.Celda(x, y) & 0xff);

		static (int X, int Y) Direccion(int d) => ((sbyte)Infra.DatosInfra.Direcciones4[2 * d], (sbyte)Infra.DatosInfra.Direcciones4[2 * d + 1]);

		/// <summary>FUN_0043c415: la primera dirección (0–3) en que, a 1…39 pasos de (x, y), la banda del terreno es menor de 4 (agua); 4 si ninguna.</summary>
		public static int DireccionAlAgua(Mundo m, int x, int y)
		{
			for (var k = 1; k < 0x28; k++)
				for (var d = 0; d < 4; d++)
				{
					var (dx, dy) = Direccion(d);
					if (Banda(m, dx * k + x, dy * k + y) < 4)
						return d;
				}

			return 4;
		}

		/// <summary>FUN_0043c463: la primera dirección (0–3) en que, a 1…3 pasos de (x, y), el terreno es de banda menor que el de la celda; 4 si ninguna.</summary>
		public static int DireccionMasBaja(Mundo m, int x, int y)
		{
			var b = Banda(m, x, y);
			for (var k = 1; k < 4; k++)
				for (var d = 0; d < 4; d++)
				{
					var (dx, dy) = Direccion(d);
					if (Banda(m, dx * k + x, dy * k + y) < b)
						return d;
				}

			return 4;
		}

		/// <summary>FUN_0043cd69: la suma de las bandas del rectángulo (x0, y0)–(x1, y1), ambos incluidos.</summary>
		public static int SumaDeBandas(Mundo m, int x0, int y0, int x1, int y1)
		{
			var suma = 0;
			for (var y = y0; y <= y1; y++)
				for (var x = x0; x <= x1; x++)
					suma += Banda(m, x, y);
			return suma;
		}

		/// <summary>El último índice de la espiral (DAT_004c9978) de cada uno de los ocho anillos (DAT_004c9848, de 12 en 12 bytes); el del anillo 2 es DAT_004c9860, el radio que fija el generador (24 al arrancar).</summary>
		static readonly int[] FinDeAnillo = { 0, 8, 24, 48, 80, 120, 168, 224 };

		/// <summary>FUN_004392c3: las dos capas de costes del generador. <paramref name="coste2"/> (DAT_004ca1d0) = banda del tile − 4 (con signo);
		/// <paramref name="coste"/> (DAT_004ca1cc) = el anillo (0–7; 8 si ninguno) en que aparece, siguiendo la espiral, la primera celda de la zona de agua mayor.</summary>
		public static void CalcularCostes(Mundo m, out byte[] coste, out sbyte[] coste2, int radio = 24)
		{
			coste = new byte[m.Ancho * m.Alto];
			coste2 = new sbyte[m.Ancho * m.Alto];
			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
				{
					var i = y * m.Ancho + x;
					coste2[i] = (sbyte)(Logica.Terreno.TerrenoMutable.Banda(m.CeldaCruda(x, y) & 0xff) - 4);
					var s = 0;
					var k = 0;
					for (; k < 8; k++)
					{
						var fin = k == 2 ? (short)radio : FinDeAnillo[k];
						var hallada = false;
						for (; s <= fin; s++)
						{
							var (dx, dy) = Logica.Terreno.Espiral.Celdas[s];
							if (EsMar(m, dx + x, dy + y))
							{
								hallada = true;
								break;
							}
						}

						if (hallada)
							break;
					}

					coste[i] = (byte)k;
				}
		}

		/// <summary>FUN_00437e82: marca con 0x100 la zona de alrededor (los índices 0…<paramref name="radio"/> de la espiral) de cada celda de tile 0x71, 0x74, 0x78 o 0x72.
		/// Con un radio negativo no hace nada.</summary>
		public static void MarcarZonasDeBunker(Mundo m, int radio)
		{
			radio = (short)radio;
			if (radio < 0)
				return;
			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
				{
					if (System.Array.IndexOf(TilesDeBunker, m.CeldaCruda(x, y) & 0xff) < 0)
						continue;
					for (var k = 0; k <= radio; k++)
						m.Zonas.Poner(x + Logica.Terreno.Espiral.Celdas[k].X, y + Logica.Terreno.Espiral.Celdas[k].Y, 0x100);
				}
		}

		static readonly int[] TilesDeBunker = { 0x71, 0x74, 0x78, 0x72 };
		static readonly int[] TilesDeRampa = { 0x4a, 0x4d, 0x50, 0x53 };

		/// <summary>FUN_00437f66: marca con 0x400 el entorno (índices 0…<paramref name="radio"/> de la espiral) de cada celda con la marca 0x800 de la zona.</summary>
		public static void MarcarZonasCosteras(Mundo m, int radio)
		{
			radio = (short)radio;
			if (radio < 0)
				return;
			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
				{
					if ((m.Zonas.Cruda(x, y) & 0x800) == 0)
						continue;
					for (var k = 0; k <= radio; k++)
						m.Zonas.Poner(x + Logica.Terreno.Espiral.Celdas[k].X, y + Logica.Terreno.Espiral.Celdas[k].Y, 0x400);
				}
		}

		/// <summary>FUN_00437ff4: por cada celda de tile de rampa (0x4a, 0x4d, 0x50, 0x53) suma al coste (DAT_004ca1cc) de su entorno el anillo − 4: anillos 0–3
		/// de la espiral (índices 0, 1…8, 9…24, 25…48).</summary>
		public static void AjustarCostePorRampas(Mundo m, byte[] coste, int radio = 24)
		{
			int[] fin = { 0, 8, (short)radio, 48 };
			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
				{
					if (System.Array.IndexOf(TilesDeRampa, m.CeldaCruda(x, y) & 0xff) < 0)
						continue;
					var inicio = 0;
					for (var k = 0; k < 4; k++)
					{
						if (inicio > fin[k])
							continue;
						for (var s = inicio; s <= fin[k]; s++)
						{
							var cx = x + Logica.Terreno.Espiral.Celdas[s].X;
							var cy = y + Logica.Terreno.Espiral.Celdas[s].Y;
							cx = cx < 0 ? cx + m.Ancho : cx >= m.Ancho ? cx - m.Ancho : cx;
							cy = cy < 0 ? cy + m.Alto : cy >= m.Alto ? cy - m.Alto : cy;
							coste[cy * m.Ancho + cx] = (byte)(coste[cy * m.Ancho + cx] + k - 4);
						}

						inicio = fin[k] + 1;
					}
				}
		}
	}
}
