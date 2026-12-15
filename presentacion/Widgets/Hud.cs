namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Barra del sistema de la partida ("SysBarObj", vtable 0x4b399c): Panel id 0x2a de 0x18 de alto
/// bajo la vista (x = DAT_004d6708, y = DAT_004d66c4 + 1, ancho = DAT_004d66e0), negro con bordes gris y blanco, estado 0x100.</summary>
public sealed class SysBar : Panel
{
	// FUN_00479710: constructor de SysBar
	public SysBar(Interfaz ui, short x, short yVista, short ancho)
		: base(ui, 0x2a, x, (short)(yVista + 1), ancho, 0x18, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		Estado |= 0x100;
	}

	/// <summary>vslot 0x8 (FUN_00479755).</summary>
	public override string Nombre() { Traza(0x08); return "SysBarObj"; }

	/// <summary>vslot 0x18 (FUN_0047975b): el sprite 5851 del banco 4 cada 32 px desde X0 + 16 (ancho de pantalla / 32 veces), centrado
	/// en alto (0x34), y luego como Panel.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		short x = (short)(X0 + 0x10);
		short y = (short)CentroY();
		for (short n = (short)(Ui.AnchoPantalla / 0x20); n != 0; n--, x += 0x20)
			p.Sprite(5851, x, y, 6);
		DibujarFondo(p);
		DibujarHijos(p);
	}
}

/// <summary>Lo que el panel del reloj lee de la partida.</summary>
public interface IDatosReloj
{
	/// <summary>DAT_004c9136, DAT_004c9134, DAT_004c9132.</summary>
	(ushort Horas, ushort Minutos, ushort Segundos) Hora { get; }
	/// <summary>DAT_004c835c: el jugador local.</summary>
	byte Local { get; }
	/// <summary>DAT_004c8758 + 0x68·campamento + desplazamiento.</summary>
	int Registro(int campamento, int desplazamiento);
	/// <summary>DAT_004c9144.</summary>
	int Cuenta { get; }
	/// <summary>FUN_0047abd4: la celda bajo el ratón.</summary>
	(short X, short Y) CeldaRaton();
}

/// <summary>Panel del reloj de la partida ("ClockPanelObj", vtable 0x4b3af0 = la del SlidePanel con el destructor, FUN_004798c4,
/// FUN_00479b01 y la vslot 0x15c = ~FUN_004798ca de la licencia, que no se porta): baja desde arriba (id 0x88, 0x9e×0x35 en (5, −0x3c),
/// fondo del sprite 0xa1). Arriba el reloj; abajo las teclas modificadoras o, si no hay, la línea de estado del modo (+0x6c).</summary>
public sealed class ClockPanel : SlidePanel
{
	public int Temporizador = 100; // +0x60 (FUN_0047174e lo da de alta en la lista de temporizadores)
	public int Contador;           // +0x64
	public int Cuadros;            // +0x68: cuadros por segundo
	public byte Modo;              // +0x6c: 0 dificultad · 1 cuadros/s · 2 celda · 3/4 totales · 5/6 del local · 7 puesto · 8, 9 registros
	public byte Tope = 0x3c;       // +0x6d
	public IDatosReloj Datos;

	/// <summary>FUN_00479875. El destructor FUN_00479ea3 da de baja el temporizador +0x60, que nadie lee, y sigue como SlidePanel.</summary>
	public ClockPanel(Interfaz ui, IDatosReloj datos) : base(ui, 0x88, 5, -0x3c, 0x9e, 0x35, 0, 0x3c, 0xa1)
	{
		Datos = datos;
		ActivarWin();
	}

	/// <summary>vslot 0x8 (FUN_004798c4).</summary>
	public override string Nombre() { Traza(0x08); return "ClockPanelObj"; }

	/// <summary>vslot 0x15c (~FUN_004798ca): licencia; no se porta.</summary>
	public override void Vslot15c(int arg) { Traza(0x15c); }

	/// <summary>Los atajos de la línea de estado que lista la ayuda del juego (help.eng, «Keyboard shortcuts»): u mis unidades, U todas, b mis
	/// edificios, B todos, T mis territorios, R mi puesto, L el nivel de dificultad. Verdadero si la tecla es una de ellas.</summary>
	public bool Atajo(int tecla)
	{
		int modo = tecla switch { 'u' => 5, 'U' => 3, 'b' => 6, 'B' => 4, 't' or 'T' => 8, 'r' or 'R' => 7, 'l' or 'L' => 0, _ => -1 };
		if (modo < 0) return false;
		Modo = (byte)modo;
		return true;
	}

	/// <summary>vslot 0x18 (FUN_00479b01): como SlidePanel; el reloj «%02u:%02u:%02u» en (X0 + 0x19, Y0 + 4), fuente 5, blanco con
	/// sombra (o, en el modo 9 con cuenta, la cuenta en azul); abajo, en (X0 + 0x19, Y0 + 0x19) y fuente 7, «SHIFT CTRL ALT» en verde si
	/// hay modificadores o la línea de estado del modo con su color.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarDeslizante(p);
		Vslot15c(0);
		var d = Datos;
		uint color = Ui.Blanco;
		string estado = "";
		byte local = d.Local;
		int Reg(int off) => d.Registro(local, off);
		int Suma(int off) { int s = 0; for (int c = 0; c < 8; c++) s += d.Registro(c, off); return s; }
		bool cuenta = false;
		switch (Modo)
		{
			case 0:
			{
				int nivel = Reg(0);
				estado = $"{Ui.Texto(0x130)}: {Ui.Texto((ushort)(0x131 + nivel))}";
				color = Ui.ColoresDificultad[System.Math.Min((byte)nivel, (byte)7)];
				break;
			}
			case 1: estado = $"{(uint)Cuadros} frames/s"; color = Ui.Rojo; break;
			case 2: { var (x, y) = d.CeldaRaton(); estado = $"X:{x} Y:{y}"; break; }
			case 3: estado = $"{Ui.Texto(0x242)}: {Suma(0xc)}"; break;
			case 4: estado = $"{Ui.Texto(0x243)}: {Suma(0x10)}"; break;
			case 5: estado = $"{Ui.Texto(0x244)} {Ui.Texto(0x242)}: {Reg(0xc)}"; color = Ui.ColorJugador(local, 10); break;
			case 6: estado = $"{Ui.Texto(0x244)} {Ui.Texto(0x243)}: {Reg(0x10)}"; color = Ui.ColorJugador(local, 10); break;
			case 7: estado = $"{Ui.Texto(0x245)}: {Ui.Texto((ushort)(0x1b7 + Reg(4)))}"; color = Ui.Amarillo; break;
			case 8: estado = $"{Ui.Texto(0x247)}: {Reg(0x14)}"; color = Ui.Verde; break;
			case 9:
				estado = $"{Ui.Texto(0x248)}: {Reg(0x18)}";
				color = Reg(0x18) < 1 ? Ui.Rojo : Ui.Azul;
				if (d.Cuenta != 0)
				{
					p.TextoSombra((short)(X0 + 0x19), (short)(Y0 + 4), d.Cuenta.ToString(), Ui.Azul, 5, 5, Ui.Negro);
					cuenta = true;
				}
				break;
		}
		if (!cuenta)
		{
			var (h, m, s) = d.Hora;
			p.TextoSombra((short)(X0 + 0x19), (short)(Y0 + 4), $"{h:00}:{m:00}:{s:00}", Ui.Blanco, 5, 5, Ui.Negro);
		}
		ushort b = Ui.Teclado?.Banderas ?? 0;
		string teclas = "";
		if ((b & 3) != 0) teclas += "SHIFT";
		if ((b & 0xc) != 0) { if (teclas.Length != 0) teclas += " "; teclas += "CTRL"; }
		if ((b & 0x30) != 0) { if (teclas.Length != 0) teclas += " "; teclas += "ALT"; }
		if (teclas.Length != 0) p.TextoSombra((short)(X0 + 0x19), (short)(Y0 + 0x19), teclas, Ui.Verde, 5, 7, Ui.Negro);
		else p.TextoSombra((short)(X0 + 0x19), (short)(Y0 + 0x19), estado, color, 5, 7, Ui.Negro);
	}
}

/// <summary>Botón de zoom de la vista ("ZoomButtonObj", vtable 0x4af0e4): Win de 0x14×0xc en (x, 0xe9), cursor
/// 0x17; el 0x19 (lupa +, sprite 0xd6) baja DAT_004d3605 y el 0x1a (lupa −, 0xd7) lo sube (0–2). Su padre es el panel de zoom (paso 18), al que avisa por su vslot 0x15c.</summary>
public sealed class ZoomButton : Win
{
	/// <summary>La vslot 0x15c del padre (FUN_0045da60, panel de zoom del paso 18).</summary>
	public System.Action AlCambiar;

	// FUN_0045dbbd: constructor de ZoomButton
	public ZoomButton(Interfaz ui, ushort id, short x)
		: base(ui, id, x, 0xe9, 0x14, 0xc, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde) { }

	/// <summary>vslot 0x8 (FUN_0045dc08).</summary>
	public override string Nombre() { Traza(0x08); return "ZoomButtonObj"; }

	/// <summary>vslot 0x134 (FUN_0045dc0e): en el extremo de su dirección (0x19 en 0, 0x1a en 2) se oculta (0x94) y dice que sí; si no,
	/// se muestra.</summary>
	public bool AlExtremo()
	{
		Traza(0x134);
		if ((Id == 0x19 && Ui.Zoom == 0) || (Id == 0x1a && Ui.Zoom == 2)) { Ocultar(); return true; }
		Estado &= 0xffef;
		return false;
	}

	/// <summary>vslot 0x18 (FUN_0045dc41): fuera del extremo, el sprite 0xd6 (0x19) o 0xd7 centrado, un píxel abajo a la derecha hundido.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (AlExtremo()) return;
		short x = (short)((X1 + 1 + X0) / 2), y = (short)((Y1 + 1 + Y0) / 2);
		if ((Estado & 0x20) != 0) { x++; y++; }
		p.Sprite(Id == 0x19 ? 0xd6 : 0xd7, x, y, 6);
	}

	/// <summary>vslot 0xf4 (FUN_0045dcac): fuera del extremo cambia el zoom (pasado de 2 vuelve a 0), guarda la configuración y avisa.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		if (AlExtremo()) return;
		Ui.Zoom = (byte)(Id == 0x19 ? Ui.Zoom - 1 : Ui.Zoom + 1);
		if (Ui.Zoom > 2) Ui.Zoom = 0;
		Ui.GuardarConfiguracion?.Invoke();
		AlCambiar?.Invoke();
	}
}

/// <summary>Lista de mensajes de la partida ("MessageListObj", vtable 0x4abcf0): Panel id 0x23 sin estilo,
/// estado 8; el mensaje nuevo entra al principio y se dibujan de abajo hacia arriba hasta llenarla (los que no caben se destruyen).</summary>
public sealed class MessageList : Panel
{
	// FUN_00442ba9: constructor de MessageList
	public MessageList(Interfaz ui, short x, short y, short ancho, short alto)
		: base(ui, 0x23, x, y, ancho, alto, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		Estado |= 8;
	}

	/// <summary>vslot 0x8 (FUN_0044392e).</summary>
	public override string Nombre() { Traza(0x08); return "MessageListObj"; }

	/// <summary>vslot 0x134 (FUN_00442bea): el mensaje toma su ancho y queda en su borde inferior, y entra al principio de la lista.</summary>
	public override void Agregar(Win h)
	{
		Traza(0x134);
		h.Padre = this;
		h.X0 = X0; h.X1 = X1; h.Y0 = Y1; h.Y1 = Y1;
		Hijos.Cursor = Hijos.Inicio.Sig;
		Hijos.AltaAntes(h);
	}

	/// <summary>vslot 0x18 (FUN_00442c26): con mensajes, de abajo hacia arriba en renglones del alto de la fuente 1 más 2: el primero
	/// resaltado (y con la tecla espacio se pulsa: la vista va a su celda); el que ya no cabe arriba se destruye.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Hijos.Cuenta == 0) return;
		Ui.Fuentes.Elegir(1);
		short alto = (short)(Ui.Fuentes.Alto + 2);
		Hijos.Cursor = Hijos.Inicio.Sig;
		short y = (short)(Y1 - alto);
		((MessageObj)Hijos.Cursor.Valor).Colocar(p, y, alto, true);
		if (Ui.Tecla == 0x20) Hijos.Cursor.Valor.Accion();
		while (true)
		{
			if (Hijos.Cursor != Hijos.Fin) Hijos.Cursor = Hijos.Cursor.Sig;
			while (true)
			{
				if (Hijos.Cursor == Hijos.Fin) return;
				y -= alto;
				if (Y0 <= y) break;
				Hijos.Baja()?.Destruir();
			}
			((MessageObj)Hijos.Cursor.Valor).Colocar(p, y, alto, false);
		}
	}
}

/// <summary>Mensajes de la lista 0x23.</summary>
public static partial class Hud
{
	/// <summary>FUN_00443064: un mensaje sin aviso ni celda (la celda de DAT_004c2800, <paramref name="sinCelda"/>) con ese color.</summary>
	public static void AgregarMensaje(Interfaz ui, string texto, uint color, ushort sinCelda) => AgregarMensaje(ui, texto, color, sinCelda, sinCelda);

	/// <summary>FUN_00443003: un mensaje sin aviso con ese color y celda, a lo más 49 caracteres, al principio de la lista de mensajes
	/// 0x23 si está.</summary>
	public static void AgregarMensaje(Interfaz ui, string texto, uint color, ushort celda, ushort sinCelda)
	{
		if (texto != null && texto.Length > 49) texto = texto[..49];
		if (ui.BuscarId(0x23) is Panel lista)
			lista.Agregar(new MessageObj(ui, texto, 0, 0, 0, color, celda, sinCelda));
	}

	/// <summary>FUN_0044307c: el mensaje del texto <paramref name="id"/> sin celda (FUN_00442fbf: hasta el primer '$' o 49 caracteres).</summary>
	public static void AgregarMensaje(Interfaz ui, ushort id, uint color, ushort sinCelda) => AgregarMensaje(ui, TextoAviso(ui, id), color, sinCelda);

	/// <summary>FUN_00442fbf: el texto <paramref name="id"/> de la tabla hasta el primer '$' o 49 caracteres (lo que sigue al '$' es la voz).</summary>
	public static string TextoAviso(Interfaz ui, ushort id)
	{
		var t = ui.Texto(id) ?? "";
		int fin = t.IndexOf('$');
		if (fin < 0) fin = t.Length;
		return t[..System.Math.Min(fin, 49)];
	}
}

/// <summary>Mensaje de la partida ("MessageObj", vtable 0x4abe44, 0x84 B): Win id 0x24, cursor 0x17, ayuda
/// 0x54, con su texto (+0x40, hasta 49 caracteres), tres datos del aviso (+0x72/+0x74/+0x76), su color (+0x7c) y su celda (+0x80);
/// sin celda (la de DAT_004c2800) queda oculto y no lleva a ningún lado.</summary>
public sealed class MessageObj : Win
{
	public string Mensaje;           // +0x40
	public ushort Aviso, Dato1, Dato2; // +0x72, +0x74, +0x76
	public uint Color;               // +0x7c
	public ushort Celda;             // +0x80: x en el byte bajo, y en el alto

	// FUN_00442dcc: constructor de MessageObj
	public MessageObj(Interfaz ui, string texto, ushort aviso, ushort dato1, ushort dato2, uint color, ushort celda, ushort sinCelda)
		: base(ui, 0x24, 0, 0, 0, 0, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Mensaje = texto == null ? "" : texto.Length > 49 ? texto[..49] : texto;
		Aviso = aviso; Dato1 = dato1; Dato2 = dato2; Color = color; Celda = celda;
		Ayuda = 0x54;
		if (celda == sinCelda) Estado |= 0x10;
	}

	/// <summary>vslot 0x4 (FUN_00442e86).</summary>
	public override ushort Tamano() { Traza(0x04); return 0x84; }

	/// <summary>vslot 0x8 (FUN_00442e80).</summary>
	public override string Nombre() { Traza(0x08); return "MessageObj"; }

	/// <summary>vslot 0x134 (FUN_00442eab): ocupa el renglón (y, alto) y se escribe con contorno alineado a la derecha (0xe) en X1, en
	/// fuente 1 o, el primero o resaltado, fuente 6 (y su gris claro pasa a blanco).</summary>
	public void Colocar(IPintor p, short y, short alto, bool primero)
	{
		Traza(0x134);
		Y0 = y; Y1 = (short)(y - 1 + alto);
		uint color = Color;
		byte fuente = 1;
		if ((Estado & 4) != 0 || primero)
		{
			fuente = 6;
			if (color == Ui.GrisClaro) color = Ui.Blanco;
		}
		p.TextoBoton(X1, (short)(alto / 2 + y), Mensaje, color, 0xe, fuente);
	}

	/// <summary>vslot 0xf4 (FUN_00442e8b): con celda, la vista va a ella (~FUN_0047aeaf).</summary>
	public override void Accion()
	{
		Traza(0xf4);
		if ((Estado & 0x10) == 0) Ui.CentrarVista?.Invoke(Celda & 0xff, Celda >> 8);
	}
}

/// <summary>Lo que leen los paneles de recursos: la tabla de campamentos DAT_004c84b8 (0x54 bytes por campamento) y los registros
/// DAT_004c8758 (0x68 por campamento).</summary>
public interface IDatosSuministro
{
	/// <summary>DAT_004c835c: el jugador local.</summary>
	byte Local { get; }
	/// <summary>DAT_004c84b8 + 0x54·campamento + desplazamiento.</summary>
	uint Campamento(int campamento, int desplazamiento);
	/// <summary>DAT_004c8758 + 0x68·campamento + desplazamiento.</summary>
	int Registro(int campamento, int desplazamiento);
}

/// <summary>Panel de un recurso del HUD ("SupplyPanelObj", vtable 0x4b2418: un SlidePanel que baja desde arriba con su propio dibujo).
/// Lee por puntero, en cada cuadro, la cantidad (+0x64), el tope (+0x68) y la tendencia (+0x6c) del campamento que era local al crearse.</summary>
public sealed class SupplyPanel : SlidePanel
{
	public IDatosSuministro Datos;
	public byte Campamento;
	public int DespCantidad, DespTope, DespTendencia;

	public SupplyPanel(Interfaz ui, ushort id, short x, ushort fondo, IDatosSuministro datos, int cantidad, int tope, int tendencia)
		: base(ui, id, x, -0x12, 0x8b, 0x28, 0, 0x12, fondo)
	{
		Datos = datos; Campamento = datos.Local;
		DespCantidad = cantidad; DespTope = tope; DespTendencia = tendencia;
		ActivarWin();
	}

	/// <summary>FUN_00476140: los tres paneles (finanzas 0xcb, combustible 0xcc, metal 0xcd), repartidos a partir de x = 0xc0 en
	/// tercios del resto de la pantalla; cada id existente se marca antes y el panel nuevo se da de alta en la raíz.</summary>
	public static void Armar(Interfaz ui, IDatosSuministro datos)
	{
		short tercio = (short)((ui.AnchoPantalla - 0xc0) / 3);
		foreach (var (id, x, fondo, c, t, d) in new (ushort, short, ushort, int, int, int)[] {
			(0xcb, 0xc0, 0x9e, 0x2c, 0x2c, 0x3c),
			(0xcc, (short)(tercio + 0xc0), 0xa0, 0x34, 0x54, 0x64),
			(0xcd, (short)(tercio * 2 + 0xc0), 0x9f, 0x30, 0x40, 0x50) })
		{
			ui.MarcarId(id);
			var panel = new SupplyPanel(ui, id, x, fondo, datos, c, t, d);
			(ui.Raiz as Panel)?.Agregar(panel);
		}
	}

	/// <summary>vslot 0x8 (FUN_0047630a).</summary>
	public override string Nombre() { Traza(0x08); return "SupplyPanelObj"; }

	/// <summary>vslot 0x18 (FUN_00476310): avanza (0x154); en el centro, el panel 5823 (5824 con la intermitencia y menos de 5000) y su
	/// ícono; la cantidad en fuente 8 alineada 5 en (X0 + 0x37, Y0 + 1), roja bajo 10000 y verde desde 100000; el tope en blanco alineado
	/// 6 en (X0 + 0x65, Y0 + 9); la tendencia (±17) como barra de 3 px desde (X0 + 0x4e, Y0 + 0x12), verde hacia la derecha y roja hacia
	/// la izquierda.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Deslizar();
		short cy = (short)((Y1 + 1 + Y0) / 2), cx = (short)((X1 + 1 + X0) / 2);
		uint cantidad = Datos.Campamento(Campamento, DespCantidad);
		p.Sprite(Ui.Intermitencia && cantidad < 5000 ? 5824 : 5823, cx, cy, 6);
		p.Sprite(SpriteFondo, cx, cy, 6);
		uint color = cantidad < 10000 ? Ui.Rojo : cantidad < 100000 ? Ui.Blanco : Ui.Verde;
		p.Texto((short)(X0 + 0x37), (short)(Y0 + 1), ((int)cantidad).ToString(), 8, color, 5);
		p.Texto((short)(X0 + 0x65), (short)(Y0 + 9), Datos.Registro(Campamento, DespTope).ToString(), 8, Ui.Blanco, 6);
		int t = System.Math.Clamp(Datos.Registro(Campamento, DespTendencia), -0x11, 0x11);
		short x = (short)(X0 + 0x4e), y = (short)(Y0 + 0x12);
		if (t > 0) p.Rectangulo(x, y, x + t, y + 3, Ui.Verde);
		else p.Rectangulo(x + t, y, x, y + 3, Ui.Rojo);
	}
}
