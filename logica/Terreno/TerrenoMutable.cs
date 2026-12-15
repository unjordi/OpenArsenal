using OpenArsenal.Logica;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Terreno
{
	// Vista del mapa para el terreno mutable: Tile = código 0–255 (fuera del mapa se acota al borde); Poner conserva la bandera construible.
	public interface IMapaTerreno
	{
		int Ancho { get; }
		int Alto { get; }
		bool Dentro(int x, int y);
		int Tile(int x, int y);
		void Poner(int x, int y, int codigo);
	}

	/// <summary>Mapa cuyo bit erosionable 0x400 vive en la palabra de la rejilla (como en el exe, DAT_004ca1c0): TerrenoMutable lo lee y lo
	/// escribe ahí en lugar de su arreglo propio.</summary>
	public interface IErosionEnRejilla
	{
		bool Erodible(int x, int y);
		void PonerErodible(int x, int y, bool si);
	}

	// TERRENO MUTABLE del original (validado contra .agf reales en herramientas/test_nivelar.py): banda FUN_0043203e · erodible 0x400
	// FUN_00432823 · bajar/rasurar FUN_004329fc · re-teselar vecina FUN_00432776 · zona baja FUN_00432b50.
	public sealed class TerrenoMutable
	{
		public static readonly byte[] Full = { 0x0f, 0x1f, 0x2f, 0x3f, 0x8f, 0xaf, 0xcf, 0xff };  // DAT_004bb9c0

		// EFECTOS DE LA ROCA RASURADA (FUN_00432986, fuera del editor): ping 0xb en el minimapa sobre la celda, polvo 0x6f (1, capa 3,
		// banderas 0x40) en su centro y 3 escombros del arma 0x32 (Proyectil.Fragmentos con dato 0).
		public static readonly (int Efecto, int A, int Capa, int Banderas) PolvoRoca = (0x6f, 1, 3, 0x40);
		public static readonly (int N, int Arma, int Dato) EscombrosRoca = (3, 0x32, 0);
		public const int PingRoca = 0xb;

		static HashSet<int> R(int a, int b) => new HashSet<int>(Enumerable.Range(a, b - a + 1));

		// conjuntos cableados del exe (0x4332ea–0x4334e7)
		static readonly HashSet<int> Roca1 = new HashSet<int>(new[] { 0x55, 0x96 }.Concat(R(0xb9, 0xbf)));
		public static readonly HashSet<int> Roca = new HashSet<int>(Roca1.Concat(R(0x90, 0x92)).Concat(R(0xd9, 0xef)));
		public static readonly HashSet<int> Elemento = new HashSet<int>(new[] { 0x5f, 0x9f, 0xb8, 0x60, 0x6d, 0x6e, 0x6f, 0x94, 0x95 }
			.Concat(R(0x56, 0x5e)).Concat(Roca1));                                                                   // 4c9968 rasurable
		public static readonly HashSet<int> Bajable = new HashSet<int>(Elemento.Concat(R(0x97, 0x9e)).Concat(R(0xb0, 0xb7))
			.Concat(R(0xa1, 0xaf)).Concat(R(0xc1, 0xcf)));                                                            // 4c9928
		public static readonly HashSet<int> Semilla = new HashSet<int> { 0x5f, 0x9f, 0xb8 };                         // 4ca1a0: sostienen una planta
		public static readonly int[] Crater = { 0x60, 0x6d, 0x6e, 0x6f, 0x94, 0x95 };                              // 4c9820, en orden ascendente
		static readonly HashSet<int> BosqueTemplado = R(0x56, 0x5e);                                                  // 4c97f0

		static readonly (int X, int Y)[] N4 = { (0, -1), (1, 0), (0, 1), (-1, 0) };                                  // DAT_004bb66a[0..3]
		static readonly (int X, int Y, int Bit)[] Bordes = { (0, -1, 1), (-1, 0, 2), (0, 1, 4), (1, 0, 8) };

		public static int Banda(int c)  // FUN_0043203e
		{
			if (c < 0x40) return c == 0 || c == 0x10 || c == 0x20 ? 4 : c >> 4;
			if (c > 0x95) return c < 0xb0 ? 5 : c > 0xcf ? 7 : 6;
			if (c > 0x8f) return c < 0x93 ? 3 : c == 0x93 ? 6 : 4;
			return 4;
		}

		readonly IMapaTerreno m;
		readonly IErosionEnRejilla rejilla;   // si el mapa la lleva, la capa 0x400 es la suya
		readonly bool[] erodible;  // capa 0x400 (el .agf la trae como bandera 0x04; se recalcula al cargar = 99.98 % igual)

		public TerrenoMutable(IMapaTerreno m)
		{
			this.m = m;
			rejilla = m as IErosionEnRejilla;
			if (rejilla != null)
				return;
			erodible = new bool[m.Ancho * m.Alto];
			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
					Marcar(x, y);
		}

		void PonerErodible(int x, int y, bool si)
		{
			if (rejilla != null)
				rejilla.PonerErodible(x, y, si);
			else
				erodible[x + y * m.Ancho] = si;
		}

		int B(int x, int y) => Banda(m.Tile(x, y));  // FUN_004320b1: banda del tile de la celda (capa DAT_004ca1c0)

		public bool Erodible(int x, int y) => m.Dentro(x, y) && (rejilla?.Erodible(x, y) ?? erodible[x + y * m.Ancho]);

		public void Marcar(int x, int y)  // FUN_00432823
		{
			if (m.Dentro(x, y))
				PonerErodible(x, y, EsErodible(x, y, m.Tile(x, y)));
		}

		bool EsErodible(int x, int y, int t)
		{
			if (!Bajable.Contains(t)) return false;
			if (Elemento.Contains(t)) return true;
			var b = Banda(t);
			if (b < 5) return false;
			foreach (var (dx, dy) in N4)
			{
				var v = m.Tile(x + dx, y + dy);
				var bv = Banda(v);
				if (bv > b || (bv == b && (!Bajable.Contains(v) || Elemento.Contains(v)))) return false;
			}

			return true;
		}

		void Retilear(int x, int y)  // FUN_00432776
		{
			var b = B(x, y);
			int code = Full[b];
			foreach (var (dx, dy, bit) in Bordes)
				if (B(x + dx, y + dy) < b) code &= ~bit;
			if ((code & 0xf) == 0) code = Full[b - 1];
			if (m.Dentro(x, y)) m.Poner(x, y, code);
		}

		// FUN_004329fc: "baja" / "rasura" / "roca" (roca: polvo 0x6f + 3 escombros tipo 0x32 en el original) o null si no era erodible
		// CRÁTER DE EXPLOSIÓN (FUN_0043291c; lo pide la muerte de una unidad de tierra que explota, ~FUN_0042c17d): solo sobre suelo pleno 0x8f,
		// tocón 0x5f o bosque templado (4c97f0); el tile pasa a uno del conjunto CRÁTER elegido al azar (FUN_004545e1: la lista de sus tiles en
		// orden ascendente, índice = azar(6)) y se recalcula la erosión de la celda. (En el editor de escenarios no ocurre: EPIC 0.2.)
		public bool Craterizar(int x, int y, IAzar azar)
		{
			var t = m.Tile(x, y);
			if (t != 0x8f && t != 0x5f && !BosqueTemplado.Contains(t))
				return false;
			m.Poner(x, y, Crater[azar.Siguiente(Crater.Length)]);
			Marcar(x, y);
			return true;
		}

		public string Bajar(int x, int y)
		{
			if (!Erodible(x, y)) return null;
			var t = m.Tile(x, y);
			var b = Banda(t);
			string hecho;
			if (!Elemento.Contains(t))
			{
				m.Poner(x, y, Full[b - 1]);
				foreach (var (dx, dy) in N4)
				{
					var v = m.Tile(x + dx, y + dy);
					if (Bajable.Contains(v) && !Elemento.Contains(v)) Retilear(x + dx, y + dy);
				}

				hecho = "baja";
			}
			else
			{
				PonerErodible(x, y, false);
				m.Poner(x, y, Full[b]);
				hecho = Roca.Contains(t) ? "roca" : "rasura";
			}

			for (var dy = -1; dy <= 1; dy++)
				for (var dx = -1; dx <= 1; dx++)
					Marcar(x + dx, y + dy);
			return hecho;
		}

		// RESTAURAR LA ZONA DE UNA MINA DEMOLIDA (FUN_0043d369, desde FUN_0040e109): sobre el cuadrado (n + 12)² desde (x − 6, y − 6) recalcula
		// la erosión (FUN_00432823) y guarda una FOTO de cada celda; baja el terreno 4 pasadas sobre (n + 8)² desde (x − 4, y − 4)
		// (FUN_004329fc); en (n + 4)² desde (x − 2, y − 2) la foto toma el bit construible 0x800 según si el tile YA BAJADO es suelo pleno
		// 0x8f; y vuelve a poner la foto en todo el cuadrado. Es decir: el terreno queda como estaba y solo cambia qué celdas son construibles
		// (lo que devuelve). Antes, los objetos de la zona con vslot 0x64 liberan su huella (vslot 0x268(1)); después, cada uno se vuelve a
		// marcar si cabe en su celda (vslot 0x2c4) o se destruye (vslot 0x244(0)) — eso lo hace el adaptador.
		// El mapa decide qué es «dentro» y envuelve las celdas (en el Motor, MapaMundo.Dentro es siempre verdadero y su acceso envuelve, como el exe).
		public Dictionary<(int X, int Y), bool> RestaurarZonaMina(int x, int y, int n)
		{
			var w = (short)n + 12;
			var foto = new Dictionary<(int, int), (int Tile, bool Erodible)>();
			for (var j = 0; j < w; j++)
				for (var i = 0; i < w; i++)
				{
					int cx = x - 6 + i, cy = y - 6 + j;
					if (!m.Dentro(cx, cy))
						continue;
					Marcar(cx, cy);
					foto[(cx, cy)] = (m.Tile(cx, cy), Erodible(cx, cy));
				}

			for (var pasada = 0; pasada < 4; pasada++)
				for (var j = 0; j < (short)n + 8; j++)
					for (var i = 0; i < (short)n + 8; i++)
						if (m.Dentro(x - 4 + i, y - 4 + j))
							Bajar(x - 4 + i, y - 4 + j);

			var construible = new Dictionary<(int X, int Y), bool>();
			for (var j = 0; j < (short)n + 4; j++)
				for (var i = 0; i < (short)n + 4; i++)
					if (m.Dentro(x - 2 + i, y - 2 + j))
						construible[(x - 2 + i, y - 2 + j)] = m.Tile(x - 2 + i, y - 2 + j) == 0x8f;

			foreach (var ((cx, cy), (t, e)) in foto)
			{
				m.Poner(cx, cy, t);
				PonerErodible(cx, cy, e);
			}

			return construible;
		}

		// tope de los barridos = último índice del cuadrado (n+6)×(n+6) (tabla DAT_004c9840: s → s²−1) = huella + 3 por lado
		public static int Tope(int n) => (n + 6) * (n + 6) - 1;
	}

	// Barridos de obra del bulldozer (0x0e hacia afuera con máx. 4 destinos por ida; 0x0d de regreso a 0), FUN_0040fb5d/FUN_0040fa3e.
	public sealed class Barrido
	{
		readonly int cx, cy, tope;
		int k, destinos;
		bool afuera = true;

		public Barrido(int x0, int y0, int n)
		{
			cx = x0 + n / 2;
			cy = y0 + n / 2;
			tope = TerrenoMutable.Tope(n);
		}

		// siguiente celda erodible que el bulldozer debe ir a bajar (null = ninguna en toda una ida y vuelta)
		public (int X, int Y)? Siguiente(System.Func<int, int, bool> erodible)
		{
			for (var vueltas = 0; vueltas < 2 * (tope + 2); vueltas++)
			{
				if (afuera)
				{
					if (k == tope || destinos > 3) { afuera = false; destinos = 0; continue; }
					k++;
				}
				else
				{
					if (k == 0) { afuera = true; continue; }
					k--;
				}

				var (ex, ey) = Espiral.Celdas[k];
				if (erodible(cx + ex, cy + ey))
				{
					if (afuera) destinos++;
					return (cx + ex, cy + ey);
				}
			}

			return null;
		}
	}
}
