namespace OpenArsenal.Presentacion.Widgets;

/// <summary>La lista doblemente ligada del exe con cursor (FUN_0040f6d2): centinela de inicio (+4), centinela de fin (+0), cursor
/// (+8) y cuenta (+0xc). Las altas y bajas dependen de dónde quedó el cursor tras el último recorrido o búsqueda, así que el
/// remake la reproduce en vez de usar una lista de .NET.</summary>
public sealed class ListaExe<T> : System.Collections.Generic.IEnumerable<T> where T : class
{
	public sealed class Nodo
	{
		public T Valor;
		public Nodo Ant, Sig;
	}

	public readonly Nodo Inicio = new(), Fin = new();
	public Nodo Cursor;
	public int Cuenta;

	public ListaExe()
	{
		Fin.Ant = Inicio;
		Inicio.Sig = Fin;
		Cursor = Fin;
	}

	/// <summary>FUN_0040f696: busca el valor desde el inicio; si está, el cursor queda en su nodo.</summary>
	public bool Contiene(T v)
	{
		if (Cuenta == 0) return false;
		Cursor = Inicio.Sig;
		for (int i = 0; i < Cuenta; i++)
		{
			if (Cursor.Valor == v) return true;
			Cursor = Cursor.Sig;
		}
		return false;
	}

	/// <summary>FUN_004438e5: alta DESPUÉS del cursor (en el fin, antes del último); el cursor queda en el nuevo.</summary>
	public void AltaDespues(T v)
	{
		if (Cursor == Fin) Cursor = Fin.Ant;
		var a = Cursor; var s = a.Sig;
		var n = new Nodo { Valor = v, Ant = a, Sig = s };
		Cursor = n; s.Ant = n; a.Sig = n;
		Cuenta++;
	}

	/// <summary>FUN_0045c8a3: alta ANTES del cursor (en el inicio, después del primero); el cursor queda en el nuevo.</summary>
	public void AltaAntes(T v)
	{
		if (Cursor == Inicio) Cursor = Inicio.Sig;
		var s = Cursor; var a = s.Ant;
		var n = new Nodo { Valor = v, Ant = a, Sig = s };
		Cursor = n; s.Ant = n; a.Sig = n;
		Cuenta++;
	}

	/// <summary>FUN_00421e49 / FUN_0041c277: baja del nodo del cursor (en un centinela, el vecino); el cursor pasa al siguiente.
	/// Devuelve el valor quitado (FUN_0041c277 además lo destruye: lo hace quien llama).</summary>
	public T Baja()
	{
		if (Cuenta == 0) return null;
		if (Cursor == Inicio) Cursor = Inicio.Sig;
		else if (Cursor == Fin) Cursor = Fin.Ant;
		var n = Cursor;
		n.Ant.Sig = n.Sig; n.Sig.Ant = n.Ant;
		Cuenta--;
		Cursor = n.Sig;
		return n.Valor;
	}

	public int Count => Cuenta;

	/// <summary>Vacía la lista (sin destruir lo que tenía); el cursor queda en el fin.</summary>
	public void Clear()
	{
		Inicio.Sig = Fin; Fin.Ant = Inicio; Cursor = Fin; Cuenta = 0;
	}

	public System.Collections.Generic.IEnumerator<T> GetEnumerator() => Valores().GetEnumerator();
	System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

	public System.Collections.Generic.IEnumerable<T> Valores()
	{
		for (var n = Inicio.Sig; n != Fin; n = n.Sig)
			yield return n.Valor;
	}
}
