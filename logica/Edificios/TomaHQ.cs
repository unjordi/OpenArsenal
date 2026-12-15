namespace OpenArsenal.Logica.Edificios
{
	// TOMA DEL HQ (docs/diseno-juego.md §Toma del HQ; FUN_00461d69): si captor y dueño NO son aliados → aviso 0xed al captor y 0xec al
	// dueño, puntuación 10 "HQ Captured" (+2000) al captor (víctima = dueño) y 11 "HQ Conquered" (−2000) al dueño; y si el captor no es el
	// dueño ORIGINAL del HQ (+0x1d) le roba la tecnología (une lo investigado del dueño) → aviso 0xee si ganó algo.
	public static class TomaHQ
	{
		public const int AvisoCaptor = 0xed, AvisoDueno = 0xec, AvisoTecnologia = 0xee, EventoCaptura = 10, EventoConquista = 11;

		public enum Resultado { SinEfecto, SinRobo, ConRobo }

		// INICIO DE LA CAPTURA (trabajo 0x3f InitCapt, FUN_0042e32c): con el HQ enlazado (enlace 4) de un dueño en guerra con el suyo
		// (FUN_00411a22), guarda la celda (x − 1, y − 1) del HQ en +0x48/+0x49, recalcula su huella (vslot 0x3a8), vacía esa celda de la
		// rejilla de objetos (FUN_00455e85) y saca el trabajo; si no, se detiene (vslot 0x1ac). Devuelve la celda o null.
		public static (int X, int Y)? IniciarCaptura(bool hayHQ, bool enGuerra, int hqX, int hqY, System.Func<int, int> envolverX,
			System.Func<int, int> envolverY)
		{
			if (!hayHQ || !enGuerra)
				return null;
			return ((byte)envolverX(hqX - 1), (byte)envolverY(hqY - 1));
		}

		public static Resultado Resolver(bool aliados, bool captorEsOriginal) =>
			aliados ? Resultado.SinEfecto : captorEsOriginal ? Resultado.SinRobo : Resultado.ConRobo;
	}
}
