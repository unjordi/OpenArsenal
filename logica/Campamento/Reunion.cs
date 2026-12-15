namespace OpenArsenal.Logica.Campamento
{
	// PUNTO DE REUNIÓN de una guarnición (objeto Squad, vtable 0x4a9c98; al crearse, vslot 0x280 = ~FUN_00426b48 pone todos sus puntos
	// +0x78…+0x84 en la celda del objeto y la fuerza reunida +0x86 en 0): al asignarse a su edificio (FUN_00426b98) copia los cupos de su
	// categoría y toma dos celdas del edificio: +0x78 = vslot 0xb4 (TIERRA) y +0x7a = vslot 0xb8 (AGUA); se reúne (+0x80/+0x82/+0x84,
	// vslot 0xc4 = FUN_00426b16; las dos celdas las devuelven los vslot 0xb4/0xb8 del Squad = FUN_004289a3 / FUN_004289b1) en la de tierra salvo las NAVALES (vslot 0x2c = ~FUN_00426b37: categoría 3 astillero o 6 plataforma).
	//  · vslot 0xb4 por defecto (FUN_0040a30c): la esquina inferior derecha de la huella (x + n − 1, y + n − 1; n = tabla de edificios +0).
	//  · aeródromo 0xb4 (FUN_0040d92d): (x + 3, y + 2).
	//  · astillero, según su variante costera +0x4c: 0xb4 (FUN_0040d0a8) 0/1 → (x + 3, y + 3), 2/3 → (x, y); 0xb8 (FUN_0040d0f7) 0 → (x, y − 1),
	//    1 → (x − 1, y), 2 → (x + 3, y + 4), 3 → (x + 4, y + 3).
	//  · refinería 0xb8 (FUN_0040c6f9), según su variante: 0 → (x + 1, y − 1), 1 → (x − 1, y + 1), 2 → (x + 1, y + 3), 3 → (x + 3, y + 1).
	//  · punto 0xc0 del HQ (FUN_00461493): (x + 3, y + 3).
	//  · plataforma 0xb8 (FUN_0040deb2): (x + 2, y + 2) · 0xb8 por defecto (FUN_0040c3fe): (x, y).
	// Las celdas salen sin envolver: quien las usa las envuelve (FUN_0043111c / FUN_00431140), como el exe. Sin llamador en el Motor todavía.
	public enum TipoReunion { Normal, Astillero, Aerodromo, Plataforma, Refineria }

	public static class Reunion
	{
		public static (int X, int Y) Tierra(TipoReunion t, int x, int y, int n, int variante) => t switch
		{
			TipoReunion.Aerodromo => (x + 3, y + 2),
			TipoReunion.Astillero => variante < 2 ? (x + 3, y + 3) : (x, y),
			_ => (x + n - 1, y + n - 1),
		};

		public static (int X, int Y) Agua(TipoReunion t, int x, int y, int variante) => t switch
		{
			TipoReunion.Plataforma => (x + 2, y + 2),
			TipoReunion.Refineria => variante switch { 0 => (x + 1, y - 1), 1 => (x - 1, y + 1), 2 => (x + 1, y + 3), 3 => (x + 3, y + 1), _ => (x, y) },
			TipoReunion.Astillero => variante switch { 0 => (x, y - 1), 1 => (x - 1, y), 2 => (x + 3, y + 4), 3 => (x + 4, y + 3), _ => (x, y) },
			_ => (x, y),
		};

		public static (int X, int Y) PuntoHQ(int x, int y) => (x + 3, y + 3);

		// la guarnición se reúne en TIERRA salvo las de categoría 3 y 6 (FUN_00426b37 = ¿de tierra? → aquí su negación)
		public static bool Naval(int categoria) => categoria == 3 || categoria == 6;

		public static (int X, int Y) Punto(int categoria, TipoReunion t, int x, int y, int n, int variante) =>
			Naval(categoria) ? Agua(t, x, y, variante) : Tierra(t, x, y, n, variante);
	}
}
