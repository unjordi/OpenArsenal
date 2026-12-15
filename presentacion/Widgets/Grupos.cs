namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Los grupos de control del jugador (DAT_004c91e8: 10 listas de 0x24 B) como los ven sus botones del HUD.</summary>
public interface IGruposControl
{
	/// <summary>DAT_004c91f4 + 0x24·n: miembros del grupo n.</summary>
	int Miembros(byte grupo);
	/// <summary>DAT_004d665c: unidades seleccionadas.</summary>
	int Seleccionadas { get; }
	/// <summary>DAT_004bab74: el grupo elegido.</summary>
	byte Elegido { get; }
	/// <summary>~FUN_004544b5 del conjunto de tipos del grupo (DAT_004c91f8 + 0x24·n) contra el de un dominio (0 = 0x4c8c08, 1 = 0x4c8b90,
	/// 2 = 0x4c8c98) negada: verdadero si comparten algún tipo.</summary>
	bool ConDominio(byte grupo, int dominio);
	/// <summary>~FUN_004222ee: forma el grupo con la selección.</summary>
	void Formar(byte grupo);
	/// <summary>~FUN_00422145: disuelve el grupo.</summary>
	void Disolver(byte grupo);
	/// <summary>~FUN_004220a2: elige el grupo (lo selecciona).</summary>
	void Elegir(byte grupo);
}

/// <summary>Pestaña de un grupo de control en la barra del sistema ("GroupPanelObj", vtable 0x4a959c): TabPanel id 0x1f de
/// 0x6c×0x60 en (0x8c + 0x2b·n, 0x18) que sube 0x5d, fondo 0x9c, pestaña 0x82 + 2·n de 0x2b×0x1a centrada en (0x25, −13), rótulo n y
/// ayuda 0x22 + n; adentro el botón de elegir (y 0x1e) y el de formar/disolver (y 0x2c).</summary>
public sealed class GroupPanel : TabPanel
{
	public readonly IGruposControl Grupos;
	public byte Grupo => (byte)Rotulo;

	// FUN_00422450: constructor de GroupPanel
	public GroupPanel(Interfaz ui, IGruposControl grupos, byte n)
		: base(ui, 0x1f, (short)(n * 0x2b + 0x8c), 0x18, 0x6c, 0x60, 0, -0x5d, 0x9c, 0x25, -13, 0x2b, 0x1a, (ushort)(n * 2 + 0x82), n)
	{
		Grupos = grupos;
		Agregar(new SelectButton(ui, grupos, 0x1e, n));
		Agregar(new GroupButton(ui, grupos, 0x2c, n));
		Ayuda = (ushort)(n + 0x22);
	}

	/// <summary>vslot 0x8 (FUN_00422d09).</summary>
	public override string Nombre() { Traza(0x08); return "GroupPanelObj"; }

	// vslot 0xf4: FUN_004227de, thunk de FUN_0047ca69 (la del TabPanel).

	/// <summary>vslot 0x18 (FUN_0042268c): avanza; la pestaña (su sprite o el siguiente si es el grupo elegido) y encima la marca de cada
	/// dominio con tipos en el grupo (sprites 150, 152, 154, también +1 si es el elegido); fuera de reposo, el fondo (+1 si es el elegido)
	/// y lo de Panel (fondo, borde e hijos).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Deslizar();
		int el = Rotulo == Grupos.Elegido ? 1 : 0;
		short x = (short)(PestanaX + X0), y = (short)(PestanaY + Y0);
		p.Sprite(PestanaSprite + el, x, y, 6);
		for (int d = 0; d < 3; d++)
			if (Grupos.ConDominio(Grupo, d)) p.Sprite(150 + 2 * d + el, x, y, 6);
		if (!PuedeActivarse())
		{
			p.Sprite(SpriteFondo + el, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
			DibujarFondo(p);
			DibujarHijos(p);
		}
	}
}

/// <summary>Botón de un grupo: Button id 0x20 de 0x48×0xe en (0x12, y), estilo 0x30, fuente 6, texto según el grupo n (+0x48).
/// Base de "GroupButtonObj" (vtable 0x4a96f8, formar/disolver) y "SelectButtonObj" (0x4a9460, elegir).</summary>
public abstract class BotonDeGrupo : Button
{
	public readonly IGruposControl Grupos;
	public readonly byte Grupo; // +0x48

	// FUN_004224f3: constructor de BotonDeGrupo
	protected BotonDeGrupo(Interfaz ui, IGruposControl grupos, short y, byte n)
		: base(ui, 0x20, 0x12, y, 0x48, 0xe, null, 0x1e, 0x30, 0, 6, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Grupos = grupos; Grupo = n;
	}

	/// <summary>vslot 0x134: pone el texto según el grupo.</summary>
	public abstract void PonerTexto();
	/// <summary>vslot 0x138: ¿se muestra?</summary>
	public abstract bool Disponible();

	/// <summary>vslot 0x18 (FUN_0042258a): se muestra u oculta (0x98/0x94) según 0x138; bajo el ratón fondo granate; pone el texto
	/// (0x134) y lo escribe con sombra en su centro, fuente 7, crema si está hundido (0x20) o blanco; luego la vslot 0x38.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Disponible()) Mostrar(); else Ocultar();
		if ((Estado & 4) != 0) p.Rectangulo(X0, Y0, X1, Y1, Ui.Granate);
		uint color = (Estado & 0x20) != 0 ? Ui.Crema : Ui.Blanco;
		PonerTexto();
		string texto = Ui.Texto(Texto);
		int cy = CentroY(), cx = CentroX();
		p.TextoSombra(cx, cy, texto, color, 0xf, 7, Ui.Negro);
		Restaurar(p);
	}
}

/// <summary>"GroupButtonObj" (vtable 0x4a96f8): forma el grupo vacío con la selección o disuelve el que tiene miembros.</summary>
public sealed class GroupButton : BotonDeGrupo
{
	public GroupButton(Interfaz ui, IGruposControl grupos, short y, byte n) : base(ui, grupos, y, n) { }

	/// <summary>vslot 0x8 (FUN_00422547).</summary>
	public override string Nombre() { Traza(0x08); return "GroupButtonObj"; }
	/// <summary>vslot 0x134 (FUN_0042254d): 0x1f con miembros, 0x1e sin ellos.</summary>
	public override void PonerTexto() { Traza(0x134); Texto = Grupos.Miembros(Grupo) != 0 ? (ushort)0x1f : (ushort)0x1e; }
	/// <summary>vslot 0x138 (FUN_0042256c): con miembros o con unidades seleccionadas.</summary>
	public override bool Disponible() { Traza(0x138); return Grupos.Miembros(Grupo) != 0 || Grupos.Seleccionadas != 0; }
	/// <summary>vslot 0xf4 (FUN_0042262c).</summary>
	public override void Accion()
	{
		Traza(0xf4);
		if (Grupos.Miembros(Grupo) == 0) Grupos.Formar(Grupo); else Grupos.Disolver(Grupo);
	}
}

/// <summary>"SelectButtonObj" (vtable 0x4a9460): elige el grupo.</summary>
public sealed class SelectButton : BotonDeGrupo
{
	public SelectButton(Interfaz ui, IGruposControl grupos, short y, byte n) : base(ui, grupos, y, n) { }

	/// <summary>vslot 0x8 (FUN_0042264e).</summary>
	public override string Nombre() { Traza(0x08); return "SelectButtonObj"; }
	/// <summary>vslot 0x134 (FUN_00422654): 0x21 si es el grupo elegido, si no 0x20.</summary>
	public override void PonerTexto() { Traza(0x134); Texto = Grupos.Elegido == Grupo ? (ushort)0x21 : (ushort)0x20; }
	/// <summary>vslot 0x138 (FUN_0042266c): con miembros.</summary>
	public override bool Disponible() { Traza(0x138); return Grupos.Miembros(Grupo) != 0; }
	/// <summary>vslot 0xf4 (FUN_00422681).</summary>
	public override void Accion() { Traza(0xf4); Grupos.Elegir(Grupo); }
}
