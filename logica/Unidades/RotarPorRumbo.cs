namespace OpenArsenal.Logica.Unidades
{
	// GIRAR UN DESPLAZAMIENTO POR RUMBO (FUN_0040519a, leído del ensamblador; Ghidra perdió los argumentos de __ftol): con las tablas
	// de 16 rumbos 0x4c4e18 (Cos10) y 0x4c4e58 (Sen10) y las constantes sen/cos de 67,5° (Sen675, Cos675). Diferenciales
	// prueba_rotar_rumbo.py y prueba_rotar_boca.py con el exe inicializado:
	//   a = float(−x) · Cos10[r]                         (float)
	//   b = float(y) · cos67,5 − float(x) · Sen10[r] · sen67,5   (en la FPU, guardado en float)
	// y cada uno pasa a entero truncando (__ftol) y redondeando a mano: si lo que queda es > 0,5 suma 1, si es < −0,5 resta 1.
	// NOTA DEL REMAKE: el exe calcula b con la precisión extendida de la x87; aquí en double (la prueba diferencial lo compara).
	public static partial class Trig
	{
		// Las tablas vienen en el binario como enteros ×10 redondeados, pero FUN_00471c7f las reescribe al arrancar con el coseno y el seno
		// reales en float: el juego usa ESOS (bits exactos abajo).
		static readonly float[] Cos10 = Float(0x3f800000, 0x3f6c835e, 0x3f3504f3, 0x3ec3ef15, 0x80000000, 0xbec3ef15, 0xbf3504f3, 0xbf6c835e, 0xbf800000, 0xbf6c835e, 0xbf3504f3, 0xbec3ef15, 0xa50d3132, 0x3ec3ef15, 0x3f3504f3, 0x3f6c835e);
		static readonly float[] Sen10 = Float(0x248d3132, 0x3ec3ef15, 0x3f3504f3, 0x3f6c835e, 0x3f800000, 0x3f6c835e, 0x3f3504f3, 0x3ec3ef15, 0x248d3132, 0xbec3ef15, 0xbf3504f3, 0xbf6c835e, 0xbf800000, 0xbf6c835e, 0xbf3504f3, 0xbec3ef15);

		static float[] Float(params uint[] bits) => System.Array.ConvertAll(bits, b => System.BitConverter.Int32BitsToSingle(unchecked((int)b)));
		// sen/cos de 67,5° que calcula FUN_0040516d (entrada FUN_00405168) al arrancar: 0x4c7e98 = sin, 0x4c7e90 = cos, en float
		static readonly float Sen675 = (float)System.Math.Sin(3 * System.Math.PI / 8), Cos675 = (float)System.Math.Cos(3 * System.Math.PI / 8);

		public static (short X, short Y) RotarPorRumbo(int rumbo, short x, short y)
		{
			float a = (float)(-x) * Cos10[rumbo];
			float b = (float)((double)(float)y * Cos675 - (double)(float)x * Sen10[rumbo] * Sen675);
			return (Redondear(a), Redondear(b));
		}

		static short Redondear(float v)
		{
			var e = (short)(long)v;
			float resto = v - e;
			if (resto > 0.5)
				e++;
			else if (resto < -0.5)
				e--;
			return e;
		}
	}
}
