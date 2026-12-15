namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Widget con un sprite del banco 4 centrado ("SprWinObj", vtable 0x4b3ff4): Win con estado 0x10.</summary>
public class SprWin : Win
{
	public ushort Sprite; // +0x40

	// FUN_0047bf2a: constructor de SprWin
	public SprWin(Interfaz ui, ushort id, short x, short y, short ancho, short alto, ushort sprite)
		: base(ui, id, x, y, ancho, alto, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Estado |= 0x10;
		Sprite = sprite;
	}

	/// <summary>vslot 0x8 (FUN_0047c393).</summary>
	public override string Nombre() { Traza(0x08); return "SprWinObj"; }

	/// <summary>vslot 0x18 (FUN_0047bf80).</summary>
	public override void Dibujar(IPintor p) { Traza(0x18); DibujarSprite(p); }

	/// <summary>FUN_0047bf80 sin despacho virtual.</summary>
	protected void DibujarSprite(IPintor p) => p.Sprite(Sprite, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
}

/// <summary>Botón de los cilindros del menú ("CylButtonObj", vtable 0x4ab2b4): Button de 100×0x19 en x 0x5b,
/// fuente 2, con su ayuda (+0x16) y una palanca (<see cref="CylSwitch"/>) en el panel de palancas.</summary>
public class CylButton : Button
{
	public CylSwitch Palanca;
	public uint Funcion; // la función del exe de su acción (+0x44)

	// FUN_00441258: constructor de CylButton
	public CylButton(Interfaz ui, Panel palancas, ushort id, short y, ushort texto, System.Action<Button> accion, ushort ayuda)
		: base(ui, id, 0x5b, y, 100, 0x19, accion, texto, 0, 0, 2, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Ayuda = ayuda;
		Palanca = new CylSwitch(ui, y, this);
		palancas.Agregar(Palanca);
	}

	/// <summary>vslot 0x8 (FUN_004412d8).</summary>
	public override string Nombre() { Traza(0x08); return "CylButtonObj"; }

	/// <summary>vslot 0x18 (FUN_004413c1): su texto con sombra en el centro (0x34, 0x30): oculto gris oscuro con sombra gris claro; si
	/// no, sombra negra y verde pulsado, amarillo bajo el ratón o blanco.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		uint color = Ui.GrisOscuro, sombra = Ui.GrisClaro;
		if ((Estado & 0x10) == 0)
		{
			sombra = Ui.Negro;
			color = (Estado & 2) != 0 ? Ui.Verde : (Estado & 4) != 0 ? Ui.Amarillo : Ui.Blanco;
		}
		int y = CentroY();
		int x = CentroX();
		p.TextoSombra(x, y, Ui.Texto(Texto), color, 0xf, Fuente, sombra);
	}
}

/// <summary>Botón de lengua del menú (vtable 0x4aba68: la del CylButton con FUN_00442620 y FUN_004425ac): su número de lengua (+0x48)
/// y su nombre (+0x49).</summary>
public sealed class LangButton : CylButton
{
	public byte Idioma;          // +0x48
	public string NombreIdioma;  // +0x49

	public LangButton(Interfaz ui, Panel palancas, short y, byte idioma, string nombre)
		: base(ui, palancas, 6, y, 0, null, 0)
	{
		Idioma = idioma; NombreIdioma = nombre;
		Funcion = 0x47b934; // FUN_0047b934 (vacía): la lengua se elige con su vslot 0xf4
	}

	/// <summary>vslot 0x18 (FUN_00442620): el nombre con sombra negra, blanco, amarillo bajo el ratón y verde si es la lengua actual
	/// (DAT_004d3600).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		uint color = (Estado & 4) != 0 ? Ui.Amarillo : Ui.Blanco;
		if (Idioma == Ui.IdiomaActual) color = Ui.Verde;
		p.TextoSombra((X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, NombreIdioma, color, 0xf, Fuente, Ui.Negro);
	}

	/// <summary>vslot 0xf4 (FUN_004425ac): cambia a su lengua (la carga es del Motor: FUN_004593be y la recarga de textos).</summary>
	public override void Accion() { Traza(0xf4); Ui.ElegirIdioma?.Invoke(Idioma); }
}

/// <summary>Palanca de un botón de los cilindros ("CylSwitchObj", vtable 0x4ab3e8): Win id 6 de 0x34×0x15 en
/// (0x14, y − 0x57), cursor 0x17, con su sprite (+0x40, 0xd–0x11) y su botón (+0x44); oculta si el botón lo está.</summary>
public sealed class CylSwitch : Win
{
	public ushort Sprite = 0xd; // +0x40
	public CylButton Boton;     // +0x44

	// FUN_004412de: constructor de CylSwitch
	public CylSwitch(Interfaz ui, short y, CylButton boton)
		: base(ui, 6, 0x14, (short)(y - 0x57), 0x34, 0x15, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Boton = boton;
		if ((boton.Estado & 0x10) != 0) Estado |= 0x10;
	}

	/// <summary>vslot 0x8 (FUN_0044133f).</summary>
	public override string Nombre() { Traza(0x08); return "CylSwitchObj"; }

	/// <summary>vslot 0x18 (FUN_00441345): en cada cuadro con animación baja hacia 0xd o, si ella o su botón están bajo el ratón, sube
	/// hacia 0x11; su sprite centrado.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Ui.AnimarPaneles)
		{
			if ((Estado & 4) == 0 && (Boton.Estado & 4) == 0) { if (Sprite >= 0xe) Sprite--; }
			else if (Sprite <= 0x10) Sprite++;
		}
		p.Sprite(Sprite, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
	}

	/// <summary>vslot 0xf4 (FUN_004413b6): pulsa su botón.</summary>
	public override void Accion() { Traza(0xf4); Boton.Accion(); }
}

/// <summary>Lo que los cilindros piden del resto del juego: las acciones del menú (por la dirección de su función en el exe) y las
/// condiciones de sus botones.</summary>
public interface IMenuCilindros
{
	/// <summary>La acción del botón (~FUN_00441d21, ~FUN_00441d59, …; la de la página 3 es el salto ~0x441cad a ~FUN_00441818). Las
	/// direcciones van con 8 dígitos (0x00441d21): son menciones; las acciones del menú están portadas en Flujo.Accion.</summary>
	System.Action Accion(uint funcion);
	/// <summary>FUN_0045cf95 (Logica.Puntuacion.Prision: el perfil sigue en prisión): sin el botón 0x28 de la página 1.</summary>
	bool SinPrimera { get; }
	/// <summary>DAT_004c835a & 0x10: sin el botón 0x28 de la página 1.</summary>
	bool Bandera10 { get; }
	/// <summary>DAT_004d408a: con el botón 0x95 de la página 2.</summary>
	bool Red { get; }
	/// <summary>NOTA DEL REMAKE: el juego aún no tiene red (0.3): On-Line Game y Network Game (página 5) quedan inactivos. El exe no lo tiene (falso).</summary>
	bool SinRed => false;
}

/// <summary>Cilindro de arriba del menú principal ("TopCylinderObj", vtable 0x4ab7b0, constructor FUN_00441e78): SlidePanel id 0x80
/// de 0x109×0x1e0 en (0xf, −0xf5) que baja 0xf5, fondo del sprite 6, con el de abajo (+0x60) dentro.</summary>
public sealed class TopCylinder : SlidePanel
{
	public readonly BtmCylinder Abajo; // +0x60

	public TopCylinder(Interfaz ui, IMenuCilindros menu) : base(ui, 0x80, 0xf, -0xf5, 0x109, 0x1e0, 0, 0xf5, 6)
	{
		Estado |= 0x100;
		Abajo = new BtmCylinder(ui, menu);
		Agregar(Abajo);
	}

	/// <summary>vslot 0x8 (FUN_004426b4).</summary>
	public override string Nombre() { Traza(0x08); return "TopCylinderObj"; }

	/// <summary>vslot 0x84 (FUN_00460c6f): al llegar al reposo se marca para cerrar.</summary>
	public override void AlLlegarReposo() { Traza(0x84); Estado |= 1; }

	/// <summary>vslot 0x18 (FUN_004426ba): avanza (0x154), se dibuja como SlidePanel (que vuelve a avanzar), el sprite 5 centrado y la
	/// cuerda del de abajo (FUN_0044270d).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Deslizar();
		DibujarDeslizante(p);
		p.Sprite(5, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
		Cuerda(p, Abajo);
	}

	/// <summary>FUN_0044270d: el sprite 9–12 en el centro del cilindro de abajo según cuánto bajó: ((Y0 − reposo)·3 + recorrido/2) / recorrido + 9.</summary>
	static void Cuerda(IPintor p, SlidePanel c)
	{
		ushort u = (ushort)(c.ActivoY - c.ReposoY);
		int i = (((c.Y0 - c.ReposoY) * 3 + (u >> 1)) / u + 9) & 0xffff;
		p.Sprite(i, (c.X1 + 1 + c.X0) / 2, (c.Y1 + 1 + c.Y0) / 2, 6);
	}
}

/// <summary>Cilindro de abajo del menú principal ("BtmCylinderObj", vtable 0x4ab90c): SlidePanel id 0x81 de
/// 0x109×0x1e0 en (0, −0x10c) que baja 0x10c, fondo del sprite 8; dentro el panel de palancas 0x82 (+0x64, se desliza 0x60 a la derecha,
/// fondo 0x12), el marco 0x84 (SprWin del sprite 7) y los botones de la página pedida (+0x60; nace en la 1).</summary>
public sealed class BtmCylinder : SlidePanel
{
	public byte Pagina;              // +0x60
	public readonly SlidePanel Palancas; // +0x64
	public readonly IMenuCilindros Menu;

	// FUN_00441ecf: constructor de BtmCylinder
	public BtmCylinder(Interfaz ui, IMenuCilindros menu) : base(ui, 0x81, 0, -0x10c, 0x109, 0x1e0, 0, 0x10c, 8)
	{
		Menu = menu;
		Estado |= 0x100;
		Palancas = new SlidePanel(ui, 0x82, 0x70, 0x5e, 0x79, 0xff, 0x60, 0, 0x12);
		Agregar(Palancas);
		Agregar(new SprWin(ui, 0x84, 0, 0, 0x109, 0x1e0, 7));
		Pagina = 1;
		Armar();
	}

	/// <summary>vslot 0x8 (FUN_00441f78).</summary>
	public override string Nombre() { Traza(0x08); return "BtmCylinderObj"; }

	/// <summary>vslots 0x78 y 0x7c (FUN_00441f7e): el sonido 4 en su centro.</summary>
	public override void AlActivar() { Traza(0x78); Ui.Sonar(4, (short)CentroX()); }
	public override void AlDesactivar() { Traza(0x7c); Ui.Sonar(4, (short)CentroX()); }

	/// <summary>vslot 0x18 (FUN_00442687): si hay página pedida y las palancas están en reposo (0x74), la arma y las activa (0x68);
	/// luego como SlidePanel.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Pagina != 0 && Palancas.PuedeActivarse())
		{
			Armar();
			Palancas.Activar();
		}
		DibujarDeslizante(p);
	}

	/// <summary>FUN_00441f91: marca para cerrar las palancas (0x140) y sus botones salvo el 0x82 y el 0x84, y da de alta los de la
	/// página: id, y, texto, acción y ayuda; la última de cada página (id 0x27, y 0x12d) vuelve o sale.</summary>
	public void Armar()
	{
		Palancas.MarcarHijos();
		for (var n = Hijos.Inicio.Sig; n != Hijos.Fin; n = n.Sig)
			if (n.Valor.Id != 0x82 && n.Valor.Id != 0x84) n.Valor.Estado |= 1;
		CylButton B(ushort id, short y, ushort texto, uint f, ushort ayuda = 0)
		{
			var accion = Menu.Accion(f);
			var b = new CylButton(Ui, Palancas, id, y, texto, accion == null ? null : _ => accion(), ayuda) { Funcion = f };
			Agregar(b);
			return b;
		}
		// IMenuCilindros.SinRed: el estado 0x10 del exe (texto gris, sin clic) en el botón y su palanca
		void Inactivo(CylButton b)
		{
			b.Estado |= 0x10;
			b.Palanca.Estado |= 0x10;
		}
		switch (Pagina)
		{
			case 1:
				if (!Menu.SinPrimera && !Menu.Bandera10) B(0x28, 0x71, 0x298, 0x00441d21);
				B(0x69, 0xa0, 0x31, 0x00441d59);
				B(0x94, 0xcf, 0x294, 0x00441bd8);
				B(0xc0, 0xfe, 0x2aa, 0x00441bee);
				B(0x27, 0x12d, 9, 0x004414aa);
				break;
			case 2:
				B(0x68, 0x71, 0x2e7, 0x00441bfa);
				if (Menu.Red) B(0x95, 0xa0, 0x2e9, 0x00441c06);
				B(0xdb, 0xcf, 0x37, 0x00441d47);
				B(0x2e, 0xfe, 0x35, 0x00441d50);
				B(0x27, 0x12d, 0xf, 0x00441d18);
				break;
			case 3:
				B(0x69, 0x71, 0x33, 0x00441c12);
				B(0x117, 0xa0, 0x3ef, 0x00441cad, 0x3f3);
				B(0x29, 0xcf, 0x29a, 0x00441d3e);
				B(0x27, 0x12d, 0xf, 0x00441d2a);
				Ui.BuscarId(0x83)?.Activar();
				break;
			case 4:
				Agregar(new LangButton(Ui, Palancas, 0x71, 0, "English"));
				Agregar(new LangButton(Ui, Palancas, 0xa0, 1, "Français"));
				Agregar(new LangButton(Ui, Palancas, 0xcf, 2, "Deutsch"));
				B(0x27, 0x12d, 0xf, 0x00441d59);
				break;
			case 5:
				B(0x10f, 0x71, 0x3da, 0x00441c1e);
				var enLinea = B(0x102, 0xa0, 0x3b7, 0x00441c3f);
				var enRed = B(0x7f, 0xcf, 0x3b9, 0x00441c2a);
				if (Menu.SinRed)
				{
					Inactivo(enLinea);
					Inactivo(enRed);
				}
				B(0x10c, 0xfe, 0x3a1, 0x00441c98);
				B(0x27, 0x12d, 0xf, 0x00441d21);
				break;
			case 6:
				B(0x2e, 0x71, 0x34, 0x00441cdb);
				B(0x2e, 0xa0, 0x397, 0x00441ceb);
				B(0x2e, 0xcf, 0x385, 0x00441cfd);
				B(0x27, 0x12d, 0xf, 0x00441d21);
				break;
		}
		Pagina = 0;
	}
}
