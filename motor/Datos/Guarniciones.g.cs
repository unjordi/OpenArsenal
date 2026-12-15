// Generado por herramientas/tabla-guarniciones.py desde el exe V2.0D. No editar.
namespace OpenArsenal.Motor.Datos
{
	public static class Guarniciones
	{
		/// <summary>Clase de cada tipo de unidad (vslot 0x254 = FUN_00418360, DAT_004b91e4 + tipo·0x54).</summary>
		public static readonly byte[] Clase = { 1, 2, 3, 4, 5, 6, 7, 7, 8, 8, 8, 9, 9, 7, 10, 20, 21, 22, 23, 11, 12, 13, 14, 15, 16, 17, 18, 19, 17, 29, 30, 31, 32, 30, 33, 34, 34, 35, 30, 24, 25, 26, 27, 28, 13, 29, 30, 31, 32, 30, 33, 34, 34, 35 };
		/// <summary>Cupo de guarnición por categoría de edificio (DAT_004bb070 + categoría·0x28): 10 × {clase, alto, mínimo, actual}.</summary>
		public static readonly byte[][] Cupo =
		{
			new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new byte[] { 9, 8, 4, 0, 8, 4, 2, 0, 5, 1, 0, 0, 3, 2, 1, 0, 4, 4, 2, 0, 1, 6, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new byte[] { 9, 4, 2, 0, 8, 6, 3, 0, 7, 4, 2, 0, 5, 1, 1, 0, 3, 1, 1, 0, 1, 2, 2, 0, 6, 2, 1, 0, 21, 0, 0, 0, 10, 2, 1, 0, 0, 0, 0, 0 },
			new byte[] { 11, 2, 1, 0, 17, 1, 1, 0, 13, 2, 1, 0, 14, 4, 2, 0, 15, 3, 1, 0, 16, 2, 0, 0, 18, 2, 0, 0, 31, 0, 0, 0, 33, 0, 0, 0, 19, 3, 1, 0 },
			new byte[] { 34, 4, 3, 0, 32, 3, 2, 0, 30, 2, 2, 0, 29, 1, 0, 0, 35, 2, 1, 0, 20, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new byte[] { 8, 4, 2, 0, 2, 2, 2, 0, 3, 1, 1, 0, 4, 2, 1, 0, 6, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new byte[] { 15, 2, 1, 0, 14, 3, 2, 0, 11, 2, 2, 0, 12, 2, 1, 0, 13, 3, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
			new byte[] { 28, 1, 1, 0, 22, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
		};
		/// <summary>Armas especiales (DAT_004bad80): 3 × {tipo del lanzador, clase del carro, mínimo, alto}.</summary>
		public static readonly byte[] Especiales = { 36, 20, 1, 2, 14, 21, 1, 2, 43, 22, 2, 3 };
	}
}
