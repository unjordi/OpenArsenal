using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Monitor de un jugador en la sala (vtable 0x4acb14): panel 0x98 de 0x8c × 0x8c (estilo 0x400) en la rejilla de
/// 4 × 2 (x = (i % 4)·0x99 + 7, y = (i / 4)·0x93 + 0x1a); guarda su número (+0x60) y un sorteo de 4 (+0x61, FUN_00471bd9). El exe lo
/// anota en DAT_004d3320[i].</summary>
public sealed class Monitor : Panel
{
	public readonly byte Jugador;   // +0x60
	public byte Sorteo;             // +0x61: cuadro de la estática (sorteo de 4 al crearse)
	public readonly UsuarioSala[] Usuarios = new UsuarioSala[4];   // +0x50…+0x5c

	/// <summary>FUN_0044bd34: desmarca (bit 1 de +8) a sus usuarios y marca y devuelve el de mayor prioridad (+0x11; el primero si empatan);
	/// null si no tiene.</summary>
	public UsuarioSala Elegir()
	{
		UsuarioSala e = null;
		foreach (var u in Usuarios)
			if (u != null)
			{
				u.Banderas &= 0xfe;
				if (e == null || e.Prioridad < u.Prioridad)
					e = u;
			}

		if (e != null)
			e.Banderas |= 1;
		return e;
	}

	/// <summary>Lo que el monitor lee del registro de su campamento: comandante (DAT_004c84bc + i·0x54, 0x28…0x39), presente
	/// (DAT_004c84b8 + i·0x54) y nombre (DAT_004c83b8 + i·0x20).</summary>
	public System.Func<byte> Comandante, Presente;
	public System.Func<string> NombreJugador;

	/// <summary>FUN_0045ce30 (jugador, índice de comandante 0…0x11; Logica.Campamento.Comandantes) y el aviso a la red ~FUN_0044bf05 (0.4).</summary>
	public System.Action<byte, byte> AplicarComandante;
	public System.Action AvisarRed;

	/// <summary>vslot 0xbc (FUN_0044b48d): comandante &lt; 0x29.</summary>
	public override bool EnMinimo() { Traza(0xbc); return Comandante() < 0x29; }

	/// <summary>vslot 0xc0 (FUN_0044b4a0): comandante &gt; 0x38.</summary>
	public override bool EnMaximo() { Traza(0xc0); return Comandante() > 0x38; }

	/// <summary>vslot 0xc4 (FUN_0044b476): el comandante siguiente.</summary>
	public override void Aumentar() { Traza(0xc4); PonerComandante((short)(Comandante() + 1)); }

	/// <summary>vslot 0xc8 (FUN_0044b45f): el anterior.</summary>
	public override void Disminuir() { Traza(0xc8); PonerComandante((short)(Comandante() - 1)); }

	/// <summary>FUN_0044bf57: da la vuelta fuera de 0x28…0x39 y aplica el comandante n − 0x28 a su jugador; luego avisa a la red.</summary>
	public void PonerComandante(short n)
	{
		var c = n < 0x28 ? (byte)0x39 : n > 0x39 ? (byte)0x28 : (byte)n;
		AplicarComandante?.Invoke(Jugador, (byte)(c - 0x28));
		AvisarRed?.Invoke();
	}

	/// <summary>FUN_0044bc5b: sin jugador presente, el sprite 0x16 en el centro (modo 6); con él, su nombre en blanco con sombra negra, modo
	/// 0xf, fuente 6, 0x4f arriba del centro en la fila de arriba (jugadores 0–3) o 0x4e abajo en la de abajo.</summary>
	public void DibujarNombre(IPintor p)
	{
		int cx = (X1 + 1 + X0) / 2, cy = (Y1 + 1 + Y0) / 2;
		if (Presente() == 0)
			p.Sprite(0x16, (short)cx, (short)cy, 6);
		else
			p.TextoSombra(cx, cy + (Jugador < 4 ? -0x4f : 0x4e), NombreJugador(), Ui.Blanco, 0xf, 6, Ui.Negro);
	}

	/// <summary>Lo que el retrato lee de la partida: animar (DAT_004d4b6c), DAT_004d4b5d, DAT_004d4b5e, el id del usuario local
	/// (DAT_004d3430), jugar con rangos (DAT_004c835a &amp; 0x80) y el color DAT_004d367c.</summary>
	public System.Func<bool> Animar = () => false, B5d = () => false, B5e = () => false, Rangos = () => false;
	public System.Func<uint> IdLocal = () => 0;
	public uint Color367c;

	/// <summary>vslot 0x18 (FUN_0044b4e5), lo que corre sin red: avanza la estática (0–3) si se anima; sin usuario elegido, el sprite
	/// 0x22 + cuadro en el centro; con él, su cara escalada al 0x44 % (retratos, +0xb) en el centro + 4 con su color como modo, su marco
	/// (cuadro 8 + +0xc), sus avisos (+8: 8 = cuadro 7 y, con DAT_004d4b5d, los textos 0x375/0x376; 0x10 = texto 0x3b8; con DAT_004d4b5e
	/// y FUN_0044bc39, el 0x3bc), arriba «tú» (0x5c, verde) si es el local o 0x240 (rojo) con +8 &amp; 4, su rango con rangos, su nombre y
	/// abajo el nivel de la CPU (texto 0x152 + nivel; rojo, +0x367c &gt; 2, amarillo &gt; 4, verde &gt; 7) o «v» + versión. Con más de un usuario
	/// (~FUN_0044b4e5, solo en red) y con +8 &amp; 0x20 (~FUN_0044bbe8, ping) es de la 0.4. Termina como panel (FUN_0047c28a).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int cx = X0 + (X1 - X0 + 1) / 2, cy = Y0 + (Y1 - Y0 + 1) / 2;
		if (Animar() && ++Sorteo > 3)
			Sorteo = 0;
		var e = Elegir();
		if (e == null)
			p.Sprite(0x22 + Sorteo, (short)cx, (short)cy, 6);
		else
			p.SpriteEscalado(1, e.Cara, (short)cx, (short)(cy + 4), 0x44, e.Color);
		if (Cuenta() > 1 || e == null)
		{
			DibujarFondo(p);   // FUN_0047c28a
			DibujarHijos(p);
			return;
		}

		p.SpriteEscalado(1, 8 + e.Marco, (short)cx, (short)(cy + 4), 0x44, 6);
		var f = e.Banderas;
		if ((f & 8) != 0)
		{
			p.SpriteEscalado(1, 7, (short)cx, (short)(cy + 4), 0x44, 6);
			if (B5d())
			{
				p.TextoBoton(cx, cy - 6, Ui.Texto(0x375), Ui.Rojo, 7, 7);
				p.TextoBoton(cx, cy + 6, Ui.Texto(0x376), Ui.Rojo, 7, 7);
			}
		}
		else if ((f & 0x10) != 0)
			p.TextoBoton(cx, cy, Ui.Texto(0x3b8), Ui.Rojo, 7, 7);
		else if (B5e() && e.U30 != 0 && e.U24 != 0 && (e.U24 > 0x1e0 || e.U30 < 0x19))   // FUN_0044bc39
			p.TextoBoton(cx, cy, Ui.Texto(0x3bc), Ui.Rojo, 7, 7);
		if ((f & 0x20) == 0)
		{
			if ((f & 4) != 0)
				p.TextoBoton(cx, Y0 + 5, Ui.Texto(0x240), Ui.Rojo, 7, 6);
			else if (e.Id == IdLocal())
				p.TextoBoton(cx, Y0 + 5, Ui.Texto(0x5c), Ui.Verde, 7, 6);
		}

		if (Rangos())
			p.TextoBoton(cx, Y1 - 0x16, e.Prioridad < 0x12 ? Ui.Texto((ushort)(0x140 + e.Prioridad)) : e.Prioridad < 0x15
				? Ui.Texto((ushort)(0x3de + e.Prioridad)) : "???rank???", Ui.Blanco, 0xb, 9);   // FUN_0045d8b1
		p.TextoBoton(cx, Y1 - 0xb, e.Nombre, Ui.Blanco, 0xb, 7);
		if (e.Id == 0)
		{
			var b = e.Nivel;
			var c = b <= 2 ? Ui.Rojo : b <= 4 ? Color367c : b <= 7 ? Ui.Amarillo : Ui.Verde;
			p.TextoBoton(cx, (ushort)(Y1 - 1), Ui.Texto((ushort)(0x152 + b)), c, 0xb, 9);
		}
		else
			p.TextoBoton(cx, Y1 - 1, "v" + e.Version, (f & 0x10) == 0 ? Ui.Verde : Ui.Rojo, 0xb, 9);
		// del usuario humano, sus fps (+0x30, ~FUN_0044ba54), su resolución (+0x24, ~FUN_0044baf2) y sus mensajes (+0x6c, ~FUN_0044bb96)
		// son datos del usuario de red: 0.4
		DibujarFondo(p);   // FUN_0047c28a
		DibujarHijos(p);
	}

	/// <summary>FUN_0044bd1e: cuántos usuarios tiene (char).</summary>
	public byte Cuenta() => (byte)System.Array.FindAll(Usuarios, u => u != null).Length;

	// FUN_0044b3b3: constructor de Monitor
	public Monitor(Interfaz ui, byte jugador, System.Func<int, int> azar)
		: base(ui, 0x98, (short)(jugador % 4 * 0x99 + 7), (short)(jugador / 4 * 0x93 + 0x1a), 0x8c, 0x8c, 0x400, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		Jugador = jugador;
		Sorteo = (byte)azar(4);
	}
}

/// <summary>Lo que la sala lee de un usuario de un monitor: banderas (+8; bit 1 = elegido), color (+0xa) y prioridad (+0x11).</summary>
public sealed class UsuarioSala
{
	public byte Banderas, Color, Prioridad;   // +8, +0xa, +0x11 (también su rango)
	public byte Cara, Marco, Nivel;            // +0xb (su nación al empezar), +0xc (comandante), +0x12 (nivel de la CPU; ideología al empezar)
	public byte Monitor;                       // +9: su monitor (el campamento al empezar)
	public byte BaseNombres, Altruismo, Cautela, Lealtad, Umbral;   // +0xd, +0xe, +0xf, +0x10, +0x13
	public uint Id, U24, U30;                  // +0x1c (0 = CPU), +0x24, +0x30
	public string Nombre = "", Version = "";   // +0x3d, +0x58
}

/// <summary>Botón de color de la sala (vtable 0x4ad178): Button 0x9b con su color (+0x40) y el sprite 0x17.</summary>
public sealed class BotonColor : Button
{
	/// <summary>El monitor del jugador local (DAT_004d3320[DAT_004d3429]).</summary>
	public System.Func<Monitor> MonitorLocal;

	// FUN_0044cb65: constructor de BotonColor
	public BotonColor(Interfaz ui, byte color)
		: base(ui, 0x9b, (short)(color * 0x1e), 0, 0x1a, 0x1a, null, 0, 0, 0x17, 6, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco,
			ui.Verde) => Texto = color;

	/// <summary>vslot 0x18 (FUN_0044cbd3): si es el color del usuario elegido del monitor local (FUN_0044bd34), el sprite siguiente en el
	/// centro con modo = su color; si no, su sprite con ese modo y, solo si está oculto, encima el sprite 0x15 con modo 6.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		var e = MonitorLocal?.Invoke()?.Elegir();
		var elegido = e == null ? 0xff : e.Color;
		int cx = (X1 + 1 + X0) / 2, cy = (Y1 + 1 + Y0) / 2;
		if (Texto == elegido)
		{
			p.Sprite(Sprite + 1, (short)cx, (short)cy, (byte)Texto);
			return;
		}

		p.Sprite(Sprite, (short)cx, (short)cy, (byte)Texto);
		if ((Estado & 0x10) != 0)
			p.Sprite(0x15, (short)cx, (short)cy, 6);
	}
}

/// <summary>Botón de IA de la sala (vtable 0x4ad2ac): Button 0x9c oculto, estilo 2, sprite 0x19, con su número (+0x40) en la
/// rejilla 4 × 2 de 0x2c × 0x1c.</summary>
public sealed class BotonIa : Button
{
	// FUN_0044cc80: constructor de BotonIa
	public BotonIa(Interfaz ui, byte n)
		: base(ui, 0x9c, (short)(n % 4 * 0x2c), (short)(n / 4 * 0x1c), 0x27, 0x19, null, 0, 2, 0x19, 6, 0, false, ui.Negro, ui.Gris, ui.Blanco,
			ui.Negro, ui.Blanco, ui.Verde)
	{
		Texto = n;
		Estado |= 0x10;
	}

	/// <summary>vslot 0x18 (FUN_0044ccfc): su sprite en el centro (modo 6), o el siguiente si está hundido (estado 0x20); visible, su número
	/// («%i») en blanco con sombra negra, modo 0xf, fuente 3, en el centro (+0, +1; hundido −1, −2); oculto, la marca 0x15 en modo 6.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int cx = (X1 + 1 + X0) / 2, cy = (Y1 + 1 + Y0) / 2;
		var hundido = (Estado & 0x20) != 0;
		p.Sprite(hundido ? Sprite + 1 : Sprite, (short)cx, (short)cy, 6);
		if ((Estado & 0x10) == 0)
			p.TextoSombra(cx + (hundido ? -1 : 0), cy + (hundido ? -2 : 1), Texto.ToString(), Ui.Blanco, 0xf, 3, Ui.Negro);
		else
			p.Sprite(0x15, (short)cx, (short)cy, 6);
	}
}

/// <summary>Botón de texto de la sala ("WrapBtn", vtable 0x4ad3e0, FUN_0044cdd7): Button con los colores rojos (bordes DAT_004d39a0 y
/// DAT_004d3684, fondo alterno DAT_004d367c) cuyo texto de la tabla se parte en líneas con su fuente (FUN_0041df01, hasta 99 caracteres,
/// +0x4a) sin pasar de su ancho ni de su alto; +0x48 = el alto que usa. Sin fuentes cargadas no se parte.</summary>
public sealed class BotonTexto : Button
{
	public short AltoTexto;      // +0x48
	public byte[] Lineas = { 0 };   // +0x4a

	public BotonTexto(Interfaz ui, ushort id, short x, short y, short ancho, short alto, System.Action<Button> accion, ushort texto,
		ushort estilo, ushort sprite, byte fuente, ushort ayuda, bool hundido, uint color367c)
		: base(ui, id, x, y, ancho, alto, accion, 0, estilo, sprite, fuente, ayuda, hundido, ui.Negro, ui.RojoClaro, ui.RojoOscuro, color367c,
			ui.Blanco, ui.Verde)
	{
		AltoTexto = alto;
		if (ui.Fuentes == null)
			return;
		Lineas = new byte[99];
		ui.Fuentes.Cortar(System.Text.Encoding.Latin1.GetBytes(ui.Texto(texto) + "\0"), Lineas, ref ancho, ref AltoTexto, fuente, 99);
	}

	/// <summary>vslot 0x18 (FUN_0044ce68): como botón (FUN_0047bc9c) y luego las líneas en blanco con sombra negra, modo 7, en su fuente,
	/// centradas en x y con y = (y1 − alto + 1 + y0) / 2.</summary>
	public override void Dibujar(IPintor p)
	{
		base.Dibujar(p);
		var fin = System.Array.IndexOf(Lineas, (byte)0);
		p.TextoSombra(CentroX(), (Y1 - AltoTexto + 1 + Y0) / 2, System.Text.Encoding.Latin1.GetString(Lineas, 0, fin < 0 ? Lineas.Length : fin),
			Ui.Blanco, 7, Fuente, Ui.Negro);
	}
}

/// <summary>La sala de partida ("VideoRack", vtable 0x4ad01c): panel deslizante 0x99 en (0xe, 0x1e6) de 0x265 × 0x1dc que
/// sube −0x1e4, con los 8 monitores, el fondo SprWin 0x84 (sprite 0x13), el panel 0x48 de los 8 botones de color (0x9b: x = i·0x1e,
/// 0x1a × 0x1a, sprite 0x17, +0x40 = i), y si el jugador local es el anfitrión (DAT_004d342c == DAT_004d3430) el panel 0x9d con los 8
/// botones de IA (0x9c, rejilla 4 × 2 de 0x2c × 0x1c, 0x27 × 0x19, estilo 2, sprite 0x19, ocultos) y los botones de texto 0x9f y 0x10f
/// (WrapBtn, FUN_0044cdd7: textos 0x296 y 999; el reparto del texto en líneas, FUN_0041df01, queda fuera). Luego el minimapa 0x1e
/// (<see cref="MiniMapaSala"/>) y la palanca 0xa3 (LeverPanel) con sus botones START 0x26 (oculto) y EXIT 0x27 (LeverBtn).</summary>
public sealed class VideoRack : SlidePanel
{
	public readonly Monitor[] Monitores = new Monitor[8];
	public readonly bool Anfitrion;
	public readonly LeverPanel Palanca;
	public readonly MiniMapaSala Minimapa;
	/// <summary>Las funciones de los botones de la palanca: START (0x26, oculto al crearse; ~FUN_0044e074) y EXIT (0x27; ~FUN_0044df4f).</summary>
	public System.Action Empezar, Salir;

	/// <summary>DAT_004d3428 &amp; 8 (~FUN_0044b326): se escriben los nombres de los jugadores.</summary>
	public System.Func<bool> ConNombres = () => false;

	/// <summary>vslot 0x18 (FUN_0044ceb0): como panel deslizante (FUN_0047c82b) y luego <see cref="DibujarPropio"/>.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarDeslizante(p);
		DibujarPropio(p);
	}

	/// <summary>Lo propio de FUN_0044ceb0: al anfitrión, el texto 0x295 en blanco con sombra negra, modo 7, fuente 7, en (x0 + 0x180,
	/// y0 + 0x185); con nombres, el de cada monitor (FUN_0044bc5b).</summary>
	public void DibujarPropio(IPintor p)
	{
		if (Anfitrion)
			p.TextoSombra(X0 + 0x180, Y0 + 0x185, Ui.Texto(0x295), Ui.Blanco, 7, 7, Ui.Negro);
		if (ConNombres())
			foreach (var m in Monitores)
				m.DibujarNombre(p);
	}

	/// <summary>Constructor de la sala: FUN_0044c848.</summary>
	public VideoRack(Interfaz ui, bool anfitrion, bool conRangos, uint colorWrap, System.Func<int, int> azar)
		: base(ui, 0x99, 0xe, 0x1e6, 0x265, 0x1dc, 0, -0x1e4, 0)
	{
		Anfitrion = anfitrion;
		for (byte i = 0; i < 8; i++)
			Agregar(Monitores[i] = new Monitor(ui, i, azar));
		Agregar(new SprWin(ui, 0x84, 0, 0, 0x265, 0x1dc, 0x13));
		var colores = new Panel(ui, 0x48, 0xdc, 0x155, 0xec, 0x1a, 0, ui.Negro, ui.Gris, ui.Blanco, 6);
		colores.Estado |= 8;
		Agregar(colores);
		for (byte i = 0; i < 8; i++)
			colores.Agregar(new BotonColor(ui, i));
		if (anfitrion)
		{
			var ia = new Panel(ui, 0x9d, 299, 0x197, 0xab, 0x34, 0, ui.Negro, ui.Gris, ui.Blanco, 6);
			Agregar(ia);
			for (byte i = 0; i < 8; i++)
			{
				ia.Agregar(new BotonIa(ui, i));
			}

			Agregar(Wrap(0x9f, 0xc3, 0x17f, 0x296, 6, conRangos, colorWrap));
			Agregar(Wrap(0x10f, 0xc3, 0x1a9, 999, 4, false, colorWrap));
		}

		Agregar(Minimapa = new MiniMapaSala(ui));
		Palanca = new LeverPanel(ui, 0xa3, 0x1ea, 0x151, 0x4e, 0x82, 0x1e);
		Agregar(Palanca);
		Palanca.Agregar(new LeverBtn(ui, 0x26, 0, 0, 0x4e, 0x41, 0xe, 0x1b, 0x28, 0xe, b => Empezar?.Invoke(), false));
		Palanca.Agregar(new LeverBtn(ui, 0x27, 0, 0x41, 0x4e, 0x41, 0xf, 0x21, 0x28, 0x36, b => Salir?.Invoke(), true));
	}

	// FUN_0044cdd7: botón con los colores rojos de la sala (DAT_004d367c = colorWrap) y el texto de la tabla repartido en líneas
	Button Wrap(ushort id, short x, short y, ushort texto, ushort estilo, bool hundido, uint colorWrap) =>
		new BotonTexto(Ui, id, x, y, 0x50, 0x28, null, texto, estilo, 0x11c, 9, 0, hundido, colorWrap);

}

/// <summary>Minimapa de la sala ("MiniMapObj", vtable 0x4acee8): Win 0x1e en (0x34, 0x156) de 0x80 × 0x80, estilo 0x400, con
/// la vista previa del mapa (+0x40, su tamaño +0x44/+0x46) y la posición de cada campamento (+0x48: x, y por jugador).</summary>
public sealed class MiniMapaSala : Win
{
	public bool HayVista;                      // +0x40 no nulo
	public short AnchoVista, AltoVista;        // +0x44, +0x46
	public readonly byte[] Posiciones = new byte[16];   // +0x48
	/// <summary>FUN_0044b326 (DAT_004d3428 &amp; 8): hay mapa elegido; FUN_0044b314 (DAT_004d342c == DAT_004d3430): el local es el
	/// anfitrión; DAT_004d3428 &amp; 4; DAT_004d4b5e.</summary>
	public System.Func<bool> HayMapa = () => false, Anfitrion = () => false, Bloqueado = () => false, B5e = () => false;
	/// <summary>Del campamento i: presente (DAT_004c84b8 + i·0x54), nombre (DAT_004c83b8 + i·0x20) y el usuario elegido de su monitor
	/// (FUN_0044bd34 sobre DAT_004d3320[i]; null si no tiene).</summary>
	public System.Func<int, bool> Presente = _ => false;
	public System.Func<int, string> Nombre_ = _ => "";
	public System.Func<int, UsuarioSala> Elegido = _ => null;
	/// <summary>FUN_0042096a: la vista previa en (x, y) con su tamaño.</summary>
	public IFondoMenu Vista;
	/// <summary>~FUN_0044edab: la elección de mapa del anfitrión.</summary>
	public System.Action ElegirMapa;

	/// <summary>Constructor del minimapa: FUN_0044c475.</summary>
	public MiniMapaSala(Interfaz ui)
		: base(ui, 0x1e, 0x34, 0x156, 0x80, 0x80, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde) { }

	/// <summary>vslot 0x8 (FUN_0044c4c1).</summary>
	public override string Nombre() { Traza(0x08); return "MiniMapObj"; }

	bool PuedeElegir() => Anfitrion() && !Bloqueado();

	/// <summary>vslot 0x88 (FUN_0044c4c7): cursor 0x17 si el anfitrión puede elegir el mapa, si no 0x18.</summary>
	public override void CursorPorEstilo() { Traza(0x88); Ui.Raton.PonerCursor(PuedeElegir() ? (byte)0x17 : (byte)0x18); }

	/// <summary>vslot 0xf4 (FUN_0044c4e6): el anfitrión que puede elegir abre la elección de mapa.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		if (PuedeElegir())
			ElegirMapa?.Invoke();
	}

	/// <summary>vslot 0x18 (FUN_0044c52b): el cuadro en negro; sin mapa, al anfitrión con DAT_004d4b5e el texto 0x372 en blanco, modo 0xf,
	/// fuente 7, al centro. Con mapa, la vista previa centrada en el cuadro de 0x80 y, por cada campamento presente, en su posición (la
	/// mitad de +0x48) un marco blanco de 5 × 5, su nombre 5 px arriba (blanco, modo 0xf, fuente 1) y, si su monitor tiene usuario
	/// elegido, el sprite 0x14 con el color de ese usuario como modo.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		p.Rectangulo(X0, Y0, X1, Y1, Ui.Negro);
		if (!HayMapa())
		{
			if (Anfitrion() && B5e())
				p.TextoBoton((X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, Ui.Texto(0x372), Ui.Blanco, 0xf, 7);
			return;
		}
		var x0 = (short)((0x80 - AnchoVista) / 2 + X0);
		var y0 = (short)((0x80 - AltoVista) / 2 + Y0);
		if (HayVista)
			Vista?.Imagen(x0, y0, AnchoVista, AltoVista);
		for (var i = 0; i < 8; i++)
		{
			if (!Presente(i))
				continue;
			var x = (short)((Posiciones[2 * i] >> 1) + x0);
			var y = (short)((Posiciones[2 * i + 1] >> 1) + y0);
			Recuadro(p, x - 2, y - 2, x + 2, y + 2, Ui.Blanco);
			p.TextoBoton(x, y - 5, Nombre_(i), Ui.Blanco, 0xf, 1);
			var e = Elegido(i);
			if (e != null)
				p.Sprite(0x14, x, y, e.Color);
		}
	}
}
