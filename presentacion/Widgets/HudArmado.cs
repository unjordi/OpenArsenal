using System.Linq;
using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que el armado del HUD (FUN_00477879) lee de la partida y las funciones del exe que cuelga de sus botones.</summary>
public interface IArmadoHud
{
	/// <summary>DAT_004d6708, DAT_004d66c4, DAT_004d66e0: x de la vista, y de su borde inferior y ancho (la barra del sistema).</summary>
	(short X, short YVista, short Ancho) Vista { get; }
	/// <summary>DAT_004d3428 (0x10: diplomacia), DAT_004d6678 (8, 0x10, 0x20: modos de pantalla), DAT_004d342a (1 = partida normal).</summary>
	byte Opciones { get; }
	byte Pantalla { get; }
	byte Modo { get; }
	/// <summary>DAT_004d673c (minimapa), DAT_004c9178/80/88 (vistas de radar disponibles), DAT_004c91ac (la vigente).</summary>
	bool MiniMapa { get; }
	(bool, bool, bool) Radares { get; }
	int Radar { get; }
	/// <summary>DAT_004d35ff (banderas de sonido), DAT_004d35fd (velocidad 0–4), DAT_004d3649 (umbral de reparación), DAT_004d3601,
	/// DAT_004c835a (opciones de la partida).</summary>
	byte Sonido { get; }
	byte Velocidad { get; }
	byte Reparacion { get; }
	byte Opciones3601 { get; }
	ushort OpcionesPartida { get; }
	/// <summary>DAT_004d3602, DAT_004d3603, DAT_004d3646, DAT_004d3647, DAT_004d3648: volúmenes de los cinco potenciómetros.</summary>
	byte[] Volumenes { get; }
	IGruposControl Grupos { get; }
	IReadOnlyList<ModoVideo> Modos { get; }
	/// <summary>NOTA DEL REMAKE: si se juega a pantalla completa (null = sin el renglón «Full Screen» en Display Size) y qué hace ese renglón.</summary>
	bool? PantallaCompleta => null;
	System.Action<Button> AlternarPantallaCompleta => null;
	IRocola Rocola { get; }
	/// <summary>La función del exe en esa dirección como acción de un botón o del valor de un potenciómetro. Las direcciones van con 8
	/// dígitos (0x00474ddc): son menciones de funciones que no se portan aquí y la matriz de cobertura no las cuenta.</summary>
	System.Action<Button> Accion(uint funcion);
	System.Action<int> AlCambiar(uint funcion);
	/// <summary>Los paneles laterales de la raíz DAT_004d667c (~FUN_00476f3b, ~FUN_00476724, ~FUN_004764bf): fuera del HUD.</summary>
	void Laterales(uint funcion);
}

/// <summary>La rocola de MP3 (FRONTERA: módulo de audio). Lo que la carpeta MUSIC lee de ella.</summary>
public interface IRocola
{
	/// <summary>~FUN_0046ae63: suena una canción y no está en pausa ni detenida.</summary>
	bool Sonando { get; }
	/// <summary>~FUN_0046ae4d: la canción vigente está en pausa.</summary>
	bool EnPausa { get; }
	/// <summary>~FUN_0046a11b(ancho, fuente): el título de la canción vigente desplazándose, o null.</summary>
	string Marquesina(int ancho, byte fuente);
	/// <summary>DAT_004d4440: las canciones de la lista (el panel 0x109 las toma al armarse, FUN_0046a22a); null = ninguna.</summary>
	ListaExe<OpenArsenal.Presentacion.Sonido.CancionObj> Canciones => null;
}

/// <summary>Botón de una carpeta ("FolderButtonObj", vtable 0x4b2910 = la de Button con FUN_0047876d y el dibujo FUN_0047cb0c).</summary>
public sealed class FolderButton : Button
{
	public FolderButton(Interfaz ui, ushort id, short y, System.Action<Button> accion, ushort texto)
		: base(ui, id, 0x15, y, 0x68, 0xe, accion, texto, 0, 0, 7, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde) { }

	/// <summary>vslot 0x8 (FUN_0047876d).</summary>
	public override string Nombre() { Traza(0x08); return "FolderButtonObj"; }

	/// <summary>vslot 0x18 (FUN_0047cb0c): bajo el ratón fondo granate; el texto con sombra centrado, gris si está oculto, verde si está
	/// hundido o blanco.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if ((Estado & 4) != 0) p.Rectangulo(X0, Y0, X1, Y1, Ui.Granate);
		uint color = (Estado & 0x10) != 0 ? Ui.Gris : (Estado & 0x20) != 0 ? Ui.Verde : Ui.Blanco;
		p.TextoSombra((X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, Ui.Texto(Texto), color, 0xf, Fuente, Ui.Negro);
	}
}

/// <summary>Lista de canciones de la rocola ("SongPanelObj", vtable 0x4b1884, FUN_0046a22a): ScrollPanel id 0x109, eje y. FRONTERA: las
/// canciones (SongObj de la lista global DAT_004d4440) son del módulo de audio; aquí la lista nace vacía.</summary>
public sealed class SongPanel : ScrollPanel
{
	/// <summary>FUN_0046a22a: el panel con las canciones de la lista, una bajo otra de <paramref name="renglon"/> de alto y todo el ancho.</summary>
	public SongPanel(Interfaz ui, short x, short y, short ancho, short alto, ListaExe<OpenArsenal.Presentacion.Sonido.CancionObj> lista = null, short renglon = 0)
		: base(ui, 0x109, x, y, ancho, alto, 0, 0, true)
	{
		short yy = 0;
		if (lista != null)
			foreach (var c in lista.Valores().ToList())
			{
				c.X0 = 0;
				c.Y1 = (short)(renglon - 1 + yy);
				c.X1 = (short)(ancho - 1);
				c.Y0 = yy;
				AgregarDirecto(c);
				yy += renglon;
			}

		Recalcular();
	}

	/// <summary>vslot 0x8 (FUN_0046a2c4).</summary>
	public override string Nombre() { Traza(0x08); return "SongPanelObj"; }

	/// <summary>FUN_0046a323: una canción nueva de <paramref name="alto"/> de alto bajo la última (o arriba si es la primera); recalcula el tope
	/// y se desplaza hacia el final.</summary>
	public void Agregar(OpenArsenal.Presentacion.Sonido.CancionObj c, short alto)
	{
		c.X0 = 0;
		var w = Ancho();
		c.Y0 = 0;
		c.X1 = (short)(w - 1);
		c.Y1 = (short)(alto - 1);
		Agregar(c);
		if (Hijos.Cursor != Hijos.Inicio)
			Hijos.Cursor = Hijos.Cursor.Ant;
		if (Hijos.Cursor != Hijos.Inicio)
		{
			var y1 = Hijos.Cursor.Valor.Y1;
			c.Y0 = (short)(y1 + 1);
			c.Y1 = (short)(y1 + alto);
		}

		Recalcular();
		DireccionB8(1);
	}

	/// <summary>FUN_0046a39c: las canciones desde la quitada suben lo que ella mide; recalcula el tope.</summary>
	public void Quitar(OpenArsenal.Presentacion.Sonido.CancionObj c)
	{
		int h = 0;
		Hijos.Cursor = Hijos.Inicio.Sig;
		if (Hijos.Cursor != Hijos.Fin)
			do
			{
				var w = Hijos.Cursor.Valor;
				if (w == c)
					h = w.Alto();
				w.Mover(0, (short)-h);
				if (Hijos.Cursor != Hijos.Fin)
					Hijos.Cursor = Hijos.Cursor.Sig;
			}
			while (Hijos.Cursor != Hijos.Fin);
		Recalcular();
	}

	/// <summary>FUN_0046a3fc: un Panel con la lista (en (0xd, 1), 0xe menos ancho y 2 menos alto, renglones del alto dado) y sus flechas
	/// 0xb (1, 1) y 0xc (1, alto − 0xd) de 0xc×0xc, sprites 0x16b4/0x16b5.</summary>
	public static Panel ConFlechas(Interfaz ui, ushort id, short x, short y, short ancho, short alto, ushort estilo, uint c1, uint c2, uint c3,
		ListaExe<OpenArsenal.Presentacion.Sonido.CancionObj> lista = null, short renglon = 0xc)
	{
		var p = new Panel(ui, id, x, y, ancho, alto, estilo, c1, c2, c3, 6);
		var l = new SongPanel(ui, 0xd, 1, (short)(ancho - 0xe), (short)(alto - 2), lista, renglon);
		p.Agregar(l);
		p.Agregar(new ScrollBtn(ui, l, 0xb, 1, 1, 0xc, 0xc, 0x16b4));
		p.Agregar(new ScrollBtn(ui, l, 0xc, 1, (short)(alto - 0xd), 0xc, 0xc, 0x16b5));
		return p;
	}
}

/// <summary>Carpeta MUSIC ("MusicFolderObj", vtable 0x4b330c, FUN_00478d84): carpeta 0xba con pestaña 0x16b2 y rótulo 0x2a7, los
/// botones de la rocola (parar, tocar, pausa, siguiente, buscar), la lista de canciones 0xbb y en su cajón el panel 0xd1 de volúmenes.</summary>
public sealed class MusicFolder : Folder
{
	public readonly IRocola Rocola;

	/// <summary>FUN_00478d84: la carpeta MUSIC con su rocola, el volumen y el explorador de música.</summary>
	public MusicFolder(Interfaz ui, short x, IArmadoHud d) : base(ui, 0xba, x, 0x16b2, 0x2a7)
	{
		Rocola = d.Rocola;
		Agregar(new Button(ui, 0xbc, 0x15, 0x24, 0x14, 0x14, d.Accion(0x0046adf1), 0, 4, 0x16b6, 6, 0x3cd, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde));
		Agregar(new Button(ui, 0xbd, 0x29, 0x24, 0x14, 0x14, d.Accion(0x0046ae2a), 0, 5, 0x16b8, 6, 0x3cc, Rocola.Sonando, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde));
		Agregar(new Button(ui, 0xbf, 0x3d, 0x24, 0x14, 0x14, d.Accion(0x0046ae12), 0, 5, 0x16bc, 6, 0x3cf, Rocola.EnPausa, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde));
		Agregar(new Button(ui, 0xbe, 0x51, 0x24, 0x14, 0x14, d.Accion(0x0046adac), 0, 4, 0x16ba, 6, 0x3ce, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde));
		Agregar(new Button(ui, 0x107, 0x65, 0x24, 0x1a, 0x14, d.Accion(0x0046abea), 0, 4, 0x16d9, 6, 0x3d0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde));
		Agregar(SongPanel.ConFlechas(ui, 0xbb, 0x14, 0x3a, 0x6c, 0x42, 0, ui.Negro, ui.Gris, ui.Blanco, Rocola.Canciones, 0xc));
		var vol = new Panel(ui, 0xd1, 0xc, 10, 0x6e, 0x4e, 0, ui.Negro, ui.Gris, ui.Blanco, 6);
		var v = d.Volumenes;
		vol.Agregar(new PotObj(ui, 0xd2, 10, 0xf, 10, 0x30, v[0], 100, 0x16d7, 0x16d8, 0x2f8, d.AlCambiar(0x004751f5), 8));
		vol.Agregar(new PotObj(ui, 0xd3, 0x1e, 0xf, 10, 0x30, v[1], 100, 0x16d7, 0x16d8, 0x2f9, d.AlCambiar(0x0047520c), 0));
		vol.Agregar(new PotObj(ui, 0x105, 0x32, 0xf, 10, 0x30, v[2], 0x80, 0x16d7, 0x16d8, 0x3c9, d.AlCambiar(0x0047524c), 8));
		vol.Agregar(new PotObj(ui, 0x104, 0x46, 0xf, 10, 0x30, v[3], 0x80, 0x16d7, 0x16d8, 0x3c8, d.AlCambiar(0x0047526f), 0));
		vol.Agregar(new PotObj(ui, 0x103, 0x5a, 0xf, 10, 0x30, v[4], 0x80, 0x16d7, 0x16d8, 0x3c7, d.AlCambiar(0x0047522b), 8));
		Cajon.Agregar(vol);
	}

	/// <summary>vslot 0x8 (FUN_00479467).</summary>
	public override string Nombre() { Traza(0x08); return "MusicFolderObj"; }

	/// <summary>vslot 0x68 (FUN_0047946d): se activa (FUN_0047b798) y abre su cajón en el panel de volúmenes (0x15c(0xd1)).</summary>
	public override void Activar() { Traza(0x68); ActivarWin(); AbrirCajon(0xd1); }

	/// <summary>vslot 0x5c (FUN_00479486): su fondo en el centro y, 15 px bajo el borde con sombra, el título de la canción vigente
	/// desplazándose (~FUN_0046a11b(100, 9), verde, fuente 9) o, si no hay, su rótulo (blanco, fuente 6).</summary>
	public override void DibujarEncima(IPintor p)
	{
		Traza(0x5c);
		int x = CentroX();
		short y = (short)CentroY();
		p.Sprite(SpriteFondo, (short)x, y, 6);
		string t = Rocola.Marquesina(100, 9);
		if (t == null) p.TextoSombra(x, (short)(Y0 + 0xf), Ui.Texto(Rotulo), Ui.Blanco, 0xf, 6, Ui.Negro);
		else p.TextoSombra(x, (short)(Y0 + 0xf), t, Ui.Verde, 0xf, 9, Ui.Negro);
	}
}

/// <summary>El HUD de partida en la barra del sistema (FUN_00477879).</summary>
public static class ArmadoHud
{
	/// <summary>Valores de y de los interruptores de radar (tabla 0x4c4f08).</summary>
	static readonly short[] AlturasRadar = { 1, 15, 29, 43, 57, 71 };

	/// <summary>FUN_00477879: marca la barra 0x2a anterior y da de alta en la raíz la nueva con las diez pestañas de grupo; con diplomacia
	/// (Opciones & 0x10, sin Pantalla & 8) la carpeta 0xac de propuestas y respuestas; la carpeta MUSIC; la de opciones 0x11 (vista, radar,
	/// «Display Size», sonido, velocidad, reparación y opciones de partida); la de juego 0x2b con sus botones según la pantalla, y los
	/// paneles laterales que tocan.</summary>
	public static SysBar Armar(Interfaz ui, IArmadoHud d)
	{
		ui.MarcarId(0x2a);
		var (vx, vy, va) = d.Vista;
		var sb = new SysBar(ui, vx, vy, va);
		(ui.Raiz as Panel)?.Agregar(sb);
		for (byte n = 0; n < 10; n++) sb.Agregar(new GroupPanel(ui, d.Grupos, n));
		System.Action<Button> A(uint f) => d.Accion(f);
		if ((d.Opciones & 0x10) != 0 && (d.Pantalla & 8) == 0)
		{
			var f = new Folder(ui, 0xac, 0x5a, 0x7e, 0x17c);
			sb.Agregar(f);
			f.Agregar(new FolderIndex(ui, 0xae, 0x34, 0x253));
			f.AgregarAlCajon(new DrawerButton(ui, 0xae, 0xf, A(0x0041632a), 0x17f));
			f.AgregarAlCajon(new DrawerButton(ui, 0xae, 0x1d, A(0x00416357), 0x181));
			f.AgregarAlCajon(new DrawerButton(ui, 0xae, 0x2b, A(0x004163b1), 0x21c));
			f.AgregarAlCajon(new DrawerButton(ui, 0xae, 0x39, A(0x004162fd), 0x17e));
			f.Agregar(new FolderIndex(ui, 0xad, 0x42, 0x252));
			f.AgregarAlCajon(new DrawerButton(ui, 0xad, 0xf, A(0x004162d0), 0x17d));
			f.AgregarAlCajon(new DrawerButton(ui, 0xad, 0x1d, A(0x00416384), 0x180));
			f.AgregarAlCajon(new DrawerButton(ui, 0xad, 0x2b, A(0x004163da), 0x183));
		}
		sb.Agregar(new MusicFolder(ui, 0x3c, d));
		var o = new Folder(ui, 0x11, 0x1e, 0x78, 0x2d);
		sb.Agregar(o);
		if (d.Modo == 1) o.Agregar(new FolderIndex(ui, 0xc2, 0x26, 0x407));
		int c = 1;
		o.AgregarAlCajon(new DrawerToggle(ui, 0xc2, AlturasRadar[c++], 0x408, A(0x00474e57), d.MiniMapa));
		o.AgregarAlCajon(new DrawerToggle(ui, 0xc2, AlturasRadar[c++], 0x40a, A(0x0047783a), d.Radar == 1));
		var (r1, r2, r3) = d.Radares;
		if (r1) o.AgregarAlCajon(new DrawerToggle(ui, 0xc2, AlturasRadar[c++], 0x40b, A(0x00477843), d.Radar == 2));
		if (r2) o.AgregarAlCajon(new DrawerToggle(ui, 0xc2, AlturasRadar[c++], 0x40c, A(0x00477855), d.Radar == 3));
		if (r3) o.AgregarAlCajon(new DrawerToggle(ui, 0xc2, AlturasRadar[c], 0x40d, A(0x00477867), d.Radar == 4));
		o.Agregar(new FolderIndex(ui, 0x126, 0x34, 0x251));
		o.AgregarAlCajon(new VideoResPanel(ui, 0x126, d.Modos, A(0x00475290), d.PantallaCompleta, d.AlternarPantallaCompleta));
		o.Agregar(new FolderIndex(ui, 0x32, 0x42, 0x2e));
		o.AgregarAlCajon(new DrawerToggle(ui, 0x32, 0xf, 0x1b, A(0x00474e27), (d.Sonido & 1) != 0));
		o.AgregarAlCajon(new DrawerToggle(ui, 0x32, 0x1d, 0x1a, A(0x00443fa6), (d.Sonido >> 1 & 1) != 0));
		o.AgregarAlCajon(new DrawerToggle(ui, 0x32, 0x2b, 0x1c, A(0x00443fba), (d.Sonido >> 3 & 1) != 0));
		o.Agregar(new FolderIndex(ui, 0x33, 0x50, 0x24b));
		for (int i = 0; i < 5; i++)
			o.AgregarAlCajon(new DrawerRadio(ui, 0x33, (short)(0xf + 0xe * i), (ushort)(0x24c + i), A(0x00474ddc), d.Velocidad == i));
		o.Agregar(new FolderIndex(ui, 0x11b, 0x5e, 0x3f4));
		byte[] umbrales = { 0, 0x19, 0x21, 0x32, 0x4b };
		for (int i = 0; i < 5; i++)
			o.AgregarAlCajon(new DrawerRadio(ui, 0x11b, (short)(0xf + 0xe * i), (ushort)(0x3f5 + i), A(0x00474fab), d.Reparacion == umbrales[i]));
		if ((d.Pantalla & 0x18) == 0)
		{
			o.Agregar(new FolderIndex(ui, 0x29, 0x6c, 0x299));
			if (d.Modo == 1) o.AgregarAlCajon(new DrawerButton(ui, 0x29, 0xf, A(0x00474f90), 0x37c, 7));
			o.AgregarAlCajon(new DrawerToggle(ui, 0x29, 0x1d, 0x2ee, A(0x00474ecf), (d.Opciones3601 >> 1 & 1) != 0));
			o.AgregarAlCajon(new DrawerToggle(ui, 0x29, 0x2b, 0x406, A(0x00474f43), (d.OpcionesPartida >> 0xb & 1) != 0));
		}
		var j = new Folder(ui, 0x2b, 0, 0x7a, 0x2c);
		sb.Agregar(j);
		if ((d.Pantalla & 0x10) != 0) j.Agregar(new FolderButton(ui, 0xf7, 0x42, A(0x00475d9f), 0x3af));
		else if ((d.Pantalla & 0x20) == 0)
		{
			j.Agregar(new FolderButton(ui, 0x2d, 0x34, A(0x00475d26), 10));
			j.Agregar(new FolderButton(ui, 0xdd, 0x42, A(0x00475cf9), 0x393));
		}
		if ((d.Pantalla & 8) != 0)
		{
			j.Agregar(new FolderButton(ui, 0x2f, 0x26, A(0x00475dff), 0xd));
			j.Agregar(new FolderButton(ui, 0x2e, 0x50, A(0x00475d69), 0xb));
		}
		else j.Agregar(new FolderButton(ui, 0x30, 0x26, A(0x00475e0e), 0xc));
		j.Agregar(new FolderButton(ui, 0x2c, 0x6c, A(0x00475822), 9));
		if ((d.Pantalla & 8) != 0) d.Laterales((d.Pantalla & 0x20) != 0 ? 0x00476724u : 0x00476f3bu);
		else if ((d.Pantalla & 0x10) != 0) d.Laterales(0x004764bf);
		return sb;
	}
}

/// <summary>Lo que la pantalla de partida (FUN_004797c7) lee además del armado del HUD.</summary>
public interface IPantallaPartida : IArmadoHud
{
	/// <summary>DAT_004d6708, DAT_004d6704, DAT_004d66e0, DAT_004d66d4: la vista (x, y, ancho, alto).</summary>
	(short X, short Y, short Ancho, short Alto) VistaRect { get; }
	/// <summary>DAT_004d66c8 (borde derecho de la vista) y DAT_004ca486 (alto de la pantalla de juego) para la lista de mensajes.</summary>
	short DerechaVista { get; }
	short AltoJuego { get; }
	IDatosReloj Reloj { get; }
	IDatosSuministro Suministro { get; }
	/// <summary>Al terminar: ~FUN_00456493 (vslot 0x198 de la selección) y ~FUN_0042235f (rearma los grupos de control desde las unidades).</summary>
	void AlTerminar();
}

/// <summary>Panel de la vista del mapa ("GameViewObj", vtable 0x4b1ff0): Panel sin estilo. Su clic (0x100) y el ratón encima (0x108) son la selección y las
/// órdenes sobre el mapa, que pone la partida (<see cref="Clic"/>, <see cref="Encima"/>).</summary>
public sealed class GameView : Panel
{
	// FUN_004747a1: constructor de GameView
	public GameView(Interfaz ui, ushort id, short x, short y, short ancho, short alto)
		: base(ui, id, x, y, ancho, alto, 0, ui.Negro, ui.Gris, ui.Blanco, 6) { }

	/// <summary>vslot 0x8 (FUN_004777e6).</summary>
	public override string Nombre() { Traza(0x08); return "GameViewObj"; }

	/// <summary>Lo que cierra el menú de la selección (FUN_00456b6a, MenuDelRecuadro.Cerrar).</summary>
	public System.Action CerrarMenu;

	/// <summary>FUN_004748de (GruposDeControl.ClicEnVista) y FUN_00474b6d (GruposDeControl.SoltarEnMapa).</summary>
	public System.Action Clic, Encima;

	/// <summary>vslot 0x100 (FUN_004748de): cada cuadro desde que se pulsa un botón sobre la vista hasta el cuadro en que se suelta, aunque el ratón salga de ella.</summary>
	public override void ProcesarRaton() { Traza(0x100); Clic?.Invoke(); }

	/// <summary>vslot 0x108 (FUN_00474b6d): cada cuadro con el ratón sobre la vista y no sobre algo que cuelga de ella.</summary>
	public override bool TickBajo() { Traza(0x108); Encima?.Invoke(); return true; }

	/// <summary>Destructor FUN_004747fa (vslot 0x0 = FUN_004747de): cierra el menú de la selección y se libera como Panel (FUN_0047bfbd).</summary>
	protected override void Liberar()
	{
		CerrarMenu?.Invoke();
		base.Liberar();
	}

	/// <summary>vslot 0x88 (FUN_00474811): el cursor 0xb (la mira del mapa).</summary>
	public override void CursorPorEstilo() { Traza(0x88); Ui.Raton.PonerCursor(0xb); }

	/// <summary>vslot 0x104 (FUN_0047481a): el ratón está dentro con un margen de 1 en cada lado (el ratón sin signo, el rectángulo con).</summary>
	public override bool RatonDentro()
	{
		Traza(0x104);
		int x = (ushort)Ui.Raton.X, y = (ushort)Ui.Raton.Y;
		return X0 + 1 < x && Y0 + 1 < y && x < X1 - 1 && y < Y1 - 1;
	}
}

/// <summary>La pantalla de partida (FUN_004797c7).</summary>
public static class PantallaPartida
{
	/// <summary>FUN_004797c7: destruye lo que hubiera en la raíz; da de alta la vista 0x1d, el reloj y, sin Pantalla & 8, los paneles de
	/// recursos (FUN_00476140) y la lista de mensajes 0x23 en la vista (FUN_00476470: x = borde derecho − 0x32, y 0x96, 0x28 de ancho,
	/// alto de juego − 0x9b); luego el HUD (FUN_00477879) y lo que sigue a la partida (AlTerminar).</summary>
	public static GameView Armar(Interfaz ui, IPantallaPartida d)
	{
		var raiz = (Panel)ui.Raiz;
		raiz.Hijos.Cursor = raiz.Hijos.Inicio.Sig;
		while (raiz.Hijos.Cuenta != 0)
			raiz.Hijos.Baja()?.Destruir();
		var (x, y, w, h) = d.VistaRect;
		var vista = new GameView(ui, 0x1d, x, y, w, h);
		raiz.Agregar(vista);
		raiz.Agregar(new ClockPanel(ui, d.Reloj));
		if ((d.Pantalla & 8) == 0)
		{
			SupplyPanel.Armar(ui, d.Suministro);
			ui.MarcarId(0x23);
			vista.Agregar(new MessageList(ui, (short)(d.DerechaVista - 0x32), 0x96, 0x28, (short)(d.AltoJuego - 0x9b)));
		}
		ArmadoHud.Armar(ui, d);
		d.AlTerminar();
		return vista;
	}

	/// <summary>FUN_00479ed1: el widget con ese id se activa (vslot 0x68) y, con <paramref name="cajon"/> ≠ 0, recibe su vslot 0x15c con
	/// ese argumento (en las carpetas, abrir ese cajón).</summary>
	public static void Activar(Interfaz ui, ushort id, ushort cajon)
	{
		if (!ui.Raiz.Buscar(id, out var w)) return;
		w.Activar();
		if (cajon != 0) w.Vslot15c(cajon);
	}

	/// <summary>FUN_00479f01: fuera del editor y de la pantalla 0x10 (DAT_004d6678 &amp; 0x18): con el byte DAT_004d40ac en 0, abre la
	/// carpeta de opciones 0x11 en el cajón 0x29 y el mensaje 0xd6 con el texto 0x37f; si no, y sin canciones en la rocola
	/// (DAT_004d444c = 0), abre la carpeta MUSIC 0xba y el mensaje 0x106 con el texto 0x3ca. El mensaje (FUN_00475963) se oculta a los 10.</summary>
	public static void Bienvenida(Interfaz ui, byte pantalla, byte perfil40ac, int canciones)
	{
		if ((pantalla & 0x18) != 0) return;
		ushort id, texto;
		if (perfil40ac == 0)
		{
			Activar(ui, 0x11, 0x29);
			(id, texto) = (0xd6, 0x37f);
		}
		else
		{
			if (canciones != 0) return;
			Activar(ui, 0xba, 0);
			(id, texto) = (0x106, 0x3ca);
		}
		OkPanel.Mensaje(ui, id, System.Text.Encoding.Latin1.GetBytes(ui.Texto(texto)), 10, 0, 0, 0);
	}
}
