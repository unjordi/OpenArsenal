using OpenArsenal.Presentacion.Sala;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Ventana de una carta ("LetterObj"): panel deslizante 0xa9 en (0x9f, 0x1e8) de 0x15a × 0x1d4 que
/// sube 0x1e0 (fondo 0xca), con la lista vertical 0x15 (0x14, 0x1e; 0x132 × 400) que lleva el documento (ancho 0x132,
/// fuente 0xb, el color del documento DAT_004d3cb0, +0x41 = 9), sus flechas 0xb y 0xc en x = 0x145 (y 0x28 y 0x172, 0x14 × 0x32, sprites
/// 100 y 0x66), y dos botones de 0x1e × 0x1e en y = 0x1ae: el 0x27 en x = 0x28 (sprite 0xd2, ayuda 6) si hay acción B (+0x64) y el 2 en
/// x = 0x114 (sprite 0x117, ayuda 5) si hay acción A (+0x60); cada uno sigue a su acción.</summary>
public sealed class Carta : SlidePanel
{
	public readonly ScrollPanel Texto;
	public readonly System.Action AccionA, AccionB;   // +0x60, +0x64

	/// <summary>Constructor (FUN_00464f5a, vtable 0x4b0e28); el documento es FUN_00464d44 (DocumentoWin).</summary>
	public Carta(Interfaz ui, string documento, System.Action accionA, System.Action accionB, uint colorDocumento)
		: base(ui, 0xa9, 0x9f, 0x1e8, 0x15a, 0x1d4, 0, -0x1e0, 0xca)
	{
		Texto = new ScrollPanel(ui, 0x15, 0x14, 0x1e, 0x132, 400, 0, 0, true);
		Agregar(Texto);
		Agregar(new ScrollBtn(ui, Texto, 0xb, 0x145, 0x28, 0x14, 0x32, 100));
		Agregar(new ScrollBtn(ui, Texto, 0xc, 0x145, 0x172, 0x14, 0x32, 0x66));
		Texto.Agregar(new DocumentoWin(ui, documento, 0x132, 0xb, colorDocumento, 9));
		AccionA = accionA;
		AccionB = accionB;
		if (accionB != null)
			Agregar(Boton(0x27, 0x28, 0xd2, 6, () => Seguir(AccionB)));   // la acción del botón: FUN_00464ee7
		if (accionA != null)
			Agregar(Boton(2, 0x114, 0x117, 5, () => Seguir(AccionA)));   // la acción del botón: FUN_00464ecd
	}

	Button Boton(ushort id, short x, ushort sprite, ushort ayuda, System.Action accion) =>
		new(Ui, id, x, 0x1ae, 0x1e, 0x1e, _ => accion(), 0, 0, sprite, 6, ayuda, false, Ui.Negro, Ui.Gris, Ui.Blanco, Ui.Negro, Ui.Blanco, Ui.Verde);

	/// <summary>FUN_00464eab: sin acción, falso; con ella, la transición de 0xa9 a 0xa9 (modo 4) que sigue con ella.</summary>
	bool Seguir(System.Action accion)
	{
		if (accion == null)
			return false;
		Flujo.Programar(Ui, 0xa9, 0xa9, 4, accion);
		return true;
	}

	/// <summary>FUN_00464f01: la carta agregada a la raíz (FUN_0047d7f4), la transición de 0xa9 a 0xa9 (modo 1) sin nada después
	/// (FUN_0047b934) y el documento sin escribir (0) si se anima o entero (0x7fff) si no.</summary>
	public static Carta Abrir(Interfaz ui, string documento, System.Action accionA, System.Action accionB, bool animar, uint colorDocumento)
	{
		var c = new Carta(ui, documento, accionA, accionB, colorDocumento);
		(ui.Raiz as Panel)?.Agregar(c);
		Flujo.Programar(ui, 0xa9, 0xa9, 1, () => { });
		ui.CaracteresDocumento = animar ? (short)0 : (short)0x7fff;
		return c;
	}

	/// <summary>vslot 0x8 (FUN_0046512c).</summary>
	public override string Nombre() { Traza(0x08); return "LetterObj"; }

	/// <summary>vslot 0x18 (FUN_00465132): se dibuja como panel deslizante; con la tecla 0x20 el documento queda entero a la vista, con
	/// 0x102 sigue a la acción B (o, sin ella, a la A) y con 0x103 a la A (o a la B).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarDeslizante(p);
		switch (Ui.Tecla)
		{
			case 0x20:
				Ui.CaracteresDocumento = 0x7fff;
				break;
			case 0x102:
				if (!Seguir(AccionB))
					Seguir(AccionA);
				break;
			case 0x103:
				if (!Seguir(AccionA))
					Seguir(AccionB);
				break;
		}
	}
}
