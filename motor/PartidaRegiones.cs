using System.Collections.Generic;

namespace OpenArsenal.Motor
{
	/// <summary>Regiones de tiles iguales del generador (FUN_00433986): los grupos de celdas contiguas de los tiles 0x4a, 0x4d, 0x50 y 0x53 y su centro.</summary>
	public sealed partial class Partida
	{
		static readonly (int X, int Y)[] Cuatro = { (0, -1), (1, 0), (0, 1), (-1, 0) };   // 0x4bb66a

		/// <summary>FUN_0043386c: reúne en <paramref name="celdas"/> la región de 4 vecinas con el mismo tile (byte bajo) y sin la marca 0x200, marcándola. Las
		/// coordenadas de las vecinas se guardan sin envolver, como el exe.</summary>
		public void ReunirRegion(List<(int X, int Y)> celdas, int x, int y, int tile)
		{
			celdas.Add(((short)x, (short)y));
			Mundo.PonerCelda(x, y, Mundo.Celda(x, y) | 0x200);   // FUN_00430e46
			foreach (var (dx, dy) in Cuatro)
			{
				var c = Mundo.Celda(x + dx, y + dy);
				if ((c & 0xff) == (ushort)tile && (c & 0x200) == 0)
					ReunirRegion(celdas, x + dx, y + dy, tile);
			}
		}

		/// <summary>FUN_0043390f: el centro entero de la región (promedio de sus celdas, división entera) con la celda envuelta una vez (FUN_00437146).</summary>
		public (int X, int Y) CentroDeRegion(int x, int y, int tile)
		{
			var celdas = new List<(int X, int Y)>();
			ReunirRegion(celdas, x, y, tile);
			int sx = 0, sy = 0;
			foreach (var (cx, cy) in celdas)
			{
				sx += cx;
				sy += cy;
			}

			int mx = (sbyte)(sx / celdas.Count), my = (sbyte)(sy / celdas.Count);
			mx = mx < 0 ? mx + Mundo.Ancho : mx >= Mundo.Ancho ? mx - Mundo.Ancho : mx;
			my = my < 0 ? my + Mundo.Alto : my >= Mundo.Alto ? my - Mundo.Alto : my;
			return ((byte)mx, (byte)my);
		}

		/// <summary>FUN_00433986: los centros, en orden de hallazgo (fila a fila), de cada región de celdas de los tiles 0x4a, 0x4d, 0x50 y 0x53; al final quita la marca 0x200.</summary>
		public List<(int X, int Y)> BuscarRegiones()
		{
			var centros = new List<(int X, int Y)>();
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
				{
					var c = Mundo.Celda(x, y);
					if ((c & 0xff) is 0x4a or 0x4d or 0x50 or 0x53 && (c & 0x200) == 0)
						centros.Add(CentroDeRegion(x, y, c & 0xff));
				}

			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
					Mundo.PonerCelda(x, y, Mundo.Celda(x, y) & 0xfdff);   // FUN_00430f08
			return centros;
		}
	}
}
