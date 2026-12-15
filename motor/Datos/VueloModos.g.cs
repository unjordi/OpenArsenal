// GENERADO por herramientas/tabla-vuelo-modos.py desde el exe (0x4b77a8 + modo·0x88) — no editar a mano.
namespace OpenArsenal.Motor.Datos
{
	// Modos de vuelo 0–4 (FUN_00405f06 / FUN_00405d94), por etapa (+0x6c).
	public static class VueloModos
	{
		public static readonly byte[][] Sprite = { new byte[] { 32, 32, 48, 48, 48, 48, 32, 32, 0, 0, 64, 64, 80, 80, 80, 80, 64, 64 }, new byte[] { 32, 32, 48, 48, 48, 48, 48, 48, 32, 32, 0, 0, 0, 0, 0, 0, 0, 0 }, new byte[] { 0, 0, 64, 64, 80, 80, 80, 80, 80, 80, 64, 64, 0, 0, 0, 0, 0, 0 }, new byte[] { 0, 32, 32, 48, 48, 48, 48, 48, 48, 48, 48, 48, 48, 48, 48, 48, 48, 48 }, new byte[] { 32, 32, 48, 48, 48, 48, 48, 48, 48, 48, 0, 0, 0, 0, 0, 0, 0, 0 } };
		public static readonly sbyte[][] PasoX = { new sbyte[] { 3, 3, 3, 3, 3, 3, 3, 3, 2, 2, 3, 3, 3, 3, 3, 3, 3, 3 }, new sbyte[] { 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 2, 1, 0, 0, 0, 0, 0, 0 }, new sbyte[] { 1, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 0, 0, 0, 0, 0, 0 }, new sbyte[] { 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3 }, new sbyte[] { 4, 4, 4, 3, 3, 3, 3, 3, 3, 3, 0, 0, 0, 0, 0, 0, 0, 0 } };
		public static readonly sbyte[][] PasoY = { new sbyte[] { 2, 3, 5, 5, 5, 5, 3, 2, 0, 0, -2, -3, -5, -5, -5, -5, -3, -2 }, new sbyte[] { 2, 3, 5, 5, 5, 5, 5, 5, 3, 2, 0, 0, 0, 0, 0, 0, 0, 0 }, new sbyte[] { 0, 0, -2, -3, -5, -5, -5, -5, -5, -5, -3, -2, 0, 0, 0, 0, 0, 0 }, new sbyte[] { 0, 2, 3, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5 }, new sbyte[] { 1, 2, 5, 5, 5, 5, 5, 5, 5, 5, 0, 0, 0, 0, 0, 0, 0, 0 } };
		public static readonly short[][] PosX = { new short[] { -156, -138, -120, -102, -84, -66, -48, -30, -12, 0, 12, 30, 48, 66, 84, 102, 120, 138, -156 }, new short[] { -198, -180, -162, -144, -126, -108, -90, -72, -54, -36, -18, -6, 0, 0, 0, 0, 0, 0, -198 }, new short[] { 0, 6, 18, 36, 54, 72, 90, 108, 126, 144, 162, 180, 0, 0, 0, 0, 0, 0, 198 }, new short[] { -324, -306, -288, -270, -252, -234, -216, -198, -180, -162, -144, -126, -108, -90, -72, -54, -36, -18, -324 }, new short[] { -156, -132, -108, -84, -66, -48, -30, -12, 6, 24, 0, 0, 0, 0, 0, 0, 0, 0, -156 } };
		public static readonly short[][] PosY = { new short[] { 0, 12, 30, 60, 90, 120, 150, 168, 180, 180, 180, 168, 150, 120, 90, 60, 30, 12, -180 }, new short[] { 0, 12, 30, 60, 90, 120, 150, 180, 210, 228, 240, 240, 0, 0, 0, 0, 0, 0, -240 }, new short[] { 240, 240, 240, 228, 210, 180, 150, 120, 90, 60, 30, 12, 0, 0, 0, 0, 0, 0, -240 }, new short[] { 0, 0, 12, 30, 60, 90, 120, 150, 180, 210, 240, 270, 300, 330, 360, 390, 420, 450, -480 }, new short[] { 0, 6, 18, 48, 78, 108, 138, 168, 198, 228, 0, 0, 0, 0, 0, 0, 0, 0, -180 } };
		public static readonly byte[] Ultima = { 17, 11, 11, 17, 9 };
		public static readonly uint[] Bandera = { 0x8000000, 0x20000000, 0x10000000, 0x40000000, 0x8000000 };
		// arma de la explosión al estrellarse (FUN_00407ad1): byte +4 de 0x4b7680 + (tipo − 0x2d)·0x10, tipos 45–54
		public static readonly byte[] ArmaChoque = { 33, 33, 33, 33, 33, 34, 34, 34, 35, 33 };
		// registro entero de 0x10 B de la tabla de vuelo por tipo 45–54 (0x4b7680 + (tipo − 0x2d)·0x10): +0 arma aire-aire (0x3a0),
		// +1 arma de tierra, +2 bomba, +3 carga, +4 arma del choque
		public static readonly byte[][] Registro = { new byte[] { 0, 0, 0, 0, 33, 0, 25, 0, 136, 141, 76, 0, 0, 0, 0, 0 }, new byte[] { 2, 1, 0, 0, 33, 0, 25, 0, 184, 141, 76, 0, 192, 141, 76, 0 }, new byte[] { 2, 1, 0, 6, 33, 0, 25, 0, 216, 141, 76, 0, 240, 141, 76, 0 }, new byte[] { 2, 3, 18, 4, 33, 0, 50, 0, 216, 141, 76, 0, 240, 141, 76, 0 }, new byte[] { 4, 3, 0, 0, 33, 0, 50, 0, 184, 141, 76, 0, 192, 141, 76, 0 }, new byte[] { 0, 0, 17, 10, 34, 0, 50, 0, 16, 142, 76, 0, 0, 0, 0, 0 }, new byte[] { 0, 0, 17, 20, 34, 0, 80, 0, 16, 142, 76, 0, 0, 0, 0, 0 }, new byte[] { 0, 0, 17, 25, 34, 0, 110, 0, 16, 142, 76, 0, 0, 0, 0, 0 }, new byte[] { 4, 3, 0, 0, 35, 0, 80, 0, 120, 141, 76, 0, 0, 0, 0, 0 }, new byte[] { 4, 3, 0, 8, 33, 0, 50, 0, 216, 141, 76, 0, 240, 141, 76, 0 } };
		// DAT_004b7a50 (x, y) y DAT_004b7a52 (z): boca de la ráfaga 0x340 (FUN_0041a1bc) del 47/50 mejorado (FUN_00407d50)
		public static readonly sbyte[] BocaRafaga = { 5, -10, 3 };
		// DAT_004b7a55 (x, y) y DAT_004b7a57 (z): boca de los cohetes del Jet en vuelo 54 (FUN_00408108 / FUN_00408175)
		public static readonly sbyte[] BocaJet = { 3, -8, 3 };
	}
}
