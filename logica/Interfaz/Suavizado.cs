using System;

namespace OpenArsenal.Logica.Interfaz
{
	// MOVIMIENTO SUAVIZADO de la interfaz: FUN_0047c6d3(tabla, restante, velocidad) → velocidad nueva. Las tablas son escalones de
	// velocidad (0, v1, v2, …, 0). Acelera un escalón mientras la suma de escalones (la distancia de frenado) no pase lo que falta; si ya
	// la pasa, frena al escalón anterior; sin distancia (o en sentido contrario) frena con FUN_0047c69c.
	public static class Suavizado
	{
		// 0x4c521c: ventanas que se deslizan (FUN_0047c750)
		public static readonly short[] Ventana = { 0, 1, 2, 4, 8, 12, 16, 20, 24, 28, 32, 36, 38, 0 };

		// 0x4c3f90: el bono que pasa al total en la pantalla de fin (FUN_00463ed1)
		public static readonly short[] Conteo = { 0, 1, 2, 4, 6, 8, 14, 22, 36, 58, 94, 152, 246, 340, 398, 434, 456, 470, 500, 0 };

		// 0x4c5238: desplazamiento suave de las LISTAS (FUN_0047d1ea en ScrollPanel, SongPanel y FileList; vtables 0x4af380, 0x4b19e8, 0x4b1b54, 0x4b3860, 0x4b47ec)
		public static readonly short[] Panel = { 0, 1, 1, 2, 4, 8, 14, 20, 26, 30, 34, 36, 0 };

		// FUN_0047c69c: el mayor escalón menor que |velocidad| (con el signo de la velocidad)
		public static int Frenar(short[] t, int velocidad)
		{
			var v = Math.Abs(velocidad);
			var i = 1;
			while (t[i] != 0 && t[i] < v)
				i++;
			return velocidad < 0 ? -t[i - 1] : t[i - 1];
		}

		public static int Paso(short[] t, int restante, int velocidad)
		{
			if (restante == 0 || (long)restante * velocidad < 0)
				return Frenar(t, velocidad);
			var v = Math.Abs(velocidad);
			var r = Math.Abs(restante);
			var suma = 0;
			var i = 1;
			int escalon;
			while (true)
			{
				escalon = t[i];
				if (escalon == 0)
					break;
				suma += escalon;
				if (r < suma)
					break;
				if (v < escalon)
					break;
				i++;
			}

			if (r < suma || escalon == 0)
				escalon = t[i - 1];
			return restante < 0 ? -escalon : escalon;
		}
	}
}
