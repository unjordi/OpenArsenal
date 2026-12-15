namespace OpenArsenal.Logica.Terreno
{
	// PLANTA (objeto de vegetación ligado a su celda; constructor FUN_004722cd): capa (+9) 1, dueño (+0x1c), +0x1f = azar(2)·4 | 3; su
	// celda (envuelta, FUN_00431164) en +0x24/+0x25; posición en píxeles = celda · 24 + (12 + azar(12), azar(12)); el tile de la celda
	// pasa al de semilla de su banda (FUN_004320b1: 4 → 0x5f, 5 → 0x9f, 6 → 0xb8; otra banda no cambia) y se recalcula su erosión
	// (FUN_00432823); +0x20 = azar(2) y +0x22 = D + azar(D) (D = 0x4d6608); luego su etapa inicial (FUN_004723e0).
	public static class Planta
	{
		public readonly struct Nacida
		{
			public readonly int Bandera1f, X, Y, Variante, Espera;
			public readonly int? Tile;
			public Nacida(int b, int x, int y, int? tile, int v, int e) { Bandera1f = b; X = x; Y = y; Tile = tile; Variante = v; Espera = e; }
		}

		// CRECER (FUN_00472531, cuando acaba su espera): espera (+0x22) = D + azar(D); en la etapa 3 se TALA; en la etapa 1, si le quedan
		// semillas (+0x1f & 3), gasta una y SIEMBRA; y pasa a la etapa siguiente (FUN_004723e0).
		public enum Paso { Nada, Talar, Sembrar }
		public static Paso Crecer(IAzar azar, int d, ref int espera, int etapa, ref int bandera1f)
		{
			espera = (short)(azar.Siguiente((ushort)d) + d);
			if ((byte)etapa == 3)
				return Paso.Talar;
			if ((byte)etapa == 1 && (bandera1f & 3) != 0)
			{
				bandera1f = (byte)(bandera1f - 1);
				return Paso.Sembrar;
			}

			return Paso.Nada;
		}

		// TALAR (FUN_00472784): el tile de semilla de su celda pasa a un tile al azar de su bosque (lista ascendente, FUN_004545e1): 0x5f →
		// 0x4c97f0 (0x56–0x5e), 0x9f → 0x4c9800 (0x97–0x9e), 0xb8 → 0x4c97e0 (0xb0–0xb7); otro tile se queda; la planta queda muerta
		// (+0x1f |= 8).
		static readonly int[] Bosque5f = { 0x56, 0x57, 0x58, 0x59, 0x5a, 0x5b, 0x5c, 0x5d, 0x5e };
		static readonly int[] Bosque9f = { 0x97, 0x98, 0x99, 0x9a, 0x9b, 0x9c, 0x9d, 0x9e };
		static readonly int[] BosqueB8 = { 0xb0, 0xb1, 0xb2, 0xb3, 0xb4, 0xb5, 0xb6, 0xb7 };
		public static int Talar(int tile, IAzar azar, ref int bandera1f)
		{
			var bosque = (ushort)tile switch { 0x5f => Bosque5f, 0x9f => Bosque9f, 0xb8 => BosqueB8, _ => null };
			bandera1f |= 8;
			return bosque == null ? tile : bosque[azar.Siguiente(bosque.Length)];
		}

		public static bool EsBosque(int tile) => System.Array.IndexOf(Bosque5f, tile) >= 0 || System.Array.IndexOf(Bosque9f, tile) >= 0 ||
			System.Array.IndexOf(BosqueB8, tile) >= 0;

		// SEMBRAR (FUN_00472593): candidatas = las celdas de la espiral 1..19 (0x4bb606 = 20) alrededor de la planta cuyo tile es de bosque
		// (0x4c97f0/0x4c9800/0x4c97e0), sin ocupante (o en el editor) y con las vecinas (x + 1, y) y (x, y + 1) en banda < 7; se elige una
		// al azar y, si azar(100) < la probabilidad de su especie (+0x1c, tabla 0x4c4ef8 = 50, 50, 50), nace allí una planta de esa especie.
		public const int CeldasSiembra = 20;
		public static readonly byte[] ProbabilidadSiembra = { 50, 50, 50 };
		public static (int X, int Y)? Sembrar(int x, int y, int especie, bool editor, System.Func<int, (int Dx, int Dy)> espiral,
			System.Func<int, int, int> tile, System.Func<int, int, bool> ocupada, System.Func<int, int, int> banda, IAzar azar, byte[] probabilidad = null)
		{
			var candidatas = new System.Collections.Generic.List<(int, int)>();
			for (var i = 1; i < CeldasSiembra; i++)
			{
				var (dx, dy) = espiral(i);
				int cx = x + dx, cy = y + dy;
				if (EsBosque(tile(cx, cy)) && (!ocupada(cx, cy) || editor) && banda(cx + 1, cy) < 7 && banda(cx, cy + 1) < 7)
					candidatas.Add((cx, cy));
			}

			if (candidatas.Count == 0)
				return null;
			var elegida = candidatas[azar.Siguiente(candidatas.Count)];
			return (short)azar.Siguiente(100) < (probabilidad ?? ProbabilidadSiembra)[(byte)especie] ? elegida : null;
		}

		// CUADROS del sprite por especie (+0x1c) y etapa (+0x1d): fila = especie · 4 + etapa (FUN_004723c3), tabla 0x4c4ec8 (mín, máx).
		public static readonly (int Min, int Max)[] Cuadros =
		{
			(5852, 5860), (5861, 5869), (5870, 5878), (5879, 5881), (5882, 5890), (5891, 5899),
			(5900, 5908), (5909, 5911), (5912, 5920), (5921, 5929), (5930, 5938), (5939, 5941),
		};

		// TICK DE LA PLANTA (FUN_00472412): si su celda ya no es de semilla (conjunto 0x4ca1a0, TerrenoMutable.Semilla) MUERE (efectos y
		// sonido, FUN_00472701, y se TALA). Si no, la espera de vaivén (+0x20) baja 1; en 0 vuelve a 2 y el cuadro (+0x1e, sobre la base
		// +0x14) oscila: bajando (sin +0x1f & 4) mientras mín + 2 < base + cuadro, si no se invierte; subiendo mientras base + cuadro < máx,
		// si no se invierte; y, fuera del editor, toca CRECER (FUN_00472531).
		public enum Tick { Muere, Espera, Oscila }
		public static Tick Latido(bool celdaSemilla, ref int vaiven, ref int cuadro, ref int bandera1f, int base14, int especie, int etapa,
			bool editor, out bool crecer)
		{
			crecer = false;
			if (!celdaSemilla)
				return Tick.Muere;
			if ((short)vaiven != 0)
			{
				vaiven = (short)(vaiven - 1);
				return Tick.Espera;
			}
			vaiven = 2;
			var (min, max) = Cuadros[(byte)especie * 4 + (byte)etapa];
			if ((bandera1f & 4) == 0)
			{
				if ((uint)(min + 2) < (uint)((ushort)base14 + (byte)cuadro))
					cuadro = (byte)(cuadro - 1);
				else
					bandera1f = (byte)(bandera1f | 4);
			}
			else if ((uint)((ushort)base14 + (byte)cuadro) < (uint)max)
				cuadro = (byte)(cuadro + 1);
			else
				bandera1f = (byte)(bandera1f & 0xfb);
			crecer = !editor;
			return Tick.Oscila;
		}

		public static bool CeldaDeSemilla(int tile) => TerrenoMutable.Semilla.Contains((ushort)tile);

		public static int? TileSemilla(int banda) => (byte)banda switch { 4 => 0x5f, 5 => 0x9f, 6 => 0xb8, _ => null };

		public static Nacida Nacer(IAzar azar, int x, int y, int banda, int d)
		{
			var b = azar.Siguiente(2) << 2 | 3;
			var px = azar.Siguiente(0xc) + 0xc + x * 0x18;
			var py = azar.Siguiente(0xc) + y * 0x18;
			var tile = TileSemilla(banda);
			var v = azar.Siguiente(2);
			var e = (short)(azar.Siguiente((ushort)d) + d);
			return new Nacida((byte)b, px, py, tile, v, e);
		}
	}
}
