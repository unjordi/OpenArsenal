using System;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>Las tres rejillas que leen los muelles del generador: la del mapa (DAT_004ca1c0: tile en 0x1ff), la de zonas (DAT_004ca1c4:
	/// bits 0x800 «muelle marcado» y 0x6000 «ocupada») y su tamaño. Toda lectura y escritura envuelve una sola vez, como FUN_00430c86.</summary>
	public interface IRejillasMuelle
	{
		int Ancho { get; }
		int Alto { get; }
		/// <summary>La palabra de la rejilla del mapa en la celda (envuelta).</summary>
		int Mapa(int x, int y);
		/// <summary>FUN_00430dd9: reemplaza el tile conservando el byte alto de la palabra.</summary>
		void PonerTile(int x, int y, int tile);
		/// <summary>La palabra de la rejilla de zonas en la celda (envuelta).</summary>
		int Zona(int x, int y);
		/// <summary>FUN_00430e46 sobre la rejilla de zonas: |= bits.</summary>
		void PonerZona(int x, int y, int bits);
		/// <summary>DAT_004c8c40: ¿el tile (byte bajo) es transitable para el bulldozer?</summary>
		bool PasaBulldozer(int tile);
		/// <summary>DAT_004c8c58: ¿el tile (byte bajo) es agua para un barco?</summary>
		bool AguaBarco(int tile);
		/// <summary>FUN_004320b1: la banda del tile de la celda (tierra si &gt; 3).</summary>
		int Banda(int x, int y);
	}

	/// <summary>Muelles del generador de mapas (zona 0x436…–0x437…): los segmentos de costa que admiten un muelle y su marca.</summary>
	public static class Muelles
	{
		public const int CostaIzq = 0x87, CostaArr = 0x8b, CostaDer = 0x8d, CostaAba = 0x8e;

		/// <summary>DAT_004c8380: los cuatro tiles de costa recta.</summary>
		public static bool EsCosta(int t) => t == CostaIzq || t == CostaArr || t == CostaDer || t == CostaAba;

		/// <summary>DAT_004c9958: los tiles de tierra firme que admite el exe junto a un muelle (FUN_0045443e sobre el byte bajo del tile).</summary>
		public static bool EsTierraMuelle(int t) => t >= 0 && t < 256 && Tierra[t];
		static readonly bool[] Tierra = Construir();
		static bool[] Construir()
		{
			var s = new bool[256];
			foreach (var t in new[] { 0x55, 0x56, 0x57, 0x58, 0x59, 0x5a, 0x5b, 0x5c, 0x5d, 0x5e, 0x5f, 0x60, 0x6d, 0x6e, 0x6f, 0x8f, 0x94, 0x95,
				0x96, 0x97, 0x98, 0x99, 0x9a, 0x9b, 0x9c, 0x9d, 0x9e, 0x9f })
				s[t] = true;
			for (var t = 0xa1; t <= 0xb9; t++) s[t] = true;
			for (var t = 0xba; t <= 0xbf; t++) s[t] = true;
			for (var t = 0xc1; t <= 0xcf; t++) s[t] = true;
			return s;
		}

		/// <summary>La dirección de la costa (dx, dy hacia el agua) y el tile base del muelle de ese borde; false si no es costa recta.</summary>
		static bool Direccion(int tile, out int dx, out int dy, out int baseTile)
		{
			switch (tile)
			{
				case CostaIzq: dx = -1; dy = 0; baseTile = 0x53; return true;
				case CostaArr: dx = 0; dy = -1; baseTile = 0x4a; return true;
				case CostaDer: dx = 1; dy = 0; baseTile = 0x50; return true;
				case CostaAba: dx = 0; dy = 1; baseTile = 0x4d; return true;
			}
			dx = dy = baseTile = 0;
			return false;
		}

		static int Ajustar(int v, int lado) => v < 0 ? v + lado : v >= lado ? v - lado : v;
		static int Envuelto(IRejillasMuelle r, int x, int y) => Ajustar(y, r.Alto) * r.Ancho + Ajustar(x, r.Ancho);

		/// <summary>FUN_00436bc3: la celda es del tile de la costa y está libre (zona &amp; 0x6000 = 0) y su vecina (dx, dy) es tierra de muelle
		/// (conjunto DAT_004c9958 sobre el byte bajo) y libre.</summary>
		public static bool CeldaApta(IRejillasMuelle r, int x, int y, int tile, int dx, int dy)
		{
			if ((r.Mapa(x, y) & 0x1ff) == tile && (r.Zona(x, y) & 0x6000) == 0)
				return EsTierraMuelle(r.Mapa(x + dx, y + dy) & 0xff) && (r.Zona(x + dx, y + dy) & 0x6000) == 0;
			return false;
		}

		/// <summary>El tramo de celdas aptas alrededor de (x, y) a lo largo de la costa (eje y para 0x87/0x8d, eje x para 0x8b/0x8e): crece por los
		/// dos lados, alternando, hasta <paramref name="max"/> celdas. Devuelve el extremo bajo y alto y la cuenta.</summary>
		static (int Lo, int Hi, int Cuenta) Tramo(IRejillasMuelle r, int x, int y, int tile, int dx, int dy, int max)
		{
			var porY = tile == CostaIzq || tile == CostaDer;
			int lo = 0, hi = 0, cuenta = 1;
			bool bajo = true, alto = true;
			while (true)
			{
				if (bajo)
				{
					if (cuenta < max && Apta(r, x, y, porY, lo - 1, tile, dx, dy)) { lo--; cuenta++; }
					else bajo = false;
				}
				else if (!alto) return (lo, hi, cuenta);

				if (alto)
				{
					if (cuenta < max && Apta(r, x, y, porY, hi + 1, tile, dx, dy)) { hi++; cuenta++; }
					else alto = false;
				}
			}
		}

		static bool Apta(IRejillasMuelle r, int x, int y, bool porY, int d, int tile, int dx, int dy) =>
			porY ? CeldaApta(r, x, y + d, tile, dx, dy) : CeldaApta(r, x + d, y, tile, dx, dy);

		/// <summary>FUN_00436942: escribe el muelle sobre la costa de (x, y): si el tramo apto mide al menos <paramref name="min"/>, sus dos
		/// extremos toman los tiles base − 1 y base + 1 y el interior el tile base.</summary>
		public static void EscribirSegmento(IRejillasMuelle r, int x, int y, int min, int max)
		{
			var tile = r.Mapa(x, y) & 0x1ff;
			if (!Direccion(tile, out var dx, out var dy, out var b)) return;
			var porY = tile == CostaIzq || tile == CostaDer;
			var (lo, hi, cuenta) = Tramo(r, x, y, tile, dx, dy, max);
			if (cuenta < min) return;
			void Poner(int d, int t) { if (porY) r.PonerTile(x, y + d, t); else r.PonerTile(x + d, y, t); }
			Poner(lo, b - 1);
			Poner(hi, b + 1);
			lo++;
			for (var i = lo; i < hi; i++) Poner(i, b);
		}

		/// <summary>FUN_00436ca4: ¿cabe un muelle de al menos <paramref name="min"/> y a lo más <paramref name="max"/> celdas en (x, y)? Una celda
		/// ya marcada (zona &amp; 0x800) cuenta como sí; si no, el tramo apto se marca con 0x800.</summary>
		public static bool RevisarArea(IRejillasMuelle r, int x, int y, int min, int max)
		{
			var tile = r.Mapa(x, y) & 0x1ff;
			if (!Direccion(tile, out var dx, out var dy, out _)) return false;
			if ((r.Zona(x, y) & 0x800) != 0) return true;
			if (!CeldaApta(r, x, y, tile, dx, dy)) return false;
			var (lo, hi, cuenta) = Tramo(r, x, y, tile, dx, dy, max);
			if (cuenta < min) return false;
			var porY = tile == CostaIzq || tile == CostaDer;
			for (var i = lo; i <= hi; i++)
				if (porY) r.PonerZona(x, y + i, 0x800); else r.PonerZona(x + i, y, 0x800);
			return true;
		}

		/// <summary>FUN_00436ef8: la línea de 2·<paramref name="radio"/> + 1 celdas a lo largo de la costa de (x, y) es del mismo tile y está libre,
		/// y el tile de (x, y) es de costa recta.</summary>
		public static bool LineaConstruible(IRejillasMuelle r, int x, int y, int radio)
		{
			var tile = r.Mapa(x, y) & 0x1ff;
			if (!EsCosta(tile) || (r.Zona(x, y) & 0x6000) != 0) return false;
			var porY = tile == CostaIzq || tile == CostaDer;
			for (var d = -radio; d <= radio; d++)
			{
				var cx = porY ? x : x + d;
				var cy = porY ? y + d : y;
				if ((short)(r.Mapa(cx, cy) & 0x1ff) != (short)tile || (r.Zona(cx, cy) & 0x6000) != 0) return false;
			}

			return true;
		}

		static readonly (int X, int Y)[] Vecinos = { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) };   // 0x4bb668, pares 1–8

		/// <summary>FUN_00436fef: el muelle de la zona de tierra que contiene (cx, cy). Rellena la zona desde esa celda por las celdas que pasa el
		/// bulldozer (FUN_0043165a / FUN_004317a6 con FUN_00435c89, vecinos 1–8 de DAT_004bb668), suma las coordenadas centradas de todas, anota
		/// las celdas de costa donde cabe una línea de 5 (FUN_00436ef8 con radio 2) y toma la más cercana al promedio; ahí revisa y escribe el
		/// segmento (5, 7). Devuelve si colocó.</summary>
		public static bool ColocarCercano(IRejillasMuelle r, int cx, int cy)
		{
			int w = r.Ancho, h = r.Alto;
			var visto = new bool[256 * 256];
			var cola = new System.Collections.Generic.List<(int X, int Y)>();
			(int X, int Y) Ajuste(int x, int y) => (Ajustar(x, w), Ajustar(y, h));
			var c0 = Ajuste(cx, cy);
			visto[c0.Y * 256 + c0.X] = true;
			cola.Add(c0);
			long sumaX = 0, sumaY = 0;
			var lista = new System.Collections.Generic.List<(int X, int Y)>();
			for (var i = 0; i < cola.Count; i++)
			{
				var (x, y) = cola[i];
				foreach (var (dx, dy) in Vecinos)
				{
					var (nx, ny) = Ajuste(x + dx, y + dy);
					if (!visto[ny * 256 + nx] && r.PasaBulldozer(r.Mapa(nx, ny) & 0xff))
					{
						visto[ny * 256 + nx] = true;
						cola.Add((nx, ny));
					}
				}

				sumaX += (short)Centrado(x, w);   // FUN_004311b7(0, x)
				sumaY += (short)Centrado(y, h);   // FUN_004311e9(0, y)
				if (LineaConstruible(r, x, y, 2))
				{
					var (px, py) = Ajuste(x, y);   // FUN_00437146
					lista.Add((px, py));
				}
			}

			var total = cola.Count;
			var ax = (byte)Ajustar((int)(sumaX / total), w);   // FUN_0043111c
			var ay = (byte)Ajustar((int)(sumaY / total), h);   // FUN_00431140
			var mejor = 0xffff;
			(int X, int Y) elegido = (0, 0);
			foreach (var (x, y) in lista)
			{
				var d = Logica.Terreno.Distancia.Toroidal(x, y, ax, ay, w, h) & 0xff;
				if (d < mejor) { mejor = d; elegido = (x, y); }
			}

			if (mejor == 0xffff) return false;
			RevisarArea(r, elegido.X, elegido.Y, 5, 7);
			EscribirSegmento(r, elegido.X, elegido.Y, 5, 7);
			return true;
		}

		/// <summary>FUN_004311b7 / FUN_004311e9 con el origen 0: la coordenada centrada en el mapa (−lado/2…lado/2).</summary>
		static int Centrado(int v, int lado)
		{
			if (v > lado / 2) return v - lado;
			if (v < -(lado / 2)) return lado + v;
			return v;
		}

		/// <summary>FUN_0043716d: por cada elemento de la lista de zonas del exe de entre 21 y 400 celdas (el exe cuenta celdas + 1) cuya celda inicial
		/// es de tierra, coloca su muelle. La lista del exe abre con el elemento de la zona 0 (todo en 0, nunca cumple el tamaño): el resultado trae
		/// ese primero en falso y luego uno por zona, que es el byte +4 de su elemento.</summary>
		public static bool[] AsignarMuelles(IRejillasMuelle r, System.Collections.Generic.IReadOnlyList<(int X, int Y, int Tamano)> zonas)
		{
			var res = new bool[zonas.Count + 1];
			for (var i = 0; i < zonas.Count; i++)
			{
				var (x, y, t) = zonas[i];
				if (t > 0x14 && t < 0x191 && r.Banda(x, y) > 3)
					res[i + 1] = ColocarCercano(r, x, y);
			}

			return res;
		}

		/// <summary>FUN_004371de: el muelle de cada astillero. Desde su punto de agua (vslot 0xb8) rellena por las celdas de agua de barco o de costa sin
		/// atravesar una celda de costa (FUN_00435d3a con el padre), por capas hasta la 30; la primera celda en la zona de la entrada del astillero
		/// (0xb4) donde cabe un muelle de 7 a 9 (FUN_00436ca4) lo escribe (FUN_00436942). Cada astillero toma a lo más uno.</summary>
		public static void MuellesDeAstilleros(IRejillasMuelle r, System.Collections.Generic.IEnumerable<(int Agua, int Entrada)> astilleros)
		{
			int w = r.Ancho, h = r.Alto;
			foreach (var (agua, entrada) in astilleros)
			{
				var visto = new bool[256 * 256];
				var cola = new System.Collections.Generic.List<(int X, int Y)>();
				int ax = agua & 0xff, ay = agua >> 8;
				visto[ay * 256 + ax] = true;
				cola.Add((ax, ay));
				var hecho = false;
				var sig = 0;
				for (var capa = 1; capa <= 0x1e; capa++)
				{
					var limite = cola.Count;   // +0xc = +8: lo descubierto antes de esta capa
					while (sig < limite)
					{
						var (x, y) = cola[sig++];
						var padreCosta = EsCosta(r.Mapa(x, y) & 0xff);
						foreach (var (dx, dy) in Vecinos)
						{
							var nx = Ajustar(x + dx, w); var ny = Ajustar(y + dy, h);
							if (visto[ny * 256 + nx]) continue;
							var t = r.Mapa(nx, ny) & 0xff;
							if (!padreCosta && (r.AguaBarco(t) || EsCosta(t)))
							{
								visto[ny * 256 + nx] = true;
								cola.Add((nx, ny));
							}
						}

						if (RevisarArea(r, x, y, 7, 9) && !hecho && (r.Zona(entrada & 0xff, entrada >> 8) & 0xff) == (r.Zona(x, y) & 0xff))
						{
							EscribirSegmento(r, x, y, 7, 9);
							hecho = true;
						}
					}
				}
			}
		}

		/// <summary>FUN_004373b0: las costas que dejan el relieve (tiles 0x49–0x54) pasan a costa recta: 0x49–0x4b → 0x8b, 0x4c–0x4e → 0x8e,
		/// 0x4f–0x51 → 0x8d, 0x52–0x54 → 0x87 (el tile con 0x1ff; conserva el byte alto de la palabra).</summary>
		public static void ConvertirCostas(IRejillasMuelle r)
		{
			for (var y = 0; y < r.Alto; y++)
				for (var x = 0; x < r.Ancho; x++)
				{
					var t = r.Mapa(x, y) & 0x1ff;
					if (t >= 0x49 && t <= 0x4b) r.PonerTile(x, y, CostaArr);
					else if (t >= 0x4c && t <= 0x4e) r.PonerTile(x, y, CostaAba);
					else if (t >= 0x4f && t <= 0x51) r.PonerTile(x, y, CostaDer);
					else if (t >= 0x52 && t <= 0x54) r.PonerTile(x, y, CostaIzq);
				}
		}

		/// <summary>FUN_0043176b: el índice del primer nodo de la cola del relleno con esa celda (envuelta una vez), o −1.</summary>
		public static int BuscarNodo(RellenoExe relleno, int x, int y, int ancho, int alto)
		{
			if (x < 0) x += ancho; else if (x >= ancho) x -= ancho;
			if (y < 0) y += alto; else if (y >= alto) y -= alto;
			var c = relleno.Cola.Celdas;
			for (var i = 0; i < c.Count; i++)
				if (c[i].X == x && c[i].Y == y) return i;
			return -1;
		}

		/// <summary>FUN_004388eb: los muelles de un camino del planificador. Desde la celda (x, y) sube por los padres del relleno de tierra hasta su raíz, busca esa
		/// raíz en el relleno de agua y, si tiene padre, escribe un muelle (7–9) en la raíz de tierra y otro en la raíz del camino de agua; sigue desde esa raíz
		/// en la tierra mientras el nodo tenga padre.</summary>
		public static void MuellesDelCamino(IRejillasMuelle r, RellenoExe tierra, RellenoExe agua, int x, int y)
		{
			int w = r.Ancho, h = r.Alto;
			var nodo = BuscarNodo(tierra, x, y, w, h);
			while (nodo >= 0 && tierra.Cola.Celdas[nodo].Dato != 0)
			{
				int ux, uy, p = (int)tierra.Cola.Celdas[nodo].Dato - 1;
				do
				{
					(ux, uy) = (tierra.Cola.Celdas[p].X, tierra.Cola.Celdas[p].Y);
					p = (int)tierra.Cola.Celdas[p].Dato - 1;
				} while (p >= 0);
				var n2 = BuscarNodo(agua, ux, uy, w, h);
				if (n2 >= 0 && agua.Cola.Celdas[n2].Dato != 0)
				{
					EscribirSegmento(r, ux, uy, 7, 9);
					for (var q = (int)agua.Cola.Celdas[n2].Dato - 1; q >= 0; q = (int)agua.Cola.Celdas[q].Dato - 1)
						(ux, uy) = (agua.Cola.Celdas[q].X, agua.Cola.Celdas[q].Y);
					EscribirSegmento(r, ux, uy, 7, 9);
				}

				nodo = BuscarNodo(tierra, ux, uy, w, h);
			}
		}
	}
}
