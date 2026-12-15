// GENERADO por herramientas/motor-datos.py desde docs/tabla-edificios.csv — no editar a mano.
namespace OpenArsenal.Motor.Datos
{
	// Tabla de edificios del exe (0x4b7cd4 + tipo·0x40), por tipo 0–12.
	public static class Edificios
	{
		public static readonly string[] Nombre = { "House", "Factory", "Furnace", "Shipyard", "Airfield", "Refinery", "Bunker", "RadarBlock", "Rotonde", "TechCenter", "Base(HQ)", "Platform", "Mine" };
		public static readonly byte[] Huella = { 3, 4, 3, 4, 5, 3, 2, 3, 3, 4, 5, 2, 3 };   // +0x2: lado de la huella en celdas (vslot 0xa4 = FUN_0040a295)
		public static readonly byte[] Tech = { 255, 0, 255, 2, 3, 255, 1, 22, 44, 45, 255, 255, 255 };   // 0x4b7ce0: investigación requerida (255 = ninguna)
		// +4/+5 (DAT_004b7cd8/9): primer y último tipo de unidad que produce (0xff = ninguno; FUN_0040b5be)
		public static readonly byte[] ProduceDesde = { 255, 0, 255, 19, 29, 255, 39, 255, 42, 15, 255, 255, 255 };
		public static readonly byte[] ProduceHasta = { 255, 14, 255, 28, 38, 255, 41, 255, 43, 17, 255, 255, 255 };
		public static readonly ushort[] Costo = { 1000, 2000, 2000, 5000, 10000, 2000, 5000, 10000, 20000, 50000, 20000, 0, 0 };   // +0x6 u16: costo en finanzas (la orden de obra 0x498)
		public static readonly ushort[] AvisoCompleto = { 854, 857, 856, 858, 859, 855, 860, 862, 861, 863, 0, 0, 0 };   // +0x20 u16: texto al terminar la obra
		// almacén que suma al tope del dueño en cada recuento (vslot 0x320 = FUN_0040a2ac): +0x14 finanzas · +0x18 metal · +0x1c combustible
		public static readonly int[] AlmacenFinanzas = { 1000, 5000, 0, 5000, 10000, 0, 0, 5000, 0, 20000, 20000, 0, 0 };
		public static readonly int[] AlmacenMetal = { 1000, 5000, 20000, 10000, 0, 0, 0, 1000, 0, 0, 20000, 0, 0 };
		public static readonly int[] AlmacenCombustible = { 1000, 5000, 0, 5000, 10000, 20000, 0, 1000, 0, 0, 20000, 0, 0 };
		// golpe (FUN_0040bff2): vida máxima u16 0x4b7cdc (0x16c = FUN_0040bd21) · blindaje % 0x4b7cde · factor de XP del atacante 0x4b7cdf
		// (0x110 = FUN_0040beeb)
		public static readonly ushort[] VidaMax = { 400, 400, 400, 500, 600, 400, 400, 500, 600, 700, 1000, 1000, 1000 };
		public static readonly byte[] Blindaje = { 30, 40, 30, 40, 40, 30, 50, 40, 50, 60, 60, 60, 60 };
		public static readonly byte[] FactorXp = { 0, 20, 10, 30, 40, 10, 10, 30, 40, 50, 40, 0, 0 };
		// id del efecto de demolición (vslot 0x27c; astillero, refinería y HQ + 2·variante)
		public static readonly byte[] Demolicion = { 55, 57, 61, 65, 73, 77, 85, 87, 90, 92, 94, 104, 106 };
		// máscara de huella (vslot 0x260; docs/tabla-mascaras-edificio.csv, de FUN_0040e8ff y sus casos por tipo FUN_0040e9af, FUN_0040e9c6,
		// FUN_0040e9e3, FUN_0040e9f6, FUN_0040ea1a, FUN_0040ea24, FUN_0040ea2d): celdas con 1 = marcadas 0x100 en la rejilla;
		// astillero y refinería por variante (0x260 = FUN_0040a0a3: base + variante·huella²), HQ por nación (+0x4c; FUN_0046168f); la máscara es la vslot 0x260 = FUN_0040a08e
		static readonly byte[][][] mascaras = { new[] { new byte[] { 1, 1, 0, 1, 1, 0, 0, 0, 0 } }, new[] { new byte[] { 0, 1, 0, 0, 1, 1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0 } }, new[] { new byte[] { 1, 1, 0, 1, 1, 0, 0, 0, 0 } }, new[] { new byte[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0 }, new byte[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0 }, new byte[] { 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }, new byte[] { 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 } }, new[] { new byte[] { 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 } }, new[] { new byte[] { 1, 1, 1, 1, 1, 1, 0, 0, 0 }, new byte[] { 1, 1, 0, 1, 1, 0, 1, 1, 0 }, new byte[] { 0, 0, 0, 1, 1, 1, 1, 1, 1 }, new byte[] { 0, 1, 1, 0, 1, 1, 0, 1, 1 } }, new[] { new byte[] { 1, 0, 0, 0 } }, new[] { new byte[] { 1, 1, 0, 1, 1, 0, 0, 0, 0 } }, new[] { new byte[] { 1, 1, 0, 1, 1, 0, 0, 0, 0 } }, new[] { new byte[] { 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0 } }, new[] { new byte[] { 0, 1, 1, 0, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0 }, new byte[] { 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0 }, new byte[] { 0, 1, 1, 0, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0 }, new byte[] { 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0 }, new byte[] { 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0 } }, new[] { new byte[] { 1, 1, 1, 1 } }, new[] { new byte[] { 1, 1, 0, 1, 1, 0, 0, 0, 0 } } };
		public static byte[] Mascara(int tipo, int variante) => mascaras[tipo][mascaras[tipo].Length > 1 ? variante : 0];
	}
}
