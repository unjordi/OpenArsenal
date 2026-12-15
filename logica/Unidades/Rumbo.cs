namespace OpenArsenal.Logica.Unidades
{
	// RUMBOS de 16 (0 = oeste, 4 = norte, 8 = este, 12 = sur; la convención de los sprites):
	// · DesdeDelta (FUN_0041a9f8): rumbo de un desplazamiento en píxeles YA envuelto (~FUN_0043130f/0043133b = toroide); (0,0) → 0xff.
	//   Sectores por razón de |dx|:|dy| (5:1, 3:2), sin trigonometría: casi horizontal/vertical → 0/8 o 4/12; más de 3:2 → los
	//   rumbos impares vecinos; el resto → las diagonales 2/6/10/14.
	// · Diferencia: destino − origen llevado a −8..8 (8 queda positivo).
	// · Paso: un paso (±1, & 15) hacia el destino; false si ya está.
	public static class Rumbo
	{
		public const int Ninguno = 0xff;

		public static int DesdeDelta(int dx, int dy)
		{
			if (dx == 0 && dy == 0)
				return Ninguno;
			int ax = System.Math.Abs(dx), ay = System.Math.Abs(dy);
			if (ay * 5 < ax)
				return dx < 1 ? 0 : 8;
			if (ax * 5 < ay)
				return dy < 1 ? 4 : 12;
			if (ay * 3 < ax * 2)
				return dx < 1 ? (dy < 1 ? 1 : 15) : (dy < 1 ? 7 : 9);
			if (ax * 3 < ay * 2)
				return dx < 1 ? (dy < 1 ? 3 : 13) : (dy < 1 ? 5 : 11);
			return dx < 1 ? (dy < 1 ? 2 : 14) : (dy < 1 ? 6 : 10);
		}

		// FUN_0041ad66
		public static int Diferencia(int desde, int hacia)
		{
			var d = hacia - desde;
			return d > 8 ? d - 16 : d < -8 ? d + 16 : d;
		}

		// DESVÍO (FUN_00406aa8): cuántos rumbos hay entre el rumbo actual y la dirección al punto (|Diferencia|, 0..8); sin
		// desplazamiento devuelve Ninguno (0xff, lo que queda en EAX). Lo usa la puntería del combate aéreo (pendiente de portar).
		public static int Desvio(int rumbo, int dx, int dy)
		{
			var hacia = DesdeDelta(dx, dy);
			return hacia == Ninguno ? Ninguno : System.Math.Abs(Diferencia(rumbo, hacia));
		}

		// FUN_0041ad88
		public static bool Paso(ref int rumbo, int hacia)
		{
			var d = Diferencia(rumbo, hacia);
			if (d == 0)
				return false;
			rumbo = (rumbo + (d < 1 ? -1 : 1)) & 15;
			return true;
		}
	}
}
