// GENERADO por herramientas/tabla-barcos.py desde el exe: NO editar a mano.
namespace OpenArsenal.Motor.Datos
{
	// Tablas de los barcos de guerra por rumbo del casco (+0x4d).
	public static class Barcos
	{
		// DAT_004ba3ec: rumbo de reposo del lanzador de misiles (FUN_00467c33)
		public static readonly short[] ReposoLanzador = { 8, 9, 10, 11, 12, 13, 14, 15, 0, 1, 2, 3, 4, 5, 6, 7 };
		// DAT_004c459c: cañón del destructor (FUN_00467f9e)
		public static readonly (int X, int Y)[] CanonDestructor = { (-12, 0), (-10, -4), (-8, -7), (-3, -8), (0, -8), (3, -8), (8, -7), (10, -4), (12, 0), (11, 4), (8, 6), (4, 8), (0, 8), (-4, 8), (-8, 6), (-11, 4) };
		// DAT_004c45bc: boca de la carga de profundidad (FUN_00467ec7)
		public static readonly (int X, int Y)[] BocaCarga = { (14, -1), (13, 3), (10, 6), (6, 9), (0, 10), (-6, 9), (-10, 6), (-13, 3), (-14, -1), (-12, -5), (-9, -8), (-4, -10), (0, -10), (4, -10), (9, -8), (12, -5) };
		// DAT_004c45e0 / DAT_004c4600: los dos cañones del crucero (FUN_00468633)
		public static readonly (int X, int Y)[] Canon1Crucero = { (-16, 0), (-15, -4), (-11, -8), (-6, -10), (0, -12), (5, -10), (10, -8), (14, -4), (16, 0), (15, 4), (12, 8), (7, 11), (0, 12), (-7, 11), (-11, 8), (-16, 4) };
		public static readonly (int X, int Y)[] Canon2Crucero = { (-10, -2), (-9, -4), (-7, -6), (-4, -8), (0, -10), (3, -8), (6, -6), (8, -4), (9, -2), (9, 1), (7, 3), (4, 5), (0, 5), (-4, 5), (-7, 3), (-9, 1) };
		// DAT_004c4620: lanzador de misiles del crucero (FUN_00468809)
		public static readonly (int X, int Y)[] LanzadorCrucero = { (19, 1), (18, 6), (14, 11), (8, 14), (0, 15), (-8, 14), (-15, 11), (-13, 6), (-20, 1), (-18, -4), (-13, -8), (-8, -11), (0, -12), (7, -11), (13, -8), (17, -4) };
		// DAT_004c45dc: boca del misil (x, y, z), girada por el lanzador (+0x72)
		public static readonly sbyte[] BocaMisil = { 4, 0, -7 };
		// DAT_004c4640: boca (x, y, z) de la ráfaga del crucero mejorado (FUN_00468633 → 0x340 = FUN_0041a1bc), girada por la torreta
		public static readonly sbyte[] BocaMejorado = { 8, -3, -5 };
		// DAT_004c4644 / DAT_004c4664: los dos cañones del acorazado (FUN_00468b0a); DAT_004c4684: su torreta de popa (FUN_00468bef)
		public static readonly (int X, int Y)[] Canon1Acorazado = { (-16, 0), (-15, -4), (-12, -8), (-7, -10), (0, -11), (6, -10), (11, -8), (14, -4), (16, 0), (15, 4), (11, 8), (7, 11), (0, 12), (-7, 11), (-12, 8), (-15, 4) };
		public static readonly (int X, int Y)[] Canon2Acorazado = { (-10, -2), (-10, -5), (-8, -7), (-4, -8), (0, -9), (3, -8), (7, -7), (9, -5), (10, -2), (9, 1), (7, 3), (4, 5), (0, 5), (-4, 5), (-8, 3), (-10, 1) };
		public static readonly (int X, int Y)[] PopaAcorazado = { (18, 0), (17, 6), (13, 9), (7, 12), (0, 14), (-8, 13), (-14, 9), (-18, 5), (-19, 0), (-17, -5), (-13, -9), (-7, -12), (0, -13), (7, -12), (12, -9), (17, -5) };
		// DAT_004c4d5c: boca (x, y, z) del disparo frontal del super tank (FUN_004712ed → 0x314)
		public static readonly sbyte[] BocaSuperTank = { 23, 0, -2 };
	}
}
