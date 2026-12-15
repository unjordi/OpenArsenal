using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Orden de dibujo de los objetos de la vista: 8 listas (DAT_004d42a0 + capa·0x10, la capa es el byte +9 del objeto) que
	/// el cuadro (FUN_004690b8) dibuja de la 0 a la 7, cada una del primero al último, y las vacía.</summary>
	public static class OrdenDeDibujo
	{
		public const int Capas = 8;

		/// <summary>Capa (+9) con que nace una unidad (fábrica FUN_00417936): el sumergido 44 en la 1, los aviones en vuelo 45–54 en la 5
		/// y las demás (tierra, mar, posados, defensas) en la 2.</summary>
		public static int CapaUnidad(int tipo) => tipo == 44 ? 1 : tipo >= 45 ? 5 : 2;

		/// <summary>Capa (+9) con que nace un edificio (fábrica FUN_00409a22): la 1, debajo de las unidades.</summary>
		public const int CapaEdificio = 1;

		/// <summary>FUN_0043ed2d (vslot 0x14 de PutMap y PutFog): la capa del mapa entra cada cuadro a su lista con la alta genérica (FUN_00468e5d),
		/// con x = el centro de la vista (DAT_004d6720) e y = su borde de abajo (DAT_004d66e8), en 16 bits.</summary>
		public static (int X, int Y, bool Alta) AltaDeCapa(int centroX, int abajo) => ((short)centroX, (short)abajo, true);

		/// <summary>FUN_0046fada: cada objeto entra a su lista recorriéndola desde el final mientras el de la lista tenga la y de pantalla
		/// (+0xc) MAYOR y queda detrás del primero con y menor o igual; así la lista va por y ascendente y un empate queda en el orden de
		/// llegada. Devuelve los índices de <paramref name="objetos"/> en el orden en que se dibujan.</summary>
		public static List<int> Ordenar(IReadOnlyList<(int Capa, int Y)> objetos)
		{
			var conAlta = new (int Capa, int Y, bool Alta)[objetos.Count];
			for (var i = 0; i < objetos.Count; i++)
				conAlta[i] = (objetos[i].Capa, objetos[i].Y, false);
			return Ordenar(conAlta);
		}

		/// <summary>Con las dos altas del exe: FUN_004438e5 inserta siempre DETRÁS del cursor de la lista y deja el cursor en el nuevo;
		/// FUN_0046fada (Alta = false) antes lleva el cursor al último con y ≤ la suya (recorriendo desde el final), y la alta genérica
		/// FUN_00468e5d (Alta = true: textos FUN_00468fb8, DeviceFocus) inserta donde quedó, detrás del último que entró a esa lista (al
		/// final si la lista empieza vacía).</summary>
		public static List<int> Ordenar(IReadOnlyList<(int Capa, int Y, bool Alta)> objetos)
		{
			var listas = new List<int>[Capas];
			var cursor = new int[Capas];
			for (var c = 0; c < Capas; c++)
			{
				listas[c] = new List<int>();
				cursor[c] = -1;
			}

			for (var i = 0; i < objetos.Count; i++)
			{
				var c = objetos[i].Capa & 7;
				var lista = listas[c];
				int k;
				if (objetos[i].Alta)
					k = cursor[c] < 0 ? lista.Count : cursor[c] + 1;
				else
				{
					k = lista.Count;
					while (k > 0 && objetos[lista[k - 1]].Y > objetos[i].Y)
						k--;
				}

				lista.Insert(k, i);
				cursor[c] = k;
			}

			var salida = new List<int>(objetos.Count);
			foreach (var l in listas)
				salida.AddRange(l);
			return salida;
		}
	}
}
