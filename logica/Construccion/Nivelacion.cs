using System;
using OpenArsenal.Logica.Terreno;

namespace OpenArsenal.Logica.Construccion
{
	// NIVELAR UNA ZONA (trabajo 0x48 del bulldozer): radio = variable 0x18, centro = variable 1 (bytes cruzados), índice de la espiral =
	// variable 0x1a.
	public static class Nivelacion
	{
		// ZONA NIVELADA (FUN_00432b90): fila por fila de y0 a y1 y columna de x0 a x1, ninguna celda construible (rejilla & 0x800) cuyo
		// tile (byte bajo de la rejilla) no sea pasto 0x8f.
		public const int Pasto = 0x8f;
		public static bool ZonaNivelada(int x0, int y0, int x1, int y1, Func<int, int, int> rejilla)
		{
			for (var y = (short)y0; y <= (short)y1; y++)
				for (var x = (short)x0; x <= (short)x1; x++)
				{
					var r = rejilla(x, y);
					if ((r & 0x800) != 0 && (byte)r != Pasto)
						return false;
				}
			return true;
		}

		// PASO (FUN_0040fea8): nivelada → termina (vslot 0x1ac). Si no, desde el índice guardado busca hacia dentro (FUN_00432bd9) una
		// celda erodible (bit 0x400); sin ella prueba con el índice siguiente, hasta 961 (agotada → termina). Hallada: meta (+0x5e) = centro
		// + espiral[i] envuelto; si no está ya en ella rueda (empuja el trabajo 1), si está baja su propia celda (FUN_004329fc); el índice
		// guardado pasa a i − 1 si i ≥ 1.
		public enum Accion { Terminar, Ir, BajarAqui }
		public static Accion Paso(bool nivelada, ref int indice, int cx, int cy, (int X, int Y) actual, Func<int, int, bool> erodible,
			Func<(int X, int Y), (int X, int Y)> envolver, out (int X, int Y) meta)
		{
			meta = default;
			if (nivelada)
				return Accion.Terminar;
			for (var k = (short)indice; k < Espiral.Celdas.Length; k++)
			{
				var i = (int)k;
				if (!Espiral.BuscarHaciaDentro(cx, cy, ref i, erodible))
					continue;
				meta = envolver((cx + Espiral.Celdas[i].X, cy + Espiral.Celdas[i].Y));
				if (i >= 1)
					indice = i - 1;
				return meta == actual ? Accion.BajarAqui : Accion.Ir;
			}
			return Accion.Terminar;
		}
	}
}
