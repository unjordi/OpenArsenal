namespace OpenArsenal.Logica.Terreno
{
	// FUN_00467005: si la celda es un MUELLE (tile 0x4a / 0x4d / 0x50 / 0x53) devuelve la celda de agua de ENFRENTE (y + 1 / y − 1 /
	// x − 1 / x + 1); si no, la misma celda. Lo usan el ferry y la IA para embarcar. La celda sale sin envolver: los llamadores del
	// Motor (Ferry, SitiosEdificio, Partida) la envuelven con Mundo.Envolver, como FUN_0043111c / FUN_00431140 al final de FUN_00467005.
	public static class Muelle
	{
		// ¿ES MUELLE? (FUN_0042f7a8): el tile de la celda es 0x4a, 0x4d, 0x50 o 0x53.
		public static bool EsMuelle(int tile) => (ushort)tile is 0x4a or 0x4d or 0x50 or 0x53;

		public static (int X, int Y) Frente(int tile, int x, int y) => tile switch
		{
			0x4a => (x, y + 1),
			0x4d => (x, y - 1),
			0x50 => (x - 1, y),
			0x53 => (x + 1, y),
			_ => (x, y),
		};
	}
}
