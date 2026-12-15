namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Contador numérico del exe ("CountBoxObj", vtable 0x4b4534 / 0x4aa2c4, constructor FUN_0047cda1): un Panel con valor (+0x50), paso
/// (+0x54), mínimo y máximo (+0x58, +0x5c), rótulo a su izquierda (+0x60) y, si +0x62 ≠ 0, el texto de la tabla en +0x62 + valor en vez
/// del número; avisa cada cambio (+0x64). Trae un botón − (id 0xf, a la izquierda) y uno + (id 0xe, a la derecha), cuadrados de alto − 2.</summary>
public class CountBox : Panel
{
	public int Valor, Paso, Minimo, Maximo;   // +0x50..+0x5c
	public ushort Rotulo, BaseTextos;        // +0x60, +0x62
	public System.Action<int> AlCambiar;     // +0x64

	/// <summary>FUN_0047cda1. Los colores van como el Panel (fondo, borde, borde alterno) más el del − y + y su texto: los botones nacen con
	/// fondo = <paramref name="relleno"/>, borde = <paramref name="bordeAlt"/>, borde alterno = <paramref name="borde"/>, fondo alterno =
	/// <paramref name="relleno"/>, texto blanco y texto alterno verde.</summary>
	public CountBox(Interfaz ui, ushort id, short x, short y, short ancho, short alto, int valor, int paso, int minimo, int maximo,
		ushort rotulo, ushort baseTextos, System.Action<int> alCambiar, ushort estilo,
		uint fondo, uint borde, uint bordeAlt, uint relleno, byte fuente)
		: base(ui, id, x, y, ancho, alto, estilo, fondo, borde, bordeAlt, fuente)
	{
		Valor = valor; Paso = paso; Minimo = minimo; Maximo = maximo; Rotulo = rotulo; BaseTextos = baseTextos; AlCambiar = alCambiar;
		short lado = (short)(alto - 2);
		Agregar(new BotonMenos(ui, 1, 1, lado, estilo, relleno, bordeAlt, borde));
		Agregar(new BotonMas(ui, (short)(ancho - alto + 1), 1, lado, estilo, relleno, bordeAlt, borde));
	}

	/// <summary>FUN_0043b137: el contador de las pantallas, con negro, rojo claro, rojo oscuro y granate.</summary>
	public static CountBox Rojo(Interfaz ui, ushort id, short x, short y, short ancho, short alto, int valor, int paso, int minimo, int maximo,
		ushort rotulo, ushort baseTextos, System.Action<int> alCambiar, ushort estilo, byte fuente) =>
		new(ui, id, x, y, ancho, alto, valor, paso, minimo, maximo, rotulo, baseTextos, alCambiar, estilo, ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Granate, fuente);

	/// <summary>vslot 0x8 (FUN_0043b19d).</summary>
	public override string Nombre() { Traza(0x08); return "CountBoxObj"; }

	/// <summary>vslot 0xbc (FUN_0043b1a3).</summary>
	public override bool EnMinimo() { Traza(0xbc); return Valor <= Minimo; }
	/// <summary>vslot 0xc0 (FUN_0043b1b1).</summary>
	public override bool EnMaximo() { Traza(0xc0); return Maximo <= Valor; }

	/// <summary>vslot 0xc4 (FUN_0047cec3): suma el paso sin pasar del máximo y avisa.</summary>
	public override void Aumentar()
	{
		Traza(0xc4);
		if (EnMaximo()) return;
		Valor += Paso;
		if (Maximo < Valor) Valor = Maximo;
		AlCambiar?.Invoke(Valor);
	}

	/// <summary>vslot 0xc8 (FUN_0047ceed): resta el paso sin pasar del mínimo y avisa.</summary>
	public override void Disminuir()
	{
		Traza(0xc8);
		if (EnMinimo()) return;
		Valor -= Paso;
		if (Valor < Minimo) Valor = Minimo;
		AlCambiar?.Invoke(Valor);
	}

	/// <summary>vslot 0x18 (FUN_0047cf17): como Panel; el valor ("%i", FUN_0047197d) o su texto centrado, y el rótulo a 5 px de su borde
	/// izquierdo (modo 0xe), con el color de texto.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
		DibujarHijos(p);
		int cy = (Y1 + 1 + Y0) / 2;
		string valor = BaseTextos == 0 ? Valor.ToString() : Ui.Texto((ushort)(Valor + BaseTextos));
		p.TextoBoton((X1 + 1 + X0) / 2, cy, valor, ColorTexto, 0xf, Fuente);
		p.TextoBoton((short)(X0 - 5), cy, Ui.Texto(Rotulo), ColorTexto, 0xe, Fuente);
	}
}

/// <summary>Botón + o − de un contador (IncBtn 0x4acc68 / DecBtn 0x4acd9c): Button que se oculta cuando su contador está en el tope;
/// sin sprite dibuja su signo con biseles y una línea; hundido invierte su bisel.</summary>
public abstract class BotonContador : Button
{
	protected BotonContador(Interfaz ui, ushort id, short x, short y, short lado, ushort estilo, uint relleno, uint bordeAlt, uint borde)
		: base(ui, id, x, y, lado, lado, null, 0, estilo, 0, 0, 0, false, relleno, bordeAlt, borde, relleno, ui.Blanco, ui.Verde) { }

	/// <summary>Con todos los datos de FUN_0047bc31 (los botones de página de la ayuda).</summary>
	protected BotonContador(Interfaz ui, ushort id, short x, short y, short ancho, short alto, ushort sprite, uint fondo, uint borde, uint bordeAlt,
		uint fondoAlt, uint texto, uint textoAlt)
		: base(ui, id, x, y, ancho, alto, null, 0, 0, sprite, 0, 0, false, fondo, borde, bordeAlt, fondoAlt, texto, textoAlt) { }

	protected abstract bool EnTope();

	/// <summary>vslot 0x18 (FUN_0047cbad / FUN_0047ccda).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (EnTope() || (Padre.Estado & 0x10) != 0)
		{
			Ocultar();
			return;
		}
		Mostrar();
		bool hundido = (Estado & 0x20) != 0;
		if (hundido) (ColorBordeAlt, ColorBorde) = (ColorBorde, ColorBordeAlt);
		DibujarBoton(p);
		if (Sprite == 0)
			Signo(p);
		if (hundido) (ColorBordeAlt, ColorBorde) = (ColorBorde, ColorBordeAlt);
	}

	/// <summary>FUN_0047bc9c sin despacho virtual.</summary>
	void DibujarBoton(IPintor p)
	{
		DibujarFondo(p);
		int cx = (X1 + 1 + X0) / 2, cy = (Y1 + 1 + Y0) / 2;
		ushort sprite = Sprite;
		if ((Estado & 0x20) != 0)
		{
			if ((Estilo & 0x80) != 0) { cx++; cy++; }
			if ((Estilo & 4) != 0) sprite = (ushort)(Sprite + 1);
		}
		if (Sprite != 0) p.Sprite(sprite, (short)cx, (short)cy, 6);
		if (Texto != 0)
			p.TextoBoton(cx, cy, Ui.Texto(Texto), ColorDeTextoSinTraza(), 0xf, Fuente);
	}

	uint ColorDeTextoSinTraza() => (Estado & 0x20) != 0 ? ColorTextoAlt : ColorTexto;

	protected abstract void Signo(IPintor p);

	/// <summary>El signo − (bisel de 3 px de alto y la línea central con el fondo).</summary>
	protected void Raya(IPintor p, short cy)
	{
		Bisel(p, (short)(X0 + 2), (short)(cy - 1), (short)(X1 - 2), (short)(cy + 1), ColorBorde, ColorBordeAlt);
		p.Horizontal((short)(X0 + 3), cy, (short)(X1 - 3), ColorFondo);
	}
}

/// <summary>IncBtn (vtable 0x4acc68).</summary>
public sealed class BotonMas : BotonContador
{
	public BotonMas(Interfaz ui, short x, short y, short lado, ushort estilo, uint relleno, uint bordeAlt, uint borde)
		: base(ui, 0xe, x, y, lado, estilo, relleno, bordeAlt, borde) { }

	public BotonMas(Interfaz ui, short x, short y, short ancho, short alto, ushort sprite, uint fondo, uint borde, uint bordeAlt, uint fondoAlt, uint texto, uint textoAlt)
		: base(ui, 0xe, x, y, ancho, alto, sprite, fondo, borde, bordeAlt, fondoAlt, texto, textoAlt) { }

	public override string Nombre() { Traza(0x08); return "IncBtnObj"; }
	protected override bool EnTope() => Padre.EnMaximo();
	/// <summary>vslot 0xf4 (FUN_0047cba2): aumenta su contador.</summary>
	public override void Accion() { Traza(0xf4); Padre.Aumentar(); }

	protected override void Signo(IPintor p)
	{
		int cx = (X0 + 1 + X1) / 2;
		short cy = (short)((Y1 + 1 + Y0) / 2);
		Bisel(p, (short)(X0 + 2), (short)(cy - 1), (short)(X1 - 2), (short)(cy + 1), ColorBorde, ColorBordeAlt);
		Bisel(p, (short)(cx - 1), (short)(Y0 + 2), (short)(cx + 1), (short)(Y1 - 2), ColorBorde, ColorBordeAlt);
		p.Horizontal((short)(X0 + 3), cy, (short)(X1 - 3), ColorFondo);
		p.Vertical((short)cx, (short)(Y0 + 3), (short)(Y1 - 3), ColorFondo);
	}
}

/// <summary>DecBtn (vtable 0x4acd9c).</summary>
public sealed class BotonMenos : BotonContador
{
	public BotonMenos(Interfaz ui, short x, short y, short lado, ushort estilo, uint relleno, uint bordeAlt, uint borde)
		: base(ui, 0xf, x, y, lado, estilo, relleno, bordeAlt, borde) { }

	public BotonMenos(Interfaz ui, short x, short y, short ancho, short alto, ushort sprite, uint fondo, uint borde, uint bordeAlt, uint fondoAlt, uint texto, uint textoAlt)
		: base(ui, 0xf, x, y, ancho, alto, sprite, fondo, borde, bordeAlt, fondoAlt, texto, textoAlt) { }

	public override string Nombre() { Traza(0x08); return "DecBtnObj"; }
	protected override bool EnTope() => Padre.EnMinimo();
	/// <summary>vslot 0xf4 (FUN_0047cccf): disminuye su contador.</summary>
	public override void Accion() { Traza(0xf4); Padre.Disminuir(); }

	protected override void Signo(IPintor p) => Raya(p, (short)((Y1 + 1 + Y0) / 2));
}
