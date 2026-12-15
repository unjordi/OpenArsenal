namespace OpenArsenal.Logica.Unidades
{
	// SENO ENTERO del exe (tablas en TablaTrig.g.cs, generadas emulando FUN_00471c7f).
	public static partial class Trig
	{
		// FUN_00471d5d: normaliza el ángulo a 0..360 (negativos: + k·360; > 360: − k·360 con k = (a − 1) / 360) y devuelve
		// Seno512[a] · v >> 9 (desplazamiento aritmético)
		public static int Seno(short grados, int v)
		{
			int a = grados;
			if (a < 0)
				a = (short)(a + (short)((0x167u - (uint)a) / 0x168) * 0x168);
			if (a > 0x168)
				a = (short)(a + (short)((ulong)(uint)(a - 1) / 0x168) * -0x168);
			return Seno512[a] * v >> 9;
		}
	}
}
