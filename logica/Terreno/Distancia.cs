using System;

namespace OpenArsenal.Logica.Terreno
{
	// DISTANCIA ENTRE CELDAS (FUN_0043121b). Toroidal = la del exe (0.2, mundo que envuelve). Celdas = sin envolver; coincide con el exe
	// mientras |dx| y |dy| ≤ medio mapa (prueba_distancia.py).
	public static class Distancia
	{
		public static int Celdas(int ax, int ay, int bx, int by) => Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by));

		public static int Celdas((int X, int Y) a, (int X, int Y) b) => Celdas(a.X, a.Y, b.X, b.Y);

		// FUN_0043121b fiel, con envoltura: dx/dy de los bytes de la celda (x, y < 256); si dx > medio ancho → dx − ancho, si dx < −medio
		// ancho → dx + ancho (igual en y con el alto); medio = ancho / 2 y alto / 2 (DAT_004ca1b4/004ca1bc, fijados al cargar el escenario).
		public static int Toroidal(int ax, int ay, int bx, int by, int ancho, int alto)
		{
			int dx = (bx & 0xff) - (ax & 0xff), dy = (by & 0xff) - (ay & 0xff), mx = ancho / 2, my = alto / 2;
			if (dx > mx)
				dx -= ancho;
			else if (dx < -mx)
				dx += ancho;
			if (dy > my)
				dy -= alto;
			else if (dy < -my)
				dy += alto;
			return Math.Max(Math.Abs(dx), Math.Abs(dy));
		}
	}
}
