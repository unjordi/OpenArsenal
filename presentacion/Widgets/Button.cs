namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Botón del exe ("ButtonObj", vtable 0x4b3d8c, constructor FUN_0047bc31, 0x48 B): Win + texto (+0x40, id de la tabla de
/// textos), sprite (+0x42, índice del banco 4) y acción (+0x44). El estilo siempre lleva 0x400 (cursor 0x17); con el estilo 0x80 el
/// contenido baja 1 px al hundirse y con el 4 el sprite pasa al cuadro siguiente.</summary>
public class Button : Win
{
	public ushort Texto;                       // +0x40
	public ushort Sprite;                      // +0x42
	public System.Action<Button> AlPulsar;     // +0x44

	public Button(Interfaz ui, ushort id, short x, short y, short ancho, short alto, System.Action<Button> accion, ushort texto,
		ushort estilo, ushort sprite, byte fuente, ushort ayuda, bool hundido,
		uint fondo, uint borde, uint bordeAlt, uint fondoAlt, uint colorTexto, uint textoAlt)
		: base(ui, id, x, y, ancho, alto, (ushort)(estilo | 0x400), ayuda, fuente, fondo, borde, bordeAlt, fondoAlt, colorTexto, textoAlt)
	{
		Texto = texto; Sprite = sprite; AlPulsar = accion;
		if (hundido) Estado |= 0x20;
	}

	/// <summary>vslot 0x8 (FUN_0043ab2b).</summary>
	public override string Nombre() { Traza(0x08); return "ButtonObj"; }

	/// <summary>vslot 0x18 (FUN_0047bc9c): fondo y borde (FUN_0047b698), sprite y texto centrados.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
		int cx = (X1 + 1 + X0) / 2, cy = (Y1 + 1 + Y0) / 2;
		ushort sprite = Sprite;
		if ((Estado & 0x20) != 0)
		{
			if ((Estilo & 0x80) != 0) { cx++; cy++; }
			if ((Estilo & 4) != 0) sprite = (ushort)(Sprite + 1);
		}
		if (Sprite != 0)
			p.Sprite(sprite, (short)cx, (short)cy, 6);
		if (Texto != 0)
			p.TextoBoton(cx, cy, Ui.Texto(Texto), ColorDeTexto(), 0xf, Fuente);
	}

	/// <summary>vslot 0xe0 (FUN_0047bc97): el sonido de botón.</summary>
	public override ushort Sonido() { Traza(0xe0); return 1; }

	/// <summary>vslot 0xf4 (FUN_00422d74): su acción.</summary>
	public override void Accion() { Traza(0xf4); AlPulsar?.Invoke(this); }

	/// <summary>vslot 0x114 (FUN_0047bd3f): el botón con ese id y ese texto.</summary>
	public override bool BuscarClave(uint id, uint texto, out Win w)
	{
		Traza(0x114);
		w = (short)id == (short)Id && (short)texto == (short)Texto ? this : null;
		return w != null;
	}
}
