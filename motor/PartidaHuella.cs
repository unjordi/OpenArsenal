namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>Conjunto 0x4c8e28 (lo arma FUN_0041b3d6 al empezar): los tiles de mina, 0xcf y 0xb0…0xbf.</summary>
		internal static bool TileDeMina(int tile) => tile == 0xcf || tile is >= 0xb0 and <= 0xbf;

		/// <summary>Vslot 0x2c8 de los edificios: ¿la celda (x + dx, y + dy) de la huella sirve? La llama la huella de colocación
		/// (FUN_00458af2) por cada celda, con último = huella − 1. Casa, fábrica, fundición, aeródromo, búnker, radar, rotonda, centro y HQ =
		/// FUN_00458169 (la palabra &amp; 0xf800 == 0x800: construible y explorada) · plataforma (11) = FUN_0045819c (tile 0x1f) · mina (12) =
		/// FUN_004581ca (tile en 0x4c8e28) · astillero y refinería (3, 5) = FUN_004581f9 (por la variante +0x4c del prototipo, el lado del
		/// agua con tile de costa y el resto construible, sin 0xf000). Lecturas con la celda envuelta (FUN_00430ce6 / FUN_00430c86 /
		/// FUN_00430d64).</summary>
		public bool CeldaDeHuella(int tipo, int variante, int x, int y, int dx, int dy, int ultimo) => CeldaDeHuella(Mundo, tipo, variante, x, y, dx, dy, ultimo);

		public static bool CeldaDeHuella(Mundo m, int tipo, int variante, int x, int y, int dx, int dy, int ultimo)
		{
			int cx = x + dx, cy = y + dy;
			return tipo switch
			{
				11 => Logica.Construccion.Colocacion.CeldaPlataforma(m.Tile(cx, cy)),
				12 => Logica.Construccion.Colocacion.CeldaMina(m.Tile(cx, cy), TileDeMina),
				3 or 5 => Logica.Construccion.Colocacion.CeldaCostera(m.Celda(cx, cy), variante, dx, dy, ultimo, Logica.Construccion.Colocacion.EsCosta),
				_ => Logica.Construccion.Colocacion.CeldaEdificio(m.Celda(cx, cy)),
			};
		}
	}
}
