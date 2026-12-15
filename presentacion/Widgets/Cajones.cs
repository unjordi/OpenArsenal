namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Carpeta del HUD de partida ("FolderObj", vtable 0x4b2de0 = la del TabPanel con FUN_00478937, FUN_0047897a, FUN_004789f5,
/// FUN_00478960 y tres vslots propias): cajón con pestaña de 0x93×0xa7 en (x, 0x18) que baja 0x9b, fondo 0x80,
/// pestaña de 0x1e×0x1c en (0x1a, −14) con su sprite y su rótulo; dentro, el cajón de índices (+0x6c) donde viven los botones.</summary>
public class Folder : TabPanel
{
	public readonly Drawer Cajon; // +0x6c

	// FUN_00478773: constructor de Folder
	public Folder(Interfaz ui, ushort id, short x, ushort sprite, ushort rotulo)
		: base(ui, id, x, 0x18, 0x93, 0xa7, 0, -0x9b, 0x80, 0x1a, -14, 0x1e, 0x1c, sprite, rotulo)
	{
		Cajon = new Drawer(ui);
		Agregar(Cajon);
		Estado |= 0x100;
	}

	/// <summary>vslot 0x8 (FUN_00478937).</summary>
	public override string Nombre() { Traza(0x08); return "FolderObj"; }

	/// <summary>vslot 0x18 (FUN_0047897a): avanza, la pestaña (cuadro siguiente bajo el ratón) y, fuera de reposo, los hijos (0x150);
	/// el fondo y el rótulo los pone el cajón al final (0x5c).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Deslizar();
		if (PestanaSprite != 0)
			p.Sprite((Estado & 4) == 0 ? PestanaSprite : PestanaSprite + 1, PestanaX + X0, PestanaY + Y0, 6);
		if (!PuedeActivarse()) DibujarHijos(p);
	}

	/// <summary>vslot 0x5c (FUN_004789f5): su sprite de fondo centrado y el rótulo con sombra 15 px bajo el borde.</summary>
	public override void DibujarEncima(IPintor p)
	{
		Traza(0x5c);
		short cx = (short)((X1 + 1 + X0) / 2);
		p.Sprite(SpriteFondo, cx, (Y1 + 1 + Y0) / 2, 6);
		if (Rotulo != 0)
			p.TextoSombra(cx, (short)(Y0 + 0xf), Ui.Texto(Rotulo), Ui.Blanco, 0xf, 6, Ui.Negro);
	}

	/// <summary>vslot 0x90 (FUN_00478960): al dejar de estar bajo el ratón se apaga y cierra su cajón y a sí misma (0x6c).</summary>
	public override void Apagar() { Traza(0x90); Estado &= 0xfffb; Cajon.Desactivar(); Desactivar(); }

	/// <summary>vslot 0x15c (FUN_0047893d): abre el cajón (0x68) con los botones de ese id.</summary>
	public void AbrirCajon(ushort id) { Traza(0x15c); Cajon.Activar(); Cajon.Id = id; }
	public override void Vslot15c(int arg) => AbrirCajon((ushort)arg);

	/// <summary>vslot 0x160 (FUN_00478958): cierra el cajón.</summary>
	public void CerrarCajon() { Traza(0x160); Cajon.Desactivar(); }

	/// <summary>vslot 0x164 (FUN_00478a74): da de alta un botón en el cajón.</summary>
	public void AgregarAlCajon(Win w) { Traza(0x164); Cajon.Agregar(w); }
}

/// <summary>Cajón de una carpeta ("DrawerObj", vtable 0x4b2f48): SlidePanel id 0x82 de 0x7a×0x65 en
/// (0x11, 0x22) que sale 0x6e a la derecha, fondo 0x81. Su id es el de los botones que muestra (lo pone la carpeta al abrirlo; vuelve a
/// 0x82 en reposo).</summary>
public sealed class Drawer : SlidePanel
{
	// FUN_004787dd: constructor de Drawer
	public Drawer(Interfaz ui) : base(ui, 0x82, 0x11, 0x22, 0x7a, 0x65, 0x6e, 0, 0x81) { }

	/// <summary>vslot 0x8 (FUN_00478805).</summary>
	public override string Nombre() { Traza(0x08); return "DrawerObj"; }

	/// <summary>vslot 0x18 (FUN_004788a5): avanza, su fondo centrado, los hijos con su id (los marcados para cerrar se destruyen) y lo
	/// de encima de su carpeta (0x5c del padre).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Deslizar();
		p.Sprite(SpriteFondo, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cursor != Hijos.Fin)
		{
			var h = Hijos.Cursor.Valor;
			if ((h.Estado & 1) != 0) { Hijos.Baja()?.Destruir(); continue; }
			if (h.Id == Id) h.Dibujar(p);
			if (Hijos.Cursor == Hijos.Fin) break;
			Hijos.Cursor = Hijos.Cursor.Sig;
		}
		Padre?.DibujarEncima(p);
	}

	/// <summary>vslot 0x84 (FUN_00478812): en reposo vuelve al id 0x82.</summary>
	public override void AlLlegarReposo() { Traza(0x84); Id = 0x82; }

	/// <summary>vslot 0x90 (FUN_0047880b): solo se apaga.</summary>
	public override void Apagar() { Traza(0x90); Estado &= 0xfffb; }

	/// <summary>vslot 0xd8 (FUN_0047884a): abierto, activo y con el ratón dentro (0x104): el hijo de su id bajo el ratón, del último al
	/// primero, o él mismo.</summary>
	public override Win Tocar()
	{
		Traza(0xd8);
		if (PuedeActivarse() || (Estado & 0x80) != 0 || !RatonDentro()) return null;
		for (Hijos.Cursor = Hijos.Fin.Ant; Hijos.Cursor != Hijos.Inicio; Hijos.Cursor = Hijos.Cursor.Ant)
		{
			var h = Hijos.Cursor.Valor;
			if (h.Id == Id && h.Tocar() is Win w) return w;
		}
		return this;
	}

	/// <summary>vslot 0x118 (FUN_00478819): levanta (0x64) a los hijos de su id.</summary>
	public override void HijoElegido()
	{
		Traza(0x118);
		for (Hijos.Cursor = Hijos.Inicio.Sig; Hijos.Cursor != Hijos.Fin; Hijos.Cursor = Hijos.Cursor.Sig)
			if (Hijos.Cursor.Valor.Id == Id) Hijos.Cursor.Valor.Levantar();
	}
}

/// <summary>Índice de una carpeta ("FolderIndexObj", vtable 0x4b30a4): Win de 0x68×0xe en (0x15, y) con su
/// texto (+0x40); bajo el ratón abre el cajón con los botones de su id.</summary>
public sealed class FolderIndex : Win
{
	public ushort Texto; // +0x40

	// FUN_00478a86: constructor de FolderIndex
	public FolderIndex(Interfaz ui, ushort id, short y, ushort texto)
		: base(ui, id, 0x15, y, 0x68, 0xe, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Texto = texto;
	}

	/// <summary>vslot 0x8 (FUN_00478ad4).</summary>
	public override string Nombre() { Traza(0x08); return "FolderIndexObj"; }

	/// <summary>vslot 0x18 (FUN_00478af1): bajo el ratón fondo granate y texto crema; si no, blanco; con sombra, fuente 7, centrado.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		uint color = Ui.Blanco;
		if ((Estado & 4) != 0) { p.Rectangulo(X0, Y0, X1, Y1, Ui.Granate); color = Ui.Crema; }
		p.TextoSombra((X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, Ui.Texto(Texto), color, 0xf, 7, Ui.Negro);
	}

	/// <summary>vslot 0x8c (FUN_00478ada): se resalta y la carpeta abre el cajón de su id (0x15c).</summary>
	public override void Resaltar() { Traza(0x8c); Estado |= 4; (Padre as Folder)?.AbrirCajon(Id); }

	/// <summary>vslot 0x90 (FUN_0047880b).</summary>
	public override void Apagar() { Traza(0x90); Estado &= 0xfffb; }
}

/// <summary>Botón de un cajón (vtable 0x4b2b78: Button con FUN_00478b6d y FUN_00478b73).</summary>
public sealed class DrawerButton : Button
{
	public DrawerButton(Interfaz ui, ushort id, short y, System.Action<Button> accion, ushort texto, byte fuente = 6)
		: base(ui, id, 0x10, y, 100, 0xe, accion, texto, 0, 0, fuente, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde) { }

	/// <summary>vslot 0x8 (FUN_00478b6d).</summary>
	public override string Nombre() { Traza(0x08); return "DrawerButtonObj"; }

	/// <summary>vslot 0x18 (FUN_00478b73): bajo el ratón fondo granate; texto con sombra centrado, crema pulsado o blanco.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if ((Estado & 4) != 0) p.Rectangulo(X0, Y0, X1, Y1, Ui.Granate);
		uint color = (Estado & 2) != 0 ? Ui.Crema : Ui.Blanco;
		p.TextoSombra((X0 + 1 + X1) / 2, (Y0 + 1 + Y1) / 2, Ui.Texto(Texto), color, 0xf, Fuente, Ui.Negro);
	}
}

/// <summary>Interruptor de un cajón ("DrawerToggleObj", vtable 0x4b31d8): Button que queda hundido (modo 2)
/// de 100×0xe en (0x10, y) con la casilla 0x16e, fuente 7.</summary>
public class DrawerToggle : Button
{
	// FUN_00478c08: constructor de DrawerToggle
	public DrawerToggle(Interfaz ui, ushort id, short y, ushort texto, System.Action<Button> accion, bool hundido)
		: this(ui, id, 0x10, y, 100, 0xe, texto, 0x16e, accion, hundido) { Fuente = 7; }

	/// <summary>FUN_00478717: el mismo con posición, tamaño y sprite (lo deja con la vtable 0x4b2cac; el HUD le pone la de radio).</summary>
	public DrawerToggle(Interfaz ui, ushort id, short x, short y, short ancho, short alto, ushort texto, ushort sprite, System.Action<Button> accion, bool hundido)
		: base(ui, id, x, y, ancho, alto, accion, texto, 2, sprite, 6, 0, hundido, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde) { }

	/// <summary>vslot 0x8 (FUN_00478c61).</summary>
	public override string Nombre() { Traza(0x08); return "DrawerToggleObj"; }

	/// <summary>vslot 0x18 (FUN_00478c67): bajo el ratón fondo granate; la casilla en (X0 + 7, centro) y, hundido, la marca 0x16f encima
	/// y el texto crema; el texto con sombra en X0 + 0x11, alineado a la izquierda (0xd).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarToggle(p);
	}

	/// <summary>FUN_00478c67 sin despacho virtual (como la llaman los dibujos de las clases hijas).</summary>
	protected void DibujarToggle(IPintor p)
	{
		uint color = Ui.Blanco;
		short x = (short)(X0 + 7);
		int cy = (Y0 + 1 + Y1) / 2;
		if ((Estado & 4) != 0) p.Rectangulo(X0, Y0, X1, Y1, Ui.Granate);
		p.Sprite(Sprite, x, (short)cy, 6);
		if ((Estado & 0x20) != 0) { p.Sprite(0x16f, x, (short)cy, 6); color = Ui.Crema; }
		if (Texto != 0)
			p.TextoSombra((short)(X0 + 0x11), cy, Ui.Texto(Texto), color, 0xd, Fuente, Ui.Negro);
	}
}

/// <summary>Interruptor de radio de un cajón (vtable 0x4b2a44: la del DrawerToggle con FUN_00478d3e y FUN_00478d71): al elegirse
/// levanta a los de su id en el padre y se hunde.</summary>
public class DrawerRadio : DrawerToggle
{
	public DrawerRadio(Interfaz ui, ushort id, short y, ushort texto, System.Action<Button> accion, bool hundido)
		: base(ui, id, 0x10, y, 100, 0xe, texto, 0x16e, accion, hundido) { Fuente = 7; }

	/// <summary>vslot 0xec (FUN_00478d3e): con padre, le pone su id un momento para que levante a los suyos (0x118) y se hunde (0x60).</summary>
	public override void Elegir()
	{
		Traza(0xec);
		if (Padre == null) return;
		ushort id = Padre.Id;
		Padre.Id = Id;
		Padre.HijoElegido();
		Padre.Id = id;
		Hundir();
	}

	/// <summary>vslot 0xf0 (FUN_00478d71): se elige (0xec) y deja de estar pulsado.</summary>
	public override void Soltar() { Traza(0xf0); Elegir(); Estado &= 0xfffd; }
}
