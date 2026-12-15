using System.Linq;
using System.Collections.Generic;
using static OpenArsenal.Logica.Terreno.TerrenoMutable;

namespace OpenArsenal.Motor
{
	/// <summary>El re-tileado del terreno del generador a partir de la banda de altura de cada celda (FUN_004320d1).</summary>
	public sealed partial class Partida
	{
		// DAT_004bb9c0: el tile "lleno" de cada banda 0–7
		static readonly int[] TileLleno = { 0x0f, 0x1f, 0x2f, 0x3f, 0x8f, 0xaf, 0xcf, 0xff };

		int TileBajo(int x, int y) => Mundo.Celda(x, y) & 0xff;   // FUN_00430ce6 con máscara 0xff
		int BandaDe(int x, int y) => Banda(TileBajo(x, y));      // FUN_004320b1

		/// <summary>FUN_004320d1(conservarPlantas, conMuelles): tres pasadas sobre toda la rejilla, en el orden del exe. 1: la orilla (banda 3) pasa a 0x3f si alguna de
		/// las 8 vecinas es tierra (banda &gt; 3) y a 0x30 si no. 2: cada celda toma su tile de la máscara de bordes con sus 4 vecinas (N = 1, O = 2, S = 4, E = 8; la
		/// orilla y las esquinas diagonales aparte). 3: las uniones de acantilado (0x87, 0x8d, 0xf7, 0xfd) según la celda de arriba y la de abajo. Sin
		/// <paramref name="conservarPlantas"/> vacía la lista de plantas; con ella no toca los tiles de bosque (0x4c97f0/9800/97e0, 0x4c9918 y 0x4ca1a0).
		/// <paramref name="conMuelles"/> deja fuera los tiles 0x49–0x54.</summary>
		public void ReTilear(bool conservarPlantas, bool conMuelles)
		{
			var fuera = new bool[256];
			if (!conservarPlantas)
				Plantas.Clear();
			else
			{
				for (var t = 0x56; t <= 0x5e; t++) fuera[t] = true;
				for (var t = 0x97; t <= 0x9e; t++) fuera[t] = true;
				for (var t = 0xb0; t <= 0xb7; t++) fuera[t] = true;
				foreach (var t in new[] { 0x55, 0x90, 0x91, 0x92, 0x96, 0xb9, 0xba, 0xbb, 0xbc, 0xbd, 0xbe, 0xbf, 0x5f, 0x9f, 0xb8 }) fuera[t] = true;
				for (var t = 0xd9; t <= 0xef; t++) fuera[t] = true;
			}

			if (conMuelles)
				for (var t = 0x49; t < 0x55; t++) fuera[t] = true;
			fuera[0x93] = true;
			for (var t = 0x61; t < 0x6d; t++) fuera[t] = true;
			for (var t = 0x70; t < 0x80; t++) fuera[t] = true;

			int H = Mundo.Alto, W = Mundo.Ancho;
			for (var y = 0; y < H; y++)
				for (var x = 0; x < W; x++)
				{
					var t = TileBajo(x, y);
					if (Banda(t) != 3 || fuera[t]) continue;
					var nuevo = 0x30;
					for (var i = 1; i < 9 && nuevo == 0x30; i++)
					{
						var (dx, dy) = Logica.Terreno.Disco.Celdas[i];
						if (BandaDe(x + dx, y + dy) > 3) nuevo = 0x3f;
					}

					PonerTile(x, y, nuevo);
				}

			fuera[0x30] = true;
			// ¿la celda (cx, cy) es 0x30 (palabra & 0x1ff) o de banda menor a 3? (la comparación que repite la orilla)
			bool Hueco(int cx, int cy) => (Mundo.Celda(cx, cy) & 0x1ff) == 0x30 || BandaDe(cx, cy) < 3;
			for (var y = 0; y < H; y++)
				for (var x = 0; x < W; x++)
				{
					var mascara = 0;
					int tile = TileBajo(x, y);
					if (!fuera[tile])
					{
						var b = Banda(tile);
						if (b == 3)
						{
							if (Hueco(x, y - 1)) tile &= 0xfffe;
							if (Hueco(x - 1, y)) tile &= 0xfffd;
							if (Hueco(x, y + 1)) tile &= 0xfffb;
							if (Hueco(x + 1, y)) tile &= 0xfff7;
							if (tile == 0x3f)
							{
								if (Hueco(x - 1, y - 1)) mascara = 1;
								if (Hueco(x - 1, y + 1)) mascara |= 2;
								if (Hueco(x + 1, y + 1)) mascara |= 4;
								if (Hueco(x + 1, y - 1)) mascara |= 8;
								if (mascara != 0) tile = 0x30;
							}
						}
						else
						{
							tile = TileLleno[b] - 0xf;
							if (b < 4)
							{
								if (BandaDe(x, y - 1) <= b) mascara = 1;
								if (BandaDe(x - 1, y) <= b) mascara |= 2;
								if (BandaDe(x, y + 1) <= b) mascara |= 4;
								if (BandaDe(x + 1, y) <= b) mascara |= 8;
								if (mascara == 0) tile = TileLleno[b + 1];
							}
							else
							{
								if (b <= BandaDe(x, y - 1)) mascara = 1;
								if (b <= BandaDe(x - 1, y)) mascara |= 2;
								if (b <= BandaDe(x, y + 1)) mascara |= 4;
								if (b <= BandaDe(x + 1, y)) mascara |= 8;
								if (mascara == 0)
									tile = TileLleno[b - 1];
								else if (mascara == 0xf && (tile == 0x80 || tile == 0xf0))
								{
									if (BandaDe(x + 1, y + 1) < b) mascara = 5;
									if (BandaDe(x - 1, y + 1) < b) mascara &= 0xfffa;
								}
							}
						}
					}

					PonerTile(x, y, mascara | tile);
				}

			for (var y = 0; y < H; y++)
				for (var x = 0; x < W; x++)
				{
					int arriba = TileBajo(x, y - 1), abajo = TileBajo(x, y + 1), nuevo = 0;
					switch (TileBajo(x, y))
					{
						case 0x87:
							nuevo = arriba == 0x85 ? 0x48 : 0;
							if (abajo == 0x83) nuevo = nuevo == 0 ? 0x46 : 0x47;
							break;
						case 0x8d:
							if (arriba == 0x8a) nuevo = 0x45;
							if (abajo == 0x89) nuevo = nuevo != 0 ? 0x44 : 0x43;
							break;
						case 0xf7:
							nuevo = arriba == 0xf5 ? 0xd8 : 0;
							if (abajo == 0xf3) nuevo = nuevo != 0 ? 0xd7 : 0xd6;
							break;
						case 0xfd:
							if (arriba == 0xfa) nuevo = 0xd5;
							if (abajo == 0xf9) nuevo = nuevo != 0 ? 0xd4 : 0xd3;
							break;
					}

					if (nuevo != 0) PonerTile(x, y, nuevo);
				}
		}

		static readonly int[] TilesOrilla9918 = { 0x55, 0x90, 0x91, 0x92, 0x96, 0xb9, 0xba, 0xbb, 0xbc, 0xbd, 0xbe, 0xbf, 0xd9, 0xda, 0xdb, 0xdc, 0xdd, 0xde, 0xdf, 0xe0, 0xe1,
			0xe2, 0xe3, 0xe4, 0xe5, 0xe6, 0xe7, 0xe8, 0xe9, 0xea, 0xeb, 0xec, 0xed, 0xee, 0xef };   // conjunto DAT_004c9918
		static readonly (int X, int Y)[] Vecinas9 = { (0, 0), (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) };   // DAT_004bb668

		/// <summary>FUN_00433e8f: de cada astillero y refinería (los de la vslot 0x6c verdadera), la celda de su punto de agua (vslot 0xb8) y sus ocho vecinas: si el
		/// tile es del conjunto DAT_004c9918 y de banda 3 (FUN_0043203e) pasa a 0x30.</summary>
		public void LimpiarOrillasDeMuelles()
		{
			foreach (var e in Edificios.ToList())
			{
				if (e.Tipo != 3 && e.Tipo != 5) continue;
				var pa = e.PuntoAgua(Mundo);
				int px = pa & 0xff, py = pa >> 8;
				foreach (var (dx, dy) in Vecinas9)
				{
					var (x, y) = Mundo.Envolver(px + dx, py + dy);
					int t = TileBajo(x, y);
					if (System.Array.IndexOf(TilesOrilla9918, t) >= 0 && Banda(t) == 3)
						PonerTile(x, y, 0x30);
				}
			}
		}


		/// <summary>FUN_00434ffc: tras suavizar las costas (FUN_00434e17, <see cref="Generador.RellenoExe.SuavizarCostas"/>), una pasada sobre toda la rejilla en orden de
		/// filas: la celda de banda 4 o 7 (tile lleno 0x8f / 0xff) mira si cada una de sus 8 vecinas es de banda mayor o igual y, según la máscara de lados (1 N, 2 O,
		/// 4 S, 8 E) y de esquinas (0x10 NO, 0x20 SO, 0x40 SE, 0x80 NE), toma el tile lleno de la banda de abajo (0x4bb9bf) o se queda; la de banda 3 (0x3f) con
		/// vecinas de banda menor en una esquina o en tres lados pasa a 0x8f.</summary>
		public void TilearGenerado()
		{
			Generador.RellenoExe.SuavizarCostas(Mundo);
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
				{
					var b = BandaDe(x, y);
					if (b == 4 || b == 7)
					{
						int m = 0;
						if (b <= BandaDe(x, y - 1)) m |= 1;
						if (b <= BandaDe(x - 1, y)) m |= 2;
						if (b <= BandaDe(x, y + 1)) m |= 4;
						if (b <= BandaDe(x + 1, y)) m |= 8;
						if (b <= BandaDe(x + 1, y + 1)) m |= 0x40;
						if (b <= BandaDe(x + 1, y - 1)) m |= 0x80;
						if (b <= BandaDe(x - 1, y + 1)) m |= 0x20;
						if (b <= BandaDe(x - 1, y - 1)) m |= 0x10;
						if (EscribeBordeLleno(m))
							PonerTile(x, y, b == 0 ? 0 : TileLleno[b - 1]);   // DAT_004bb9bf[banda]: el tile lleno de la banda de abajo
					}
					else if (b == 3)
					{
						int m = b < BandaDe(x, y - 1) ? 1 : 0;
						if (b < BandaDe(x - 1, y)) m |= 2;
						if (b < BandaDe(x, y + 1)) m |= 4;
						if (b < BandaDe(x + 1, y)) m |= 8;
						if (BandaDe(x + 1, y + 1) <= b) m &= 0xf3;
						if (BandaDe(x - 1, y + 1) <= b) m &= 0xf9;
						if (BandaDe(x + 1, y - 1) <= b) m &= 0xf6;
						if (BandaDe(x - 1, y - 1) <= b) m &= 0xfc;
						if (m is 0xf or 7 or 0xd or 0xb or 0xe)
							PonerTile(x, y, 0x8f);
					}
				}
		}

		// los saltos de FUN_00434ffc entre 0x435296, 0x43529b, 0x4352c8 (escribir) y 0x4352e5 (seguir sin escribir)
		static bool EscribeBordeLleno(int m)
		{
			if (m is 5 or 10 or 1) return true;
			var a = (m & 1) != 0 || (((m & 2) == 0 || (m & 0x20) != 0) && ((m & 8) == 0 || (m & 0x40) != 0));
			if (!a) return true;
			bool entra296, entra29b = false;
			if ((m & 4) == 0)
			{
				if ((m & 2) == 0 || (m & 0x10) != 0)
				{
					if ((m & 8) == 0) { entra296 = false; entra29b = true; }
					else if ((m & 0x80) != 0) entra296 = true;
					else return true;
				}
				else return true;
			}
			else entra296 = true;
			if (entra296 && (m & 8) == 0) entra29b = true;
			if (entra29b && ((m & 4) != 0 && (m & 0x20) == 0 || (m & 1) != 0 && (m & 0x10) == 0)) return true;
			var salta = (m & 2) != 0 || ((m & 4) == 0 || (m & 0x40) != 0) && ((m & 1) == 0 || (m & 0x80) != 0);
			return !salta;
		}

		/// <summary>FUN_0043604f: cada mina (edificio tipo 12, de cualquier dueño) marca con 0x1000 las celdas de la capa de zonas (DAT_004ca1c4) a ±6 de su centro
		/// (vslot 0xbc) cuya palabra no tiene bits en el byte alto (0xff00).</summary>
		public void MarcarZonasMinas()
		{
			foreach (var e in Edificios.ToArray())
			{
				if (e.Tipo != 12)
					continue;
				var c = e.Centro(Mundo);
				for (var y = (c >> 8) - 6; y <= (c >> 8) + 6; y++)
					for (var x = (c & 0xff) - 6; x <= (c & 0xff) + 6; x++)
						if ((Mundo.Zonas.Cruda(x, y) & 0xff00) == 0)
							Mundo.Zonas.Poner(x, y, 0x1000);
			}
		}
	}
}
