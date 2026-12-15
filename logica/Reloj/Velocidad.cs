namespace OpenArsenal.Logica.Reloj
{
	// VELOCIDAD DE JUEGO (FUN_0044dad1 → DAT_004c4d6c): el marcapasos (~FUN_004715e3) levanta el pulso de simulación cada N centésimas
	// de segundo según el nivel elegido: 0 → 8 · 1 → 6 · 3 → 3 · 4 → 2 · cualquier otro (el 2, normal y por defecto) → 4. Son 5
	// niveles, no 6.
	public static class Velocidad
	{
		public static int CentesimasPorPulso(int nivel) => nivel switch
		{
			0 => 8,
			1 => 6,
			3 => 3,
			4 => 2,
			_ => 4,
		};
	}
}
