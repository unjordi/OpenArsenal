namespace OpenArsenal.Logica.Unidades
{
	// DERRIBO Y CAÍDA DEL AVIÓN EN VUELO (clase Flying).
	// · Derribado (FUN_00407b4d, vslot 0x244 = la muerte de la unidad en esta clase): el avión NO muere en el acto. Borra +0x32 & 0x2040
	//   y, si queda LISTA (vslot 0x1ac), avisa de su baja (~FUN_00455f2c), pasa al modo de vuelo 3 = CAYENDO (vslot 0x3e8) y da la voz 10
	//   por proximidad (vslot 0x27c con la voz de su clase, vslot 0x278).
	// · Se estrella (FUN_00407ad1, vslot 0x39c al tocar el suelo): borra +0x32 & 0x6040, muere con aviso y puntuación (FUN_00418b98 con
	//   aviso), lanza la explosión del byte +4 de su tabla de vuelo (0x4b7680 + (tipo − 0x2d)·0x10) de su punto al de un píxel arriba,
	//   los efectos de muerte (vslot 0x264) y deja un CRÁTER en su celda (FUN_0043291c = TerrenoMutable.Craterizar).
	public static class Derribo
	{
		public const int OffsetExplosion = 4;
		public const ushort BorrarAlDerribar = 0x2040, BorrarAlEstrellarse = 0x6040;



		// Cae = avisar la baja, modo 3 y voz 10 (las tres o ninguna)
		public static (ushort Banderas32, bool Cae) Derribado(ushort banderas32, System.Func<bool> lista)
		{
			var b = (ushort)(banderas32 & ~BorrarAlDerribar);
			return (b, lista());
		}

		// tablaVuelo: los 16 bytes de su clase; devuelve la explosión y su trayecto en píxeles, y la celda del cráter
		public static (ushort Banderas32, int Explosion, (int X, int Y) Desde, (int X, int Y) Hasta, (int X, int Y) Crater) Estrellarse(
			ushort banderas32, byte[] tablaVuelo, (int X, int Y) px, (int X, int Y) celda) =>
			((ushort)(banderas32 & ~BorrarAlEstrellarse), tablaVuelo[OffsetExplosion], px, (px.X, px.Y - 1), celda);

	}
}
