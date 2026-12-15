using System.Collections.Generic;
using System;
using OpenArsenal.Motor.Archivos;

namespace OpenArsenal.Motor
{
	// MUNDO TOROIDAL (docs/toroide.md): rejilla de ancho × alto celdas que envuelve en X y en Y; toda distancia es FUN_0043121b.
	public sealed class Mundo
	{
		public int Ancho { get; }
		public int Alto { get; }
		public int Clima { get; set; }
		/// <summary>La vslot 0x190 de las unidades (FUN_0041b03f), que la partida pone: (x, y, tipo, dueño, solo explorar).</summary>
		public System.Action<int, int, int, int, bool> Ver;
		/// <summary>FUN_0047b19e(id, lugar, extra) (Partida.SonarEn): el sonido del motor de lo que avanza por la rejilla.</summary>
		public System.Action<int, int, int> SonidoEn;
		readonly ushort[] celda, original;
		readonly bool[][] pasable = new bool[Datos.Pasabilidad.TilesPorTipo.Length][];

		// FUN_0043327d: las rejillas del mapa (la de tiles, DAT_004ca1c0; la de zonas, RecalcularZonas, DAT_004ca1c4; el territorio de la Partida, DAT_004ca1c8) y
		// los conjuntos de tiles por tipo (Datos.Pasabilidad, extraídos con herramientas/bitsets-tiles.py; los de la planta y el cráter, TerrenoMutable)
		public Mundo(Escenario e)
		{
			Ancho = e.Ancho;
			Alto = e.Alto;
			Clima = e.Clima;
			celda = (ushort[])e.Celda.Clone();
			original = e.Celda;
			for (var t = 0; t < pasable.Length; t++)
				if (Datos.Pasabilidad.TilesPorTipo[t] is { } tiles)
				{
					pasable[t] = new bool[0x200];
					foreach (var x in tiles)
						pasable[t][x] = true;
				}

			RecalcularZonas();
		}

		/// <summary>FUN_00431ced: la capa de zonas otra vez desde la rejilla (el generador la pide tras cada cambio grande del terreno).</summary>
		public void RecalcularZonas() =>
			Zonas = new Rutas.Zonas(Ancho, Alto, (x, y) => Logica.Terreno.TerrenoMutable.Banda(CeldaCruda(x, y) & 0xff));   // FUN_00431cc2 / FUN_00431c95

		/// <summary>Capa de zonas que el exe calcula al cargar (FUN_00431ced).</summary>
		public Rutas.Zonas Zonas { get; private set; }

		readonly System.Collections.Generic.Dictionary<int, Rutas.Buscador> buscadores = new();

		/// <summary>Buscador de rutas sobre los tiles transitables del tipo.</summary>
		public Rutas.Buscador Buscador(int tipo)
		{
			if (!buscadores.TryGetValue(tipo, out var b))
				buscadores[tipo] = b = new Rutas.Buscador(Ancho, Alto, (x, y) => Pasable(tipo, x, y));
			return b;
		}

		/// <summary>FUN_0045c488: ¿hay ruta del tipo de <paramref name="origen"/> a <paramref name="destino"/> (celdas x | y &lt;&lt; 8) con
		/// costo &lt; <paramref name="tope"/>? Los aviones en vuelo (0x2d–0x36) siempre la tienen (sin costo); los demás exigen la misma
		/// zona.</summary>
		public bool CostoRuta(int tipo, int origen, int destino, int tope, out int costo)
		{
			costo = 0;
			if (tipo is >= 0x2d and <= 0x36)
				return true;
			if (!Zonas.Misma(origen & 0xff, origen >> 8, destino & 0xff, destino >> 8))
				return false;
			return Buscador(tipo).Costo(origen, destino, tope, out costo);
		}

		public (int X, int Y) Envolver(int x, int y) => (((x % Ancho) + Ancho) % Ancho, ((y % Alto) + Alto) % Alto);

		public int Indice(int x, int y)
		{
			var (ex, ey) = Envolver(x, y);
			return ey * Ancho + ex;
		}

		// la rejilla DAT_004ca1c0 con una envoltura por eje: leer = FUN_00430d64, tile (& 0x1ff) = FUN_00430c86, escribir = FUN_00430ea8, |= bits =
		// FUN_00430e46, &= máscara = FUN_00430f08. NOTA DEL REMAKE: el exe suma o resta el ancho una sola vez; aquí el módulo (igual dentro de
		// ±1 mundo, que es lo que el exe pide)
		public int Celda(int x, int y) => celda[Indice(x, y)];
		/// <summary>Las celdas cuya palabra ya no es la del escenario (cráteres, huellas, nivelación): (índice fila mayor, palabra).</summary>
		public System.Collections.Generic.IEnumerable<(int Indice, ushort Palabra)> Cambios()
		{
			for (var i = 0; i < celda.Length; i++)
				if (celda[i] != original[i])
					yield return (i, celda[i]);
		}

		/// <summary>La baldosa (byte bajo) de una celda cambió en la partida (obra del bulldozer, cráter, erosión): la vista la vuelve a leer.</summary>
		public System.Action<int, int> AlCambiarBaldosa;

		/// <summary>La máscara de lo no explorado (&amp; 0xf000) de una celda cambió.</summary>
		public System.Action<int, int> AlCambiarNiebla;

		public void PonerIndice(int indice, ushort palabra)
		{
			var antes = celda[indice];
			celda[indice] = palabra;
			if (((antes ^ palabra) & 0xff) != 0)   // el tile que dibuja PutMap es el byte bajo; la bandera 0x100 (marca de obra) la togglea el bulldozer en cada paso sin cambiar el dibujo
				AlCambiarBaldosa?.Invoke(indice % Ancho, indice / Ancho);
			if (((antes ^ palabra) & 0xf000) != 0)
				AlCambiarNiebla?.Invoke(indice % Ancho, indice / Ancho);
		}

		/// <summary>La rejilla de terreno entera (DAT_004ca1c0), fila mayor.</summary>
		public System.Collections.Generic.IReadOnlyList<ushort> Celdas => celda;
		public int Tile(int x, int y) => celda[Indice(x, y)] & 0x1ff;
		/// <summary>FUN_00430dc0: la palabra de (x, y) SIN envolver (y · ancho + x); quien llama ya pasa la celda dentro del mapa.</summary>
		public int CeldaCruda(int x, int y) => celda[y * Ancho + x];
		/// <summary>FUN_00430d47: el tile (&amp; 0x1ff) de (x, y) sin envolver.</summary>
		public int TileCrudo(int x, int y) => celda[y * Ancho + x] & 0x1ff;
		/// <summary>FUN_0045443e sobre el conjunto de tiles del tipo (tabla de unidades +0x4e).</summary>
		public bool PasableTile(int tipo, int tile) => tipo >= 0 && tipo < pasable.Length && pasable[tipo] is { } p && p[tile];
		public void PonerCelda(int x, int y, int v) => PonerIndice(Indice(x, y), (ushort)v);
		public int Distancia(int ax, int ay, int bx, int by) => Logica.Terreno.Distancia.Toroidal(ax, ay, bx, by, Ancho, Alto);

		/// <summary>FUN_0045c580 (por FUN_0045c700): ¿el blanco queda a tiro del arma por ruta? Alcance = el del arma; tope = radio + alcance.
		/// En otra zona y con alcance ≤ 15 hace falta que alguna celda del anillo del alcance alrededor del blanco (espiral 0x4c9978, anillo r
		/// = índices (r − 1)·r·4 + 1 … r·(r + 1)·4) esté en la zona del origen. A ese alcance o menos, sí; si no, el tramo del buscador
		/// (FUN_0045aff1) desde el origen: sumando la distancia de cada paso, se pasa del tope → no; queda a alcance del blanco → sí.</summary>
		public bool ATiroPorRuta(int tipo, int origen, int blanco, int alcance, int radio) => ATiroPorRuta(tipo, origen, blanco, alcance, radio, out _);

		/// <summary>Igual, con el costo de FUN_0045c580: 0 si ya está a alcance; si no, la suma de los pasos del tramo recorridos.</summary>
		public bool ATiroPorRuta(int tipo, int origen, int blanco, int alcance, int radio, out short costo)
		{
			costo = 0;
			int ox = origen & 0xff, oy = origen >> 8, bx = blanco & 0xff, by = blanco >> 8;
			var tope = (short)(radio + alcance);
			var alcanza = Zonas.Misma(ox, oy, bx, by) || alcance > 15;
			if (!alcanza)
				for (var i = alcance == 0 ? 0 : (alcance - 1) * alcance * 4 + 1; i <= alcance * (alcance + 1) * 4 && !alcanza; i++)
				{
					var (cx, cy) = Envolver(bx + Logica.Terreno.Espiral.Celdas[i].X, by + Logica.Terreno.Espiral.Celdas[i].Y);
					alcanza = Zonas.Misma(ox, oy, cx, cy);
				}

			if (!alcanza)
				return false;
			if ((byte)Distancia(ox, oy, bx, by) <= alcance)
				return true;
			var (ok, puntos) = Buscador(tipo).Tramo(origen, blanco);
			if (!ok)
				return false;
			var previo = origen;
			foreach (var p in puntos)
			{
				costo = (short)(costo + (byte)Distancia(previo & 0xff, previo >> 8, p & 0xff, p >> 8));
				if (tope < costo)
					return false;
				previo = p;
				if ((byte)Distancia(previo & 0xff, previo >> 8, bx, by) <= alcance)
					return true;
			}

			return false;
		}

		/// <summary>FUN_0045c580 directo, con el costo: como <see cref="ATiroPorRuta"/> y, por la ruta, la suma de las distancias de los
		/// pasos hasta quedar a alcance (0 si ya lo está).</summary>
		public bool ATiroPorRutaConCosto(int tipo, int origen, int blanco, int alcance, int radio, out int costo)
		{
			costo = 0;
			int ox = origen & 0xff, oy = origen >> 8, bx = blanco & 0xff, by = blanco >> 8;
			var tope = (short)(radio + alcance);
			var alcanza = Zonas.Misma(ox, oy, bx, by) || alcance > 15;
			if (!alcanza)
				for (var i = alcance == 0 ? 0 : (alcance - 1) * alcance * 4 + 1; i <= alcance * (alcance + 1) * 4 && !alcanza; i++)
				{
					var (cx, cy) = Envolver(bx + Logica.Terreno.Espiral.Celdas[i].X, by + Logica.Terreno.Espiral.Celdas[i].Y);
					alcanza = Zonas.Misma(ox, oy, cx, cy);
				}

			if (!alcanza)
				return false;
			if ((byte)Distancia(ox, oy, bx, by) <= alcance)
				return true;
			var (ok, puntos) = Buscador(tipo).Tramo(origen, blanco);
			if (!ok)
				return false;
			short c = 0;
			var previo = origen;
			foreach (var p in puntos)
			{
				c = (short)(c + (byte)Distancia(previo & 0xff, previo >> 8, p & 0xff, p >> 8));
				costo = c;
				if (tope < c)
					return false;
				previo = p;
				if ((byte)Distancia(previo & 0xff, previo >> 8, bx, by) <= alcance)
					return true;
			}

			return false;
		}

		/// <summary>FUN_0045b8a1: la ruta larga del tipo (<see cref="Rutas.RutaLarga"/>).</summary>
		public bool RutaLarga(int tipo, int origen, int destino, int cerca, int tope, out List<int> lista) =>
			Rutas.RutaLarga.Buscar(Ancho, Alto, (x, y) => Pasable(tipo, x, y), (x, y) => (Celda(x, y) & 0x200) != 0, origen, destino, cerca, tope,
				out lista);

		/// <summary>FUN_0045b843: dx² + dy² entre dos celdas (y &lt;&lt; 8 | x) por el lado corto del toroide (más de medio mundo → por el otro
		/// lado; medio = ancho / 2, alto / 2: DAT_004ca1b4 / DAT_004ca1bc).</summary>
		public int DistanciaCuadrada(int a, int b)
		{
			int dx = (b & 0xff) - (a & 0xff), dy = (b >> 8 & 0xff) - (a >> 8 & 0xff);
			if (Ancho / 2 < dx)
				dx -= Ancho;
			else if (dx < -(Ancho / 2))
				dx += Ancho;
			if (Alto / 2 < dy)
				dy -= Alto;
			else if (dy < -(Alto / 2))
				dy += Alto;
			return dy * dy + dx * dx;
		}

		// vslot 0x3b4 = FUN_0042c7b8: FUN_0045443e(conjunto del tipo, tile = palabra & 0x1ff, así el bit 0x100 la saca): sin conjunto (defensas, aviones en vuelo) no se mueve por el suelo
		public bool Pasable(int tipo, int x, int y) => tipo >= 0 && tipo < pasable.Length && pasable[tipo] is { } p && p[Tile(x, y)];
	}
}
