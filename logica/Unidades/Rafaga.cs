namespace OpenArsenal.Logica.Unidades
{
	// RÁFAGA de los lanzacohetes: su disparo (vslot 0x330) llama a la ráfaga genérica (vslot 0x340 = FUN_0041a1bc) con el arma 0x17, su
	// boca y estos parámetros:
	// · Katucha (FUN_00416fac): rumbo = +0x4d, boca (DAT_004b91dc..de) = (−4, −5, −14), desplazamiento 5, 3 tiros, cada 5 ticks.
	// · Rocket Launcher (FUN_0047132e): rumbo = +0x70, boca (DAT_004c4d61..63) = (8, −3, −6), desplazamiento 3, 2 tiros, cada 5 ticks.
	// La cuenta (FUN_0041a1bc): si la recarga está en 0 arranca en la recarga del arma (tabla de armas +0xc); transcurrido = recarga −
	// cuenta; el tiro k = transcurrido / cada sale si k < tiros y transcurrido = k·cada, con la boca desplazada k·desplazamiento en y.
	public readonly struct Rafaga
	{
		public readonly sbyte BocaX, BocaY, BocaZ;
		public readonly int Desplazamiento, Tiros, Cada;
		public Rafaga(sbyte x, sbyte y, sbyte z, int desplazamiento, int tiros, int cada)
		{
			BocaX = x; BocaY = y; BocaZ = z; Desplazamiento = desplazamiento; Tiros = tiros; Cada = cada;
		}

		public const int Arma = 0x17;
		public static readonly Rafaga Katucha = new Rafaga(-4, -5, -14, 5, 3, 5);
		public static readonly Rafaga RocketLauncher = new Rafaga(8, -3, -6, 3, 2, 5);

		// devuelve el índice del tiro que sale con esta cuenta (−1 = ninguno) y la boca de ese tiro, sin girar por el rumbo
		public (int Tiro, sbyte X, sbyte Y, sbyte Z) Tiro(int recargaArma, ref int cuenta)
		{
			if ((short)cuenta == 0)
				cuenta = recargaArma;
			var t = (ushort)(recargaArma - cuenta);
			var k = (ushort)(t / (byte)Cada);
			if (k < (byte)Tiros && t == k * (byte)Cada)
				return (k, BocaX, (sbyte)(BocaY + k * Desplazamiento), BocaZ);
			return (-1, 0, 0, 0);
		}
	}
}
