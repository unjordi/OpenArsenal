namespace OpenArsenal.Presentacion.Widgets;

/// <summary>El botón X de las ventanas del editor y del generador (vtable 0x4b492c, constructor FUN_0047d49a): pegado al borde derecho de su padre, que cierra al pulsarlo.</summary>
public sealed class BotonCerrar : Win
{
	/// <summary>FUN_0047d49a(padre, ancho, alto): en x = ancho del padre (vslot 0x28) − <paramref name="ancho"/>, y = 2, de (ancho − 2) × (alto − 2), estilo 0x450, ayuda 0xf,
	/// con negro, rojo claro, rojo oscuro, negro, granate y rojo.</summary>
	public BotonCerrar(Interfaz ui, Win padre, short ancho, short alto)
		: base(ui, 0, (short)(padre.Ancho() - ancho), 2, (short)(ancho - 2), (short)(alto - 2), 0x450, 0xf, 0, ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Negro, ui.Granate, ui.Rojo)
	{
	}

	/// <summary>vslot 0xf4 (FUN_0047d4ff): marca a su padre con el estado 1 (se cierra).</summary>
	public override void Accion()
	{
		Traza(0xf4);
		if (Padre != null)
			Padre.Estado |= 1;
	}

	/// <summary>vslot 0x48 (FUN_0047d50b): el color de fondo; hundido, el último color.</summary>
	public override uint Fondo() { Traza(0x48); return (Estado & 0x20) != 0 ? ColorTextoAlt : ColorFondo; }

	/// <summary>vslot 0x18 (FUN_0047d519): el fondo y el marco y, encima, la X: dos diagonales de borde, dos de borde alterno y dos de texto.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
		p.Linea(X0 + 3, Y0 + 2, X1 - 2, Y1 - 3, ColorBorde);
		p.Linea(X0 + 2, Y1 - 3, X1 - 3, Y0 + 2, ColorBorde);
		p.Linea(X0 + 2, Y0 + 3, X1 - 3, Y1 - 2, ColorBordeAlt);
		p.Linea(X0 + 3, Y1 - 2, X1 - 2, Y0 + 3, ColorBordeAlt);
		p.Linea(X0 + 2, Y0 + 2, X1 - 2, Y1 - 2, ColorTexto);
		p.Linea(X0 + 2, Y1 - 2, X1 - 2, Y0 + 2, ColorTexto);
	}
}
