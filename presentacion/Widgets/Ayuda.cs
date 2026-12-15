using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que la ayuda lee fuera de la interfaz.</summary>
public interface IAyuda
{
	/// <summary>~FUN_00403411 / ~FUN_00434884: los «help*.ash» del .adf, en orden.</summary>
	IReadOnlyList<string> Paginas { get; }
	/// <summary>El contenido del .ash (~FUN_004015ab abre el archivo).</summary>
	byte[] Archivo(string nombre);
	/// <summary>DAT_004ca444: el texto del archivo help.&lt;idioma&gt; (~FUN_0044309b lo carga al crear el panel).</summary>
	string Texto(int id);
	/// <summary>DAT_004d6678 &amp; 8 (el editor): la ayuda abre en la última página.</summary>
	bool AbrirAlFinal { get; }
}

/// <summary>Un elemento de una página de ayuda ("HelpItemObj", vtable 0x4a9834): Win con su id (0xc4 sprite, 0xc5 sprite del
/// ratón, 0xc6 texto), su valor (+0x40), color (+0x42), fuente (+0x43) y acción (+0x44).</summary>
public sealed class HelpItem : Win
{
	public readonly ushort Valor;
	public readonly byte Color, FuenteTexto;
	readonly IAyuda datos;

	// FUN_00422d0f: constructor de HelpItem
	public HelpItem(Interfaz ui, IAyuda d, ushort id, short x, short y, short ancho, short alto, ushort valor, byte color, byte fuente, ushort estilo)
		: base(ui, id, x, y, ancho, alto, estilo, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		datos = d; Valor = valor; Color = color; FuenteTexto = fuente;
	}

	/// <summary>vslot 0x8 (FUN_00422f8d).</summary>
	public override string Nombre() { Traza(0x08); return "HelpItemObj"; }

	/// <summary>vslot 0x18 (FUN_00422d7e): con estilo 8, recortado a sí mismo (0x9c; nada si no toca); en su centro (0x30, 0x34) el sprite del
	/// banco 4 (0xc4) o del ratón (0xc5), o el texto partido a su tamaño con su fuente y su color (0xc6, alineación 5 en su esquina);
	/// repone el recorte y dibuja su fondo (FUN_0047b698).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		var guardado = new short[4];
		if ((Estilo & 8) != 0 && !Recortar(guardado)) return;
		short cx = (short)CentroX(), cy = (short)CentroY();
		switch (Id)
		{
			case 0xc4: p.Sprite(Valor, cx, cy, 6); break;
			case 0xc5: p.SpriteRaton(Valor, cx, cy, 6); break;
			case 0xc6:
				short w = (short)(X1 - X0 + 1), h = (short)(Y1 - Y0 + 1);
				string t = datos.Texto(Valor);
				if (Ui.Fuentes != null)
				{
					var buf = new byte[200];
					Ui.Fuentes.Cortar(System.Text.Encoding.Latin1.GetBytes(t + "\0"), buf, ref w, ref h, FuenteTexto, 199);
					t = System.Text.Encoding.Latin1.GetString(buf, 0, System.Array.IndexOf(buf, (byte)0));
				}
				p.TextoAlineado(X0, Y0, t, Ui.Paleta?.Invoke(Color) ?? Color, 5, FuenteTexto); // el color es índice de paleta
				break;
		}
		if ((Estilo & 8) != 0) Ui.Recorte = new Interfaz.Rect { X0 = guardado[0], Y0 = guardado[1], X1 = guardado[2], Y1 = guardado[3] };
		DibujarFondo(p);
	}

	/// <summary>FUN_00422e8f: los elementos de un .ash (u16 cuenta; por elemento u16 id, x, y, ancho, alto, valor y bytes color y fuente),
	/// dados de alta en el panel con la vslot 0x134.</summary>
	public static void Cargar(Interfaz ui, IAyuda d, byte[] ash, Panel panel, ushort estilo)
	{
		int o = 0;
		ushort U16() { var v = (ushort)(ash[o] | ash[o + 1] << 8); o += 2; return v; }
		int n = U16();
		for (int i = 0; i < n; i++)
		{
			ushort id = U16(), x = U16(), y = U16(), w = U16(), h = U16(), v = U16();
			byte c = ash[o++], f = ash[o++];
			panel.Agregar(new HelpItem(ui, d, id, (short)x, (short)y, (short)w, (short)h, v, c, f, estilo));
		}
	}
}

/// <summary>El panel de ayuda ("HelpPanelObj", vtable 0x4b22b8, FUN_00475e3c): SlidePanel 0x89 de 0x15e×0x179 en (−0x168, 0x41) que entra
/// 0x168, fondo 0x16c1, con sus páginas (los help*.ash), la página vigente (+0x60) y sus botones.</summary>
public sealed class HelpPanel : SlidePanel
{
	public byte Indice;               // +0x60
	readonly IReadOnlyList<string> paginas;
	readonly IAyuda datos;

	/// <summary>FUN_00475e3c: abre en la primera página o, en el editor (DAT_004d6678 &amp; 8), en la última, y arma la página vigente (FUN_00475f62).</summary>
	public HelpPanel(Interfaz ui, IAyuda d) : base(ui, 0x89, -0x168, 0x41, 0x15e, 0x179, 0x168, 0, 0x16c1)
	{
		datos = d;
		paginas = d.Paginas;
		Indice = 0;
		if (d.AbrirAlFinal) Indice = (byte)(paginas.Count - 1);
		Rearmar();
		ActivarWin();
	}

	/// <summary>vslot 0x8 (FUN_00475eed).</summary>
	public override string Nombre() { Traza(0x08); return "HelpPanelObj"; }
	/// <summary>vslot 0x84 (FUN_00460c6f): al llegar al reposo se marca para cerrar.</summary>
	public override void AlLlegarReposo() { Traza(0x84); Estado |= 1; }
	/// <summary>vslot 0xbc (FUN_00475f01): en la primera página.</summary>
	public override bool EnMinimo() { Traza(0xbc); return Indice == 0; }
	/// <summary>vslot 0xc0 (FUN_00475ef3): en la última.</summary>
	public override bool EnMaximo() { Traza(0xc0); return (uint)(paginas.Count - 1) <= Indice; }

	/// <summary>vslot 0xc4 (FUN_00475f0a): si no está en la última, la siguiente y se rearma (0x15c).</summary>
	public override void Aumentar()
	{
		Traza(0xc4);
		if (EnMaximo()) return;
		Indice++;
		Rearmar15c();
	}

	/// <summary>vslot 0xc8 (FUN_00475f36): si no está en la primera, la anterior y se rearma (0x15c).</summary>
	public override void Disminuir()
	{
		Traza(0xc8);
		if (EnMinimo()) return;
		Indice--;
		Rearmar15c();
	}

	/// <summary>vslot 0x15c (FUN_00475f62).</summary>
	public void Rearmar15c() { Traza(0x15c); Rearmar(); }
	public override void Vslot15c(int arg) => Rearmar15c();

	/// <summary>FUN_00475f62: marca los hijos para borrarse (0x140), pone las flechas de página que tocan (menos 0xf en (2, 0x143) y más 0xe en
	/// (0x12a, 0x143), 0x32×0x32, sprites 0x16c2/0x16c3), el botón de cerrar 0x27 en (300, 0x28) de 0x25×0x23 (sprite 0x16d6) y los elementos
	/// de la página vigente.</summary>
	void Rearmar()
	{
		MarcarHijos();
		if (!EnMinimo())
			Agregar(new BotonMenos(Ui, 2, 0x143, 0x32, 0x32, 0x16c2, Ui.GrisClaro, Ui.GrisOscuro, Ui.Blanco, Ui.GrisClaro, Ui.Blanco, Ui.Verde));
		if (!EnMaximo())
			Agregar(new BotonMas(Ui, 0x12a, 0x143, 0x32, 0x32, 0x16c3, Ui.GrisClaro, Ui.GrisOscuro, Ui.Blanco, Ui.GrisClaro, Ui.Blanco, Ui.Verde));
		Agregar(new Button(Ui, 0x27, 300, 0x28, 0x25, 0x23, _ => PantallaAyuda.Cerrar(Ui), 0, 0, 0x16d6, 6, 0, false,
			Ui.Negro, Ui.Gris, Ui.Blanco, Ui.Negro, Ui.Blanco, Ui.Verde));
		if (Indice < paginas.Count) HelpItem.Cargar(Ui, datos, datos.Archivo(paginas[Indice]), this, 0);
	}
}

/// <summary>La ayuda (FUN_00475e0e, FUN_004752a9).</summary>
public static class PantallaAyuda
{
	/// <summary>FUN_00475e0e: si no hay un panel 0x89, lo abre.</summary>
	public static void Abrir(Interfaz ui, IAyuda d)
	{
		if (ui.BuscarId(0x89) != null) return;
		(ui.Raiz as Panel)?.Agregar(new HelpPanel(ui, d));
	}

	/// <summary>FUN_004752a9: cierra el panel 0x89 (FUN_0047d7ca).</summary>
	public static void Cerrar(Interfaz ui) => ui.DesactivarId(0x89);
}
