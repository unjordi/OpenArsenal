namespace OpenArsenal.Motor.Generador
{
	/// <summary>Piezas del generador de mapas que arman los ríos (clase RiverObj del exe, zona 0x43c…–0x43d…) y que solo miran las rejillas.</summary>
	public static class Rio
	{
		/// <summary>FUN_0043cd69: la suma de las bandas de los tiles (FUN_004320b1) del rectángulo [x1, x2] × [y1, y2] (celdas envueltas una vez).</summary>
		public static int SumaBandas(IRejillasMuelle r, int x1, int y1, int x2, int y2)
		{
			var suma = 0;
			for (var y = y1; y <= y2; y++)
				for (var x = x1; x <= x2; x++)
					suma += r.Banda(x, y) & 0xff;
			return suma;
		}

		/// <summary>FUN_0043cda2: sube por el relieve desde (x, y): con la ventana de lado 2·<paramref name="radio"/> + 1 mueve la celda un paso en la
		/// dirección (derecha 0, abajo 1, izquierda 2, arriba 3) que más aumenta la suma de bandas, sin volver sobre el paso anterior ni entrar a una
		/// celda con alguno de los bits 0xf000 de la rejilla, hasta que ningún paso la aumenta. Cada valor candidato conserva el de la vuelta anterior
		/// cuando su dirección no se calcula (la opuesta al paso o una celda ocupada).</summary>
		public static (int X, int Y) Subir(IRejillasMuelle r, int x, int y, int radio)
		{
			int w = r.Ancho, h = r.Alto;
			var actual = (uint)SumaBandas(r, x - radio, y - radio, x + radio, y + radio);
			var dir = 4;
			uint izq = 0, der = 0, arr = 0, aba = 0;   // enteros SIN signo: el exe los compara con jbe (0x43cfe8…0x43d01b)
			bool Libre(int cx, int cy) => (r.Mapa(cx, cy) & 0xf000) == 0;
			while (true)
			{
				if (x < 0) x += w; else if (x >= w) x -= w;   // FUN_00431164
				if (y < 0) y += h; else if (y >= h) y -= h;
				if (dir != 0 && Libre(x - 1, y))
					izq = unchecked(actual + (uint)(SumaBandas(r, x - radio - 1, y - radio, x - radio, y + radio) - SumaBandas(r, x + radio - 1, y - radio, x + radio, y + radio)));
				if (dir != 2 && Libre(x + 1, y))
					der = unchecked(actual + (uint)(SumaBandas(r, x + radio, y - radio, x + radio + 1, y + radio) - SumaBandas(r, x - radio, y - radio, x - radio + 1, y + radio)));
				if (dir != 1 && Libre(x, y - 1))
					arr = unchecked(actual + (uint)(SumaBandas(r, x - radio, y - radio - 1, x + radio, y - radio) - SumaBandas(r, x - radio, y + radio - 1, x + radio, y + radio)));
				if (dir != 3 && Libre(x, y + 1))
					aba = unchecked(actual + (uint)(SumaBandas(r, x - radio, y + radio, x + radio, y + radio + 1) - SumaBandas(r, x - radio, y - radio, x + radio, y - radio + 1)));
				dir = 4;
				if (actual < izq) { actual = izq; dir = 2; }
				if (actual < der) { dir = 0; actual = der; }
				if (actual < arr) { actual = arr; dir = 3; }
				if (actual < aba) { actual = aba; dir = 1; }
				switch (dir)
				{
					case 0: x++; break;
					case 1: y++; break;
					case 2: x--; break;
					case 3: y--; break;
					default: return (x, y);
				}
			}
		}

	}

	/// <summary>Un nodo del trazo de un río: celda (x, y) y las dos máscaras de dirección (+2: hacia el nodo anterior; +3: la que le deja el siguiente;
	/// 1 arriba, 2 izquierda, 4 abajo, 8 derecha).</summary>
	public sealed class NodoRio
	{
		public int X, Y, Hacia, Desde;
	}

	/// <summary>La lista de nodos del trazo (RiverObj, lista en +0x40 con su cursor en +0x48 y su cuenta en +0x4c): cada nodo nuevo entra al final.</summary>
	public sealed class TrazoRio
	{
		public readonly System.Collections.Generic.List<NodoRio> Nodos = new();
		readonly int ancho, alto;

		public TrazoRio(int ancho, int alto)
		{
			this.ancho = ancho;
			this.alto = alto;
		}

		static int Centrada(int desde, int hasta, int lado)
		{
			var d = hasta - desde;
			if (d > lado / 2) return d - lado;
			if (d < -(lado / 2)) return lado + d;
			return d;
		}

		/// <summary>FUN_0043c134: agrega el nodo de la celda (envuelta una vez) al final. Si ya había nodos, marca la dirección entre el último y el nuevo:
		/// el nuevo guarda hacia dónde queda el anterior y el anterior hacia dónde queda el nuevo.</summary>
		public void Agregar(int x, int y)
		{
			if (x < 0) x += ancho; else if (x >= ancho) x -= ancho;   // FUN_00431164
			if (y < 0) y += alto; else if (y >= alto) y -= alto;
			var nuevo = new NodoRio { X = x, Y = y };
			if (Nodos.Count != 0)
			{
				var ultimo = Nodos[^1];
				var dx = (short)Centrada(x, ultimo.X, ancho);
				var dy = (short)Centrada(y, ultimo.Y, alto);
				if (dx > 0) { nuevo.Hacia = 8; ultimo.Desde = 2; }
				else if (dx < 0) { nuevo.Hacia = 2; ultimo.Desde = 8; }
				if (dy > 0) { nuevo.Hacia = 4; ultimo.Desde = 1; }
				else if (dy < 0) { nuevo.Hacia = 1; ultimo.Desde = 4; }
			}

			Nodos.Add(nuevo);
		}

		/// <summary>FUN_0043c1df: lleva el trazo hasta la celda (envuelta una vez) con pasos de una celda por el eje de mayor distancia (el vertical si
		/// empatan) hasta que el último nodo sea esa celda; un trazo vacío solo la agrega.</summary>
		public void ExtenderHasta(int x, int y)
		{
			if (x < 0) x += ancho; else if (x >= ancho) x -= ancho;
			if (y < 0) y += alto; else if (y >= alto) y -= alto;
			if (Nodos.Count == 0) { Agregar(x, y); return; }
			while (true)
			{
				var ultimo = Nodos[^1];
				var dx = (short)Centrada(ultimo.X, x, ancho);
				var dy = (short)Centrada(ultimo.Y, y, alto);
				if (dx == 0 && dy == 0) break;
				int px, py;
				if (System.Math.Abs((int)dy) < System.Math.Abs((int)dx)) { px = dx / System.Math.Abs((int)dx); py = 0; }
				else { px = 0; py = dy / System.Math.Abs((int)dy); }
				Agregar(ultimo.X + px, ultimo.Y + py);
			}
		}

		/// <summary>FUN_0043c4cb deja el cursor del exe en el último nodo con esa celda: su índice, o −1 (el centinela) si ninguno.</summary>
		public int UltimoCon(int x, int y)
		{
			for (var i = Nodos.Count - 1; i >= 0; i--)
				if (Nodos[i].X == x && Nodos[i].Y == y) return i;
			return -1;
		}

		/// <summary>FUN_0043c4cb: ¿algún nodo del trazo es esa celda?</summary>
		public bool Contiene(int x, int y)
		{
			foreach (var n in Nodos)
				if (n.X == x && n.Y == y) return true;
			return false;
		}

		/// <summary>FUN_0043c508: ¿los últimos <paramref name="n"/> + 1 nodos llevan la misma dirección hacia el anterior? Falso con n &lt; 2 o menos de
		/// n nodos; con exactamente n nodos también (el recorrido llega al inicio).</summary>
		public bool TramoRecto(int n)
		{
			if (n < 2 || Nodos.Count < n) return false;
			var i = Nodos.Count - 1;
			var referencia = Nodos[i].Hacia;
			for (var k = n; k > 0; k--)
			{
				i--;
				if (i < 0 || Nodos[i].Hacia != referencia) return false;
				referencia = Nodos[i].Hacia;
			}

			return true;
		}

		/// <summary>FUN_0043c2b3: quita el último nodo y, si queda alguno, borra la máscara que el siguiente le había dejado.</summary>
		public void QuitarUltimo()
		{
			if (Nodos.Count == 0)
				return;
			Nodos.RemoveAt(Nodos.Count - 1);
			if (Nodos.Count != 0)
				Nodos[^1].Desde = 0;
		}

		/// <summary>FUN_0043c55f: ¿la celda está a menos de la tercera parte de la cuenta de nodos (distancia de ajedrez toroidal, byte bajo) del primer nodo?</summary>
		public bool CercaDelInicio(int x, int y) =>
			(Logica.Terreno.Distancia.Toroidal(x, y, Nodos[0].X, Nodos[0].Y, ancho, alto) & 0xff) < (uint)Nodos.Count / 3;

		static int Banda(Mundo m, int x, int y) => Logica.Terreno.TerrenoMutable.Banda(m.Celda(x, y) & 0xff);

		/// <summary>FUN_0043c59f: hasta 11 intentos (el contador vuelve a 0 cada vez que el trazo avanza sin llegar al agua) de alargar el trazo desde su
		/// último nodo hacia terreno más bajo: la dirección más baja a 1–3 pasos (si no, la del agua más cercana; si ninguna, falla), girada un cuarto
		/// con un sorteo de 4 (1 → −1, 3 → +1); la celda destino que no esté ya en el trazo, no suba de banda, no tenga bits 0xf000 y no esté cerca del inicio
		/// entra (FUN_0043c1df); si el final queda recto en 4 nodos se quita el último; si no, el primer agua de banda &lt; 4 a 1–3 pasos de ahí cierra el
		/// trazo y devuelve verdadero.</summary>
		public bool Avanzar(Mundo m, System.Func<int, int> azar)
		{
			var contador = 1;
			while (true)
			{
				int x = Nodos[^1].X, y = Nodos[^1].Y;
				var b0 = Banda(m, x, y);
				var d = Generador.Capas.DireccionMasBaja(m, x, y);
				if (d == 4)
				{
					d = Generador.Capas.DireccionAlAgua(m, x, y);
					if (d == 4)
						return false;
				}

				var r = azar(4);
				if (r == 1) d--;
				else if (r == 3) d++;
				if (d < 0) d += 4; else if (d >= 4) d -= 4;
				var (dx, dy) = Dir(d);
				var nx = Ajustar(dx + x, ancho); var ny = Ajustar(dy + y, alto);
				if (!Contiene(nx, ny) && Banda(m, nx, ny) <= b0 && (m.Celda(nx, ny) & 0xf000) == 0 && !CercaDelInicio(nx, ny))
				{
					ExtenderHasta(nx, ny);
					if (TramoRecto(4))
						QuitarUltimo();
					else
					{
						for (var k = 1; k < 4; k++)
							for (var dd = 0; dd < 4; dd++)
							{
								var (ex, ey) = Dir(dd);
								if (Banda(m, ex * k + nx, ey * k + ny) < 4)
								{
									ExtenderHasta(ex * k + nx, ey * k + ny);
									return true;
								}
							}

						contador = 0;
					}
				}

				var sigue = contador < 11;
				contador++;
				if (!sigue)
					return false;
			}
		}

		static (int X, int Y) Dir(int d) => ((sbyte)Infra.DatosInfra.Direcciones4[2 * d], (sbyte)Infra.DatosInfra.Direcciones4[2 * d + 1]);
		static int Ajustar(int v, int lado) => v < 0 ? v + lado : v >= lado ? v - lado : v;

		/// <summary>FUN_0043c76d: cierra un trazo de al menos 30 nodos. Recorre hacia atrás desde el antepenúltimo hasta n/4 + 1 nodos buscando el
		/// último tramo recto (máscara 5 o 10, igual a la del nodo anterior, sin vecinos del trazo a los lados y, en el horizontal, con tierra a los dos
		/// lados); desde ahí, pasados (n − k)/3 nodos, busca otro tramo recto en 5·(n − k)/8 nodos. Con los dos, aplana la cola con tile 0x3f y
		/// baja el terreno alrededor (discos de radio 3), y sobre el tramo y el resto del trazo pone sus tiles (máscara | 0x60 y | 0x70), baja su
		/// entorno y marca 0xf000 a su alrededor; el primer nodo recibe el tile (~máscara &amp; 0xf) | 0x70. Devuelve falso, a veces con la cola ya
		/// aplanada, si no se cumple alguna condición.</summary>
		public bool Cerrar(Mundo m)
		{
			var n = Nodos.Count;
			if (n <= 0x1d)
				return false;
			int Msk(int i) => Nodos[i].Hacia | Nodos[i].Desde;
			var tm = new MapaGenerador(m);
			var disco = Logica.Terreno.Disco.Celdas;
			int l10 = 0, l14 = 0;
			// El cursor del exe avanza «un nodo atrás» y, tras cada nodo, FUN_0043c4cb(x, y) lo recoloca en el ÚLTIMO nodo con esa celda: con celdas repetidas
			// en el trazo el recorrido vuelve sobre sus pasos.
			var c = n - 2;
			var previa = Msk(c);
			for (var k = 1; ; k++)
			{
				if (c >= 0) c--;
				var nodo = Nodos[c];
				int x = nodo.X, y = nodo.Y, mm = Msk(c);
				if (mm == previa)
				{
					if (mm == 5)
					{
						if (!Contiene(x + 1, y) && !Contiene(x - 1, y)) l10 = k;
					}
					else if (mm == 10 && !Contiene(x, y + 1) && !Contiene(x, y - 1) && Banda(m, x, y + 1) > 3 && Banda(m, x, y - 1) > 3)
						l10 = k;
				}

				if ((short)(n >> 2) < (short)k)
					break;
				c = UltimoCon(x, y);
				previa = mm;
			}

			if (l10 == 0)
				return false;
			var l18 = 5 * (n - l10) >> 3;
			var l1c = (n - l10) / 3;
			if (l1c <= 5)
				return false;
			c = n - 3 - l10;
			for (var k = 1; ; k++)
			{
				var nodo = Nodos[c];
				int x = nodo.X, y = nodo.Y, mm = Msk(c);
				if (l1c < k)
				{
					if (mm == 5)
					{
						if (!Contiene(x + 1, y) && !Contiene(x - 1, y)) l14 = k;
					}
					else if (mm == 10 && !Contiene(x, y + 1) && !Contiene(x, y - 1))
						l14 = k;
				}

				if (k + 1 > l18)
					break;
				c = UltimoCon(x, y);
				if (c >= 0) c--;
			}

			if (l14 == 0)
				return false;
			for (var i = 0; i < l10; i++)
			{
				var nodo = Nodos[n - 1 - i];
				for (var j = 0; j < 5; j++)
					tm.Poner(nodo.X + disco[j].X, nodo.Y + disco[j].Y, 0x3f);
				for (var j = 5; j < 36; j++)
					if (Banda(m, nodo.X + disco[j].X, nodo.Y + disco[j].Y) > 4)
						Logica.Terreno.Alisado.Baja(tm, nodo.X + disco[j].X, nodo.Y + disco[j].Y);
			}

			var m0 = n - 2 - l10;
			Nodos[m0].Desde = 0;
			int hx = Nodos[m0].X, hy = Nodos[m0].Y, hb = Nodos[m0].Hacia;
			if ((hb & 5) != 0 && !(Banda(m, hx + 1, hy) > 3 && Banda(m, hx - 1, hy) > 3))
				return false;
			if ((hb & 10) != 0 && !(Banda(m, hx, hy + 1) > 3 && Banda(m, hx, hy - 1) > 3))
				return false;
			for (var i = 0; i < l14; i++)
			{
				var nodo = Nodos[m0 - i];
				var mm = Msk(m0 - i);
				for (var j = 0; j < 20; j++)
					if (Banda(m, nodo.X + disco[j].X, nodo.Y + disco[j].Y) > 4)
						Logica.Terreno.Alisado.Baja(tm, nodo.X + disco[j].X, nodo.Y + disco[j].Y);
				tm.Poner(nodo.X, nodo.Y, mm | 0x60);
				Generador.Relieve.MarcarCuadro(m, nodo.X, nodo.Y, 20);
			}

			Nodos[m0 - l14].Desde = 0;
			int ux = 0, uy = 0, um = 0;
			for (var i = m0 - l14; i >= 0; i--)
			{
				var nodo = Nodos[i];
				ux = nodo.X; uy = nodo.Y; um = Msk(i);
				for (var j = 0; j < 5; j++)
					if (Banda(m, ux + disco[j].X, uy + disco[j].Y) > 4)
						Logica.Terreno.Alisado.Baja(tm, ux + disco[j].X, uy + disco[j].Y);
				tm.Poner(ux, uy, um | 0x70);
				Generador.Relieve.MarcarCuadro(m, ux, uy, 10);
			}

			tm.Poner(ux, uy, (~um & 0xf) | 0x70);
			return true;
		}
	}
}
