using System;

namespace OpenArsenal.Logica.Terreno
{
	// LÍNEA DESPEJADA (FUN_0045b735): de (x0, y0) a (x1, y1) con las diferencias envueltas (FUN_0045b691/0045b6c3), recorre por Bresenham
	// celda por celda (sin contar la de salida) y falla en la primera cuyo tile no esté en el conjunto (FUN_0045443e sobre la rejilla,
	// FUN_00430c86); true si llega. Mismo origen y destino → true.
	public static class Linea
	{
		public static bool Despejada(int x0, int y0, int dx, int dy, Func<int, int, bool> pasa)
		{
			if ((short)dx == 0 && (short)dy == 0)
				return true;
			int sx = (short)dx > 0 ? 1 : -1, sy = (short)dy > 0 ? 1 : -1;
			int ax = Math.Abs((short)dx), ay = Math.Abs((short)dy);
			int x = x0, y = y0;
			if (ay < ax)
			{
				var e = -ax;
				for (var n = ax; n != 0; n--)
				{
					e += ay * 2;
					x += sx;
					if (e >= 0)
					{
						e -= ax * 2;
						y += sy;
					}
					if (!pasa(x, y))
						return false;
				}
			}
			else
			{
				var e = -ay;
				for (var n = ay; n != 0; n--)
				{
					e += ax * 2;
					y += sy;
					if (e >= 0)
					{
						e -= ay * 2;
						x += sx;
					}
					if (!pasa(x, y))
						return false;
				}
			}
			return true;
		}
	}
}
