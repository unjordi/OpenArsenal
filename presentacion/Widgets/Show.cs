namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Clase raíz de todo lo que se dibuja en el exe ("ShowObj", vtable 0x4b16c8, destructor FUN_00468e20).
/// Vive en una de las capas de dibujo (DAT_004d42a0 + capa·0x10) desde que se da de alta.</summary>
public class Show
{
	public byte Banderas;       // +0x8: bit 1 = dado de alta en su capa
	public byte Capa = 7;       // +0x9
	public ushort A, B;         // +0xa, +0xc (los serializa FUN_00468e85)
	public Interfaz Ui;

	// FUN_00468e03: constructor de Show
	public Show(Interfaz ui) => Ui = ui;

	/// <summary>vslot 0x4 (FUN_00468f05): tamaño de la clase en la serialización.</summary>
	public virtual ushort Tamano() { Traza(0x04); return 0x10; }

	/// <summary>vslot 0x8: nombre de la clase ("ShowObj" FUN_00469163).</summary>
	public virtual string Nombre() { Traza(0x08); return "ShowObj"; }

	/// <summary>vslot 0x14 (FUN_00468e5d): se da de alta en su capa de dibujo una sola vez.</summary>
	public virtual bool Alta()
	{
		Traza(0x14);
		return AltaDirecta();
	}

	/// <summary>FUN_00468e5d llamada directamente (como en los constructores de los objetos de capa).</summary>
	protected bool AltaDirecta()
	{
		if ((Banderas & 1) != 0)
			return false;
		Ui?.Capas[Capa].AltaDespues(this);   // FUN_004438e5: tras el cursor de la capa
		Banderas |= 1;
		return true;
	}

	/// <summary>vslot 0x0: el destructor virtual (borra el objeto); cada clase encadena el suyo en <see cref="Liberar"/>.</summary>
	public void Destruir()
	{
		Traza(0x00);
		Liberar();
	}

	/// <summary>Destructor FUN_00468e20 (vslot 0x0 = FUN_0041f3ed, que además libera): sale de su capa.</summary>
	protected virtual void Liberar()
	{
		if ((Banderas & 1) != 0 && Ui != null && Ui.Capas[Capa].Contiene(this))
			Ui.Capas[Capa].Baja();             // FUN_0040f696 + FUN_00421e49: el cursor queda en el siguiente
		Banderas = 0;
	}

	protected virtual int IdTraza => -1;

	/// <summary>Anota la vslot llamada (Interfaz.Traza): es el canal por el que las pruebas comparan la secuencia con el exe.</summary>
	protected void Traza(int vslot) => Ui?.Traza?.Invoke(IdTraza, vslot);
}
