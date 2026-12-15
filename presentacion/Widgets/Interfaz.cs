using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>El estado global de la interfaz del exe y su gestor de entrada (FUN_0047d998), con los temporizadores que la mueven.
/// Un cuadro de la interfaz es <see cref="Cuadro"/>: temporizadores (FUN_004715e3) → gestor → lectura del ratón (FUN_00446a8b),
/// en el orden del bucle el bucle principal del exe.</summary>
public sealed class Interfaz
{
	public struct Rect { public int X0, Y0, X1, Y1; }

	public readonly Raton Raton = new();
	public System.Action Manejador;   // PTR_FUN_004b7a78: lo que corre cada cuadro de la pantalla
	/// <summary>El fundido en curso (FUN_0045aa7a), el que tiene su temporizador DAT_004d398c en la lista; lo baja quien corre la lista.</summary>
	public Vista.Fundido Fundido;
	/// <summary>El color (0xRRGGBB) de un índice de la paleta vigente, para los colores que el exe pasa como índice (el aviso «pulsa una
	/// tecla»); sin ella el valor va tal cual.</summary>
	public System.Func<int, uint> Paleta;

	/// <summary>La paleta de un .pcx (sus 768 bytes finales, RGB de 8 bits) como color 0xRRGGBB de cada índice: la que tiene puesta el exe en
	/// 256 colores (menupal en los menús, gamepal en la partida).</summary>
	public static System.Func<int, uint> PaletaDePcx(byte[] pcx)
	{
		int o = pcx.Length - 768;
		return i => (uint)(pcx[o + 3 * (i & 0xff)] << 16 | pcx[o + 3 * (i & 0xff) + 1] << 8 | pcx[o + 3 * (i & 0xff) + 2]);
	}
	public Transicion Transicion;      // la transición pendiente (FUN_0043f615)
	public Win Raiz;        // DAT_004d6764: el panel de la pantalla
	public Win Modal;       // DAT_004d6754: si hay, el toque se busca desde él
	public Win Bajo;        // DAT_004d6758: el widget bajo el ratón
	public Win Capturado;   // DAT_004d675c: el que recibió el botón
	public Win Foco;        // DAT_004d6760: foco del teclado
	/// <summary>NOTA DEL REMAKE (decisión del proyecto): los paneles, cilindros y listas que se deslizan llevan su propio pulso, más rápido que el
	/// de 25 por segundo del exe; sin él, <see cref="Animar"/>.</summary>
	public bool? PulsoPaneles;
	public bool AnimarPaneles => PulsoPaneles ?? Animar;
	public bool Animar = true; // DAT_004d4b6c: este cuadro toca animar (lo pone el reloj de FUN_004715e3)
	public ushort Tecla = 0x100; // DAT_004bb36c: la tecla del cuadro (0x100 = ninguna; quien la usa la consume)
	public short CaracteresDocumento = 0x7fff; // DAT_004c43b8: caracteres ya escritos del documento abierto (0x7fff = todo a la vista)
	public int EsperaDocumento;       // DAT_004d4298: la pausa de la máquina de escribir (0x28 al llegar a una marca {pause})
	public uint Ayuda;      // DAT_004d6750: espera para la ayuda (temporizador)
	public uint Repeticion; // DAT_004d674c: espera de la repetición (temporizador)
	public ushort TextoAyuda; // DAT_004cadf8 (≠ 0 = hay texto de ayuda visible; FUN_004469c9 lo borra)
	public string AyudaCortada = "";       // DAT_004cadf8: el texto de ayuda ya partido en líneas
	public short AnchoAyuda, AltoAyuda;    // DAT_004cae76/78: tamaño del recuadro de ayuda
	/// <summary>Encabezado de un cuadro del banco del ratón (DAT_004cadf4): ancho, alto y desplazamiento del punto caliente.</summary>
	public System.Func<int, (short Ancho, short Alto, short Dx, short Dy)> CuadroRaton;
	/// <summary>Las medidas de un sprite del banco 4 (DAT_004d475c: u16 ancho, u16 alto al frente del cuadro).</summary>
	public System.Func<int, (short Ancho, short Alto)> Tam4;
	public Rect Recorte = new() { X0 = 0, Y0 = 0, X1 = 639, Y1 = 479 }; // DAT_004c919c…DAT_004c91a8
	/// <summary>NOTA DEL REMAKE: el exe compara el ratón con los widgets sin signo (su ratón no sale de 0…639); en los menús del remake el ratón y los cilindros
	/// salen del panel del exe a coordenadas negativas (ventana más ancha) y la comparación es con signo (Win.RatonDentro).</summary>
	public bool RatonConSigno;
	public readonly ListaExe<Show>[] Capas = new ListaExe<Show>[16]; // DAT_004d42a0: listas con cursor, 0x10 B c/u
	// colores globales de la interfaz (los siembra SembrarColores = FUN_0045a7cf, en 0xRRGGBB por omisión)
	public Fuentes Fuentes; // las fuentes y el estado del texto (DAT_004c910a…, DAT_004d4b5e)
	public short AnchoPantalla = 640, AltoPantalla = 480; // DAT_004c9194, DAT_004c9198
	public Teclado Teclado; // el teclado del exe (sus banderas de modificadores las lee el reloj)
	public uint Amarillo = 0xffff40; // DAT_004d3990
	public uint Azul = 0x4098ff;     // DAT_004d3cb8
	public uint GrisOscuro = 0x505050; // DAT_004d3cb0
	public uint Rotulos = 0xeccfa1;    // DAT_004d39a4 (FUN_0045a74d(0xec, 0xcf, 0xa1)): rótulos de la ficha de la carrera
	public uint Crema = 0xffe48c;    // DAT_004d3cbc
	public byte Zoom;                // DAT_004d3605: zoom de la vista (0–2)
	/// <summary>~FUN_0047aeaf: centra la vista en la celda (x, y); quien aloja la vista la pasa a píxeles (· 24, FUN_0047a74f).</summary>
	public System.Action<int, int> CentrarVista;
	/// <summary>~FUN_004599ac: guarda la configuración (arsenal2.cfg).</summary>
	public System.Action GuardarConfiguracion;
	public byte IdiomaActual;         // DAT_004d3600
	/// <summary>Al elegir otra lengua en el menú (FUN_004425ac: FUN_004593be la carga; del Motor, motor/Infra/Idioma.cs).</summary>
	public System.Action<byte> ElegirIdioma;
	/// <summary>DAT_004d3fe8…DAT_004d4004: color por nivel de dificultad (FUN_0045a7ba, hasta 7).</summary>
	public uint[] ColoresDificultad = { 0xfcec90, 0xfce074, 0xfcd054, 0xfcb434, 0xfc9818, 0xf87000, 0xe05400, 0x00a7ff };
	/// <summary>FUN_0046bb72: color del jugador con su tono (depende de la paleta del jugador).</summary>
	public System.Func<byte, int, uint> ColorJugador;
	public bool Intermitencia; // DAT_004d4b5d: cambia cada 10 cuadros (FUN_004715e3)
	public bool Intermitencia5e; // DAT_004d4b5e: la otra marca de intermitencia (la bombilla del asesor)
	public bool TickParpadeo; // DAT_004d4b5f: el parpadeo cambió de fase este cuadro (FUN_004715e3)
	public System.Action Redibujar; // FUN_004690b8: dibuja las capas (orden de dibujo, paso 13)
	public uint Negro = 0x000000;   // DAT_004d3cc0
	public uint Gris = 0x808080;    // DAT_004d400c
	public uint Blanco = 0xffffff;  // DAT_004d3988
	public uint Verde = 0x00ff00;   // DAT_004d39ac
	public uint GrisClaro = 0xc4c4c4; // DAT_004d399c
	public uint RojoClaro = 0xff5050;  // DAT_004d39a0
	public uint RojoOscuro = 0x300000; // DAT_004d3684
	public uint Granate = 0x800000;    // DAT_004d3998
	public uint Rojo = 0xff0000;       // DAT_004d3fc8
	public uint GrisNegro = 0x202020;  // DAT_004d3fc4
	public uint Naranja = 0xff9818;    // DAT_004d367c
	public uint Violeta = 0xa85c94;    // DAT_004d3994
	public uint Oliva = 0x808000;      // DAT_004d4008
	public uint VerdeOscuro = 0x008020; // DAT_004d3680
	public uint Marron = 0x804000;     // DAT_004d39a8
	public uint AzulPuro = 0x0000ff;   // DAT_004d3cb4

	/// <summary>FUN_0045a7cf: los colores globales de la interfaz con <paramref name="formato"/>(r, g, b) = FUN_0045a74d (el formato de la
	/// pantalla; por omisión 0xRRGGBB), el arcoíris de las fichas (DAT_004d3fcc…DAT_004d3fe0 = rojo, naranja, amarillo, verde, azul y
	/// violeta) en <see cref="Fuentes"/> y los de dificultad (DAT_004d3fe8…DAT_004d4004).</summary>
	public void SembrarColores(System.Func<byte, byte, byte, uint> formato = null)
	{
		formato ??= (r, g, b) => (uint)(r << 16 | g << 8 | b);
		Negro = formato(0, 0, 0); GrisNegro = formato(0x20, 0x20, 0x20); GrisOscuro = formato(0x50, 0x50, 0x50); Gris = formato(0x80, 0x80, 0x80);
		GrisClaro = formato(0xc4, 0xc4, 0xc4); Blanco = formato(0xff, 0xff, 0xff); Rojo = formato(0xff, 0, 0); Naranja = formato(0xff, 0x98, 0x18);
		Amarillo = formato(0xff, 0xff, 0x40); Verde = formato(0, 0xff, 0); Azul = formato(0x40, 0x98, 0xff); Violeta = formato(0xa8, 0x5c, 0x94);
		Oliva = formato(0x80, 0x80, 0); VerdeOscuro = formato(0, 0x80, 0x20); Rotulos = formato(0xec, 0xcf, 0xa1); Marron = formato(0x80, 0x40, 0);
		AzulPuro = formato(0, 0, 0xff); Crema = formato(0xff, 0xe4, 0x8c); Granate = formato(0x80, 0, 0); RojoOscuro = formato(0x30, 0, 0);
		RojoClaro = formato(0xff, 0x50, 0x50);
		if (Fuentes != null)
		{
			Fuentes.Arcoiris[0] = Rojo; Fuentes.Arcoiris[1] = Naranja; Fuentes.Arcoiris[2] = Amarillo;
			Fuentes.Arcoiris[3] = Verde; Fuentes.Arcoiris[4] = Azul; Fuentes.Arcoiris[5] = Violeta;
		}
		ColoresDificultad = new[] { formato(0xfc, 0xec, 0x90), formato(0xfc, 0xe0, 0x74), formato(0xfc, 0xd0, 0x54), formato(0xfc, 0xb4, 0x34),
			formato(0xfc, 0x98, 0x18), formato(0xf8, 0x70, 0), formato(0xe0, 0x54, 0), formato(0, 0xa7, 0xff) };
	}

	/// <summary>Sonido pedido al pulsar (id, x para el paneo; el sonido con paneo del exe).</summary>
	public readonly List<(ushort Id, int X)> Sonidos = new();
	/// <summary>Textos de ayuda pedidos (el texto de ayuda del exe en 0x3a, 0x21).</summary>
	public readonly List<ushort> Ayudas = new();
	/// <summary>Opcional: (id del widget, vslot) por cada vslot llamada; lo usan las pruebas para compararse con el exe.</summary>
	public System.Action<int, int> Traza;
	/// <summary>Tabla de textos del juego (DAT_004ca3f4: messages.eng); la llena quien arranca la interfaz.</summary>
	public System.Func<ushort, string> Texto = id => $"#{id}";
	/// <summary>DAT_004d5e10: los textos recientes (FUN_0047206e).</summary>
	public readonly OpenArsenal.Motor.Infra.HistorialTextos Historial = new();

	public Interfaz()
	{
		for (int i = 0; i < Capas.Length; i++)
			Capas[i] = new ListaExe<Show>();
	}

	/// <summary>El mezclador que toca los sonidos de la interfaz (si no hay, solo se anotan).</summary>
	public Sonido.Mezclador Mezclador;

	/// <summary>El sonido de la bolsa 0x16–0x1d que saca la partida (Partida.SonidoBlup, FUN_004647b0); sin él, el {blup} no suena.</summary>
	public System.Func<int> SiguienteBlup;

	/// <summary>FUN_004647b0: el {blup} de los documentos: el siguiente sonido de la bolsa por FUN_0046b202 (volumen 0x80 en los dos lados).</summary>
	public void Blup()
	{
		if (SiguienteBlup == null)
			return;
		var id = (ushort)SiguienteBlup();
		Sonidos.Add((id, -1));
		Mezclador?.Reproducir(id);
	}

	/// <summary>FUN_0047b1c4: un sonido de la interfaz en la x de la pantalla; se anota y, si hay mezclador, suena.</summary>
	public void Sonar(ushort id, int x)
	{
		Sonidos.Add((id, x));
		Mezclador?.ReproducirEnPantalla(id, x, AnchoPantalla);
	}

	public void MostrarAyuda(ushort texto)
	{
		Ayudas.Add(texto);
		TextoAyuda = texto;
		if (Fuentes != null) CortarAyuda(System.Text.Encoding.Latin1.GetBytes(Texto(texto) + "\0"));
	}

	/// <summary>FUN_00446987 con un texto armado (no de la tabla): se anota y, con fuentes, se parte.</summary>
	public void MostrarAyudaTexto(string texto)
	{
		AyudasTexto.Add(texto);
		if (Fuentes != null) CortarAyuda(System.Text.Encoding.Latin1.GetBytes(texto + "\0"));
	}
	public readonly System.Collections.Generic.List<string> AyudasTexto = new();

	/// <summary>FUN_00446987: el texto de ayuda partido en un recuadro de 0x3a×0x21 (fuente 1, hasta 99 caracteres) más 6 de margen.</summary>
	public void CortarAyuda(byte[] texto)
	{
		short w = 0x3a, h = 0x21;
		var buf = new byte[100];
		Fuentes.Cortar(texto, buf, ref w, ref h, 1, 99);
		AyudaCortada = System.Text.Encoding.Latin1.GetString(buf, 0, System.Array.IndexOf(buf, (byte)0));
		AnchoAyuda = (short)(w + 6); AltoAyuda = (short)(h + 6);
	}

	/// <summary>FUN_004469c9: borra el texto de ayuda.</summary>
	public void BorrarAyuda() { TextoAyuda = 0; AyudaCortada = ""; }

	/// <summary>Los temporizadores de la lista DAT_004d4b48 bajan lo transcurrido sin pasar de 0 (FUN_004715e3).</summary>
	public void Transcurrir(uint dt)
	{
		Ayuda = Ayuda > dt ? Ayuda - dt : 0;
		Repeticion = Repeticion > dt ? Repeticion - dt : 0;
		Raton.CursorEspera = Raton.CursorEspera > dt ? Raton.CursorEspera - dt : 0;
		if (Transicion is { Temporizada: true } t) t.Espera = t.Espera > dt ? t.Espera - dt : 0;
	}

	/// <summary>Un cuadro de la interfaz como el bucle del exe: temporizadores, gestor y lectura del ratón.</summary>
	public void Cuadro(uint dt)
	{
		Transcurrir(dt);
		Gestionar();
		Raton.Leer();
	}

	/// <summary>FUN_0047d998: alta de la raíz, teclado del foco, captura y suelta, widget bajo el ratón, ayuda tras la espera
	/// (1000) y el tick del widget bajo el ratón. Con el cursor 2 (ocupado) no atiende nada.</summary>
	public void Gestionar()
	{
		if (Raiz == null)
			return;
		Raiz.Alta();
		if (Raton.Cursor == 2)
			return;
		Foco?.Teclado();
		if (Raton.Palabra == 0 && Raton.Previa == 0)   // _DAT_004cae5c se lee como u32 (palabra y previa)
			return;
		Capturado?.ProcesarRaton();
		if ((Raton.Palabra & 7) == 0)
		{
			Capturado?.AlSoltarCaptura();
			Capturado = null;
		}
		else if (Capturado == null && Bajo != null)
		{
			Capturado = Bajo;
			Repeticion = 0x19;
			Bajo.ProcesarRaton();
		}
		var tocado = (Modal ?? Raiz).Tocar();
		if (tocado == null)
			return;
		if (tocado == Bajo)
		{
			if (Ayuda == 0)
			{
				tocado.MostrarAyuda();
				Ayuda = 1000;
			}
		}
		else
			tocado.Entrar();
		Bajo?.TickBajo();
	}

	/// <summary>FUN_0047d7a0: activa (0x68) el widget con ese id. Lo llaman las salas de red (FUN_0044f9b5, FUN_00450403): sin llamador hasta que entre la red.</summary>
	public bool ActivarId(ushort id)
	{
		if (!Raiz.Buscar(id, out var w)) return false;
		w.Activar();
		return true;
	}

	/// <summary>FUN_0047d7ca: desactiva (0x6c) el widget con ese id.</summary>
	public bool DesactivarId(ushort id)
	{
		if (!Raiz.Buscar(id, out var w)) return false;
		w.Desactivar();
		return true;
	}

	/// <summary>FUN_0047d80b: marca (estado 1) el widget con ese id.</summary>
	public void MarcarId(ushort id)
	{
		if (Raiz != null && Raiz.Buscar(id, out var w))
			w.Estado |= 1;
	}

	/// <summary>FUN_0047d847: el widget con ese id (vslot 0x10c de la raíz).</summary>
	public Win BuscarId(ushort id) => Raiz.Buscar(id);

	/// <summary>FUN_0047d85a: búsqueda por clave (vslot 0x114 de la raíz).</summary>
	public Win BuscarClave(uint a, uint b) => Raiz.BuscarClave(a, b, out var w) ? w : null;

	/// <summary>FUN_0047d8f0: el foco pasa al siguiente que lo acepte, del padre del foco o de la raíz; si nadie, se pierde.</summary>
	public void FocoSiguiente()
	{
		if (Foco?.Padre != null && Foco.Padre.TomarFoco()) return;
		if (Raiz != null && Raiz.TomarFoco()) return;
		Foco = null;
	}

	/// <summary>FUN_0047daa3: una raíz nueva: el panel 1 a pantalla completa (FUN_0043b670, fuente 6) con ese estilo y colores.</summary>
	public Panel RaizNueva(ushort estilo, uint fondo, uint borde, uint bordeAlt)
	{
		var r = new Panel(this, 1, 0, 0, AnchoPantalla, AltoPantalla, estilo, fondo, borde, bordeAlt, 6);
		PonerRaiz(r);
		return r;
	}

	/// <summary>FUN_0047daea: al arrancar, la raíz sin estilo (negro, gris, blanco) y las esperas de la ayuda y de la repetición en 0
	/// (FUN_0047174e las da de alta).</summary>
	public void Iniciar()
	{
		RaizNueva(0, Negro, Gris, Blanco);
		Ayuda = 0;
		Repeticion = 0;
	}

	/// <summary>FUN_0047da94 + FUN_0047db1f: cambia la raíz: la anterior se destruye y se vacían las capas (FUN_00469120).</summary>
	public void PonerRaiz(Win raiz)
	{
		Raiz?.Destruir();
		Raiz = null;
		Widgets.Capas.Vaciar(this);
		Raiz = raiz;
	}
}
