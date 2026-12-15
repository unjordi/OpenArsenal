using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Palanca de la sala ("LeverPanelObj", vtable 0x4ad514): panel sin estilo con el sprite de la manija
/// en +0x50, que va paso a paso hacia +0x54 (la posición pedida) o vuelve a +0x52 (la de reposo); al llegar a la pedida acciona el botón
/// cuyo sprite es esa posición.</summary>
public sealed class LeverPanel : Panel
{
	public ushort Posicion, Reposo, Destino;   // +0x50, +0x52, +0x54

	// FUN_0044fa17: constructor de LeverPanel
	public LeverPanel(Interfaz ui, ushort id, short x, short y, short ancho, short alto, ushort posicion)
		: base(ui, id, x, y, ancho, alto, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		Estado |= 8;
		Posicion = Reposo = Destino = posicion;
	}

	/// <summary>vslot 0x8 (FUN_00450c9e).</summary>
	public override string Nombre() { Traza(0x08); return "LeverPanelObj"; }

	/// <summary>vslot 0x70 (FUN_0044fa93): ¿en reposo?</summary>
	public override bool PuedeDesactivarse() { Traza(0x70); return Posicion == Reposo; }

	/// <summary>vslot 0x74 (FUN_0044faa2): ¿en la posición pedida?</summary>
	public override bool PuedeActivarse() { Traza(0x74); return Posicion == Destino; }

	/// <summary>vslot 0x84 (FUN_0044fa68): acciona el primer hijo cuyo sprite (+0x42) es la posición (su función +0x44); el cursor de la lista queda en él o en el fin.</summary>
	public override void AlLlegarReposo()
	{
		Traza(0x84);
		for (Hijos.Cursor = Hijos.Inicio.Sig; Hijos.Cursor != Hijos.Fin; Hijos.Cursor = Hijos.Cursor.Sig)
			if (Hijos.Cursor.Valor is Button b && b.Sprite == Posicion)
			{
				b.AlPulsar?.Invoke(b);
				return;
			}
	}

	/// <summary>vslot 0x154 (FUN_0044fab1): con 0x40 u 0x80 en el estado y en los cuadros que animan, un paso hacia la posición pedida
	/// (0x80; al llegar quita 0x80 y acciona, 0x84) o hacia la de reposo (al llegar quita 0x40).</summary>
	public void Deslizar()
	{
		Traza(0x154);
		if ((Estado & 0xc0) == 0 || !Ui.AnimarPaneles)
			return;
		ushort meta;
		if ((Estado & 0x80) == 0)
		{
			meta = Reposo;
			if (Posicion == meta)
			{
				Estado &= 0xffbf;
				return;
			}
		}
		else
		{
			meta = Destino;
			if (Posicion == meta)
			{
				Estado &= 0xff7f;
				AlLlegarReposo();
				return;
			}
		}

		Posicion = (ushort)(Posicion + (Posicion < meta ? 1 : -1));
	}

	/// <summary>vslot 0x18 (FUN_0044fb05): como panel, la manija (sprite +0x50) en el centro con modo 6 y un paso (0x154).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
		DibujarHijos(p);
		p.Sprite(Posicion, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
		Deslizar();
	}
}

/// <summary>Botón de una palanca ("LeverBtnObj", vtable 0x4ad66c): Button con función, texto y sprite (la posición
/// de la palanca que lo acciona), y el desplazamiento de su texto (+0x48, +0x4a); oculto si no se pide visible.</summary>
public sealed class LeverBtn : Button
{
	public short TextoX, TextoY;   // +0x48, +0x4a

	// FUN_0044fb55: constructor de LeverBtn
	public LeverBtn(Interfaz ui, ushort id, short x, short y, short ancho, short alto, ushort texto, ushort sprite, short textoX, short textoY,
		System.Action<Button> funcion, bool visible)
		: base(ui, id, x, y, ancho, alto, funcion, texto, 0, sprite, 6, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		TextoX = textoX;
		TextoY = textoY;
		if (!visible)
			Estado |= 0x10;
	}

	/// <summary>vslot 0x8 (FUN_00450ca4).</summary>
	public override string Nombre() { Traza(0x08); return "LeverBtnObj"; }

	/// <summary>vslot 0xf4 (FUN_0044fbc4): pide a su palanca (el padre) ir a su sprite (+0x54) y la pone en marcha (estado 0x80).</summary>
	public override void Accion()
	{
		Traza(0xf4);
		if (Padre is LeverPanel l)
			l.Destino = Sprite;
		Padre.Estado |= 0x80;
	}

	/// <summary>vslot 0x18 (FUN_0044fbd7): visible y con texto, el texto en blanco con sombra negra, modo 0xf, fuente 7, en
	/// (x0 + +0x48, y0 + +0x4a).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Texto != 0 && (Estado & 0x10) == 0)
			p.TextoSombra((ushort)(TextoX + X0), (ushort)(TextoY + Y0), Ui.Texto(Texto), Ui.Blanco, 0xf, 7, Ui.Negro);
	}
}
