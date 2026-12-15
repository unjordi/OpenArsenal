namespace OpenArsenal.Logica.Unidades
{
	// GIRAR UN DESPLAZAMIENTO DE BOCA (leído del ensamblador). Con las tablas de 16 rumbos (Sen10, Cos10: ver RotarPorRumbo) y
	// K = Sen45 (abajo), sobre bytes con signo:
	//   FUN_00404f36 (x, y):  x' = y·Sen10[r] − x·Cos10[r] ;  y' = (−x·Sen10[r] − y·Cos10[r]) · K
	//   FUN_00405028 (x, y, z, escala s): los mismos por s, y z' = z · s
	// Cada uno (en float) se trunca (__ftol) a byte y se ajusta: x' e y' por su RESTO (> 0,5 → +1, < −0,5 → −1); z' por el VALOR entero
	// (z·s > 0,5 → +1, < −0,5 → −1: así lo hace el exe).
	// Los productos van en double: la FPU del exe corre a 53 bits (control 0x27F, como la deja Windows).
	public static partial class Trig
	{
		// K = sen 45° (0x4c7e94): la constante que guarda FUN_00404f18 → FUN_00404f1d al arrancar
		static readonly float Sen45 = (float)System.Math.Sin(System.Math.PI / 4);

		public static (sbyte X, sbyte Y) RotarBoca(int rumbo, sbyte x, sbyte y)
		{
			var r = (byte)rumbo;
			float a = (float)((double)y * Sen10[r] - (double)x * Cos10[r]);
			float b = (float)((-((double)x * Sen10[r]) - (double)y * Cos10[r]) * Sen45);
			return (PorResto(a), PorResto(b));
		}

		public static (sbyte X, sbyte Y, sbyte Z) RotarConEscala(int rumbo, sbyte x, sbyte y, sbyte z, float escala)
		{
			var r = (byte)rumbo;
			float a = (float)(((double)y * Sen10[r] - (double)x * Cos10[r]) * escala);
			float b = (float)((-((double)x * Sen10[r]) - (double)y * Cos10[r]) * Sen45 * escala);
			float c = (float)((double)z * escala);
			var zc = (sbyte)(long)c;
			if (c > 0.5)
				zc++;
			else if (c < -0.5)
				zc--;
			return (PorResto(a), PorResto(b), zc);
		}

		static sbyte PorResto(float v)
		{
			var e = (sbyte)(long)v;
			float resto = v - e;
			if (resto > 0.5)
				e++;
			else if (resto < -0.5)
				e--;
			return e;
		}
	}
}
