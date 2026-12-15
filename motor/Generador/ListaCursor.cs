using System.Collections.Generic;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>Las listas dobles circulares del exe con su cursor (FUN_0040f6d2, FUN_004438e5, FUN_0045c8a3, FUN_00421e49, FUN_0040f696):
	/// <see cref="Cursor"/> = índice; −1 = cabeza, Count = cola. Una lista nueva está vacía con el cursor en la cola.</summary>
	public sealed class ListaCursor<T> where T : class
	{
		public List<T> Elementos { get; }

		public ListaCursor() => Elementos = new List<T>();

		/// <summary>Una lista que comparte los elementos de <paramref name="elementos"/>, con el cursor en la cola.</summary>
		public ListaCursor(List<T> elementos)
		{
			Elementos = elementos;
			Cursor = elementos.Count;
		}
		public int Cursor { get; set; }

		public int Count => Elementos.Count;

		/// <summary>El cursor al primero (this[2] = cabeza.siguiente).</summary>
		public void Primero() => Cursor = 0;

		/// <summary>FUN_004438e5: inserta tras el cursor (si el cursor es la cola, tras el último) y el cursor pasa al nuevo.</summary>
		public void AgregarTras(T x)
		{
			if (Cursor == Elementos.Count)
				Cursor = Elementos.Count - 1;
			Elementos.Insert(++Cursor, x);
		}

		/// <summary>FUN_0045c8a3: inserta antes del cursor (si el cursor es la cabeza, antes del primero) y el cursor pasa al nuevo.</summary>
		public void AgregarAntes(T x)
		{
			if (Cursor < 0)
				Cursor = 0;
			Elementos.Insert(Cursor, x);
		}

		/// <summary>FUN_00421e49: quita el elemento del cursor (la cabeza cuenta como el primero y la cola como el último); el cursor pasa al siguiente.</summary>
		public void Quitar()
		{
			if (Elementos.Count == 0)
				return;
			if (Cursor < 0)
				Cursor = 0;
			else if (Cursor >= Elementos.Count)
				Cursor = Elementos.Count - 1;
			Elementos.RemoveAt(Cursor);
		}

		/// <summary>FUN_0040f696: desde el primero, ¿está el elemento? El cursor queda en él o, si no, en la cola; en una lista vacía no se mueve.</summary>
		public bool Contiene(T x)
		{
			if (Elementos.Count == 0)
				return false;
			for (Cursor = 0; Cursor < Elementos.Count; Cursor++)
				if (ReferenceEquals(Elementos[Cursor], x))
					return true;
			return false;
		}

		/// <summary>FUN_00434361 con un predicado: el siguiente desde el cursor que lo cumple (el cursor avanza una posición por elemento mirado); null al llegar a la cola.</summary>
		public T Siguiente(System.Func<T, bool> cumple)
		{
			while (Cursor != Elementos.Count)
			{
				var e = Elementos[Cursor++];
				if (cumple(e))
					return e;
			}

			return null;
		}

		/// <summary>FUN_00434884: desde el primero de <paramref name="otra"/>, cada elemento se agrega tras el cursor de esta lista (FUN_004438e5) y se
		/// quita de la otra (FUN_00421e49) hasta vaciarla.</summary>
		public void TrasladarDe(ListaCursor<T> otra)
		{
			otra.Primero();
			while (otra.Count != 0)
			{
				AgregarTras(otra.Elementos[otra.Cursor]);
				otra.Quitar();
			}
		}
	}
}
