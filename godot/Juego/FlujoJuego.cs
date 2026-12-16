using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Juego;

/// <summary>La máquina de pantallas del juego: las funciones del exe que los botones y las transiciones citan por dirección
/// (<see cref="IFlujoMenu.Pantalla"/>, <see cref="IMenuCilindros.Accion"/>) abren aquí la pantalla de Godot que les corresponde; una dirección
/// sin pantalla deja el error en el log y no cambia de pantalla. El avance entre pantallas es el del exe (Flujo.Programar / Paso / IrA).</summary>
public sealed class FlujoJuego : IFlujoMenu, IMenuCilindros, IIntro, ISalidaConFundido
{
	readonly Juego j;
	Interfaz ui => j.Ui;
	Panel raiz => j.Raiz;
	public string NombrePantalla = "-";
	public string Banco4 = "menus";
	public PerfilApf Perfil { get; } = PerfilApf.Inicial();
	PerfilesJuego perfiles;
	readonly OpenArsenal.Logica.RandCrt azar = new((uint)Time.GetTicksMsec());
	readonly Dictionary<uint, Action> pantallas = new();

	public OpenArsenal.Presentacion.Sonido.Mezclador Mezclador => j.Altavoz.Mezclador;
	public bool Pulso => j.PulsoReloj;
	public void DetenerRocola() => Rocola?.Detener();
	OpenArsenal.Presentacion.Vista.Fundido salida;   // la salida con fundido en curso (FUN_00441473)

	readonly OpenArsenal.Godot.Fin.EjecutorFlujoFin ejecutor = new();
	readonly AvisoActualizacion aviso;

	public FlujoJuego(Juego juego)
	{
		j = juego;
		aviso = new AvisoActualizacion(ui, Salir);
		pantallas[0x004084ca] = ReiniciarMenu;
		ejecutor
			.Paso(26, () => (ui.BuscarId(0x27) as OpenArsenal.Presentacion.Widgets.Button)?.AlPulsar?.Invoke((OpenArsenal.Presentacion.Widgets.Button)ui.BuscarId(0x27)))   // Escape pulsa el botón de salir 0x27 de la página (su +0x44)
			.Paso(27, () => { });   // FUN_00441818: Ctrl + Enter abre la sala de red (0.4)
		pantallas[0x004414b6] = () => ejecutor.Ejecutar("FUN_004414b6", OpenArsenal.Motor.Partida.TeclaDialogo(ui.Tecla, ui.BuscarId(0x27) != null, ui.Teclado?.Banderas ?? 0));   // las teclas de los diálogos del menú
		pantallas[0x00441e30] = VolverAlMenu;
		// FUN_00408709: arranca la partida y pone la pantalla de partida sin agendarla (PTR_FUN_004bc19c del editor): se vuelve a la escena de la partida en curso
		pantallas[0x00408709] = () => ejecutor
			.Paso(21, () => IrALaPartida())
			.Paso(29, () => { })
			.Ejecutar("FUN_00408709", OpenArsenal.Motor.Partida.EmpezarYa());
		// FUN_004410d8 y sus entradas (FUN_004410d1, 004410df, 004410e9, 004410ee): empezar el escenario de campaña ya cargado (EmpezarEscenarioDeCampania)
		foreach (var entrada in new uint[] { 0x004410d1, 0x004410d8, 0x004410df, 0x004410e9, 0x004410ee })
			pantallas[entrada] = () => EmpezarCargado(escenarioCampania, null);
		pantallas[0x00408489] = Salir;
		pantallas[0x004408f8] = () => { NombrePantalla = "selector"; Banco4 = "menus"; new SelectorJuego(this).Abrir(ui, raiz, ModoPartida); };
		pantallas[0x00465ff2] = () => Segura("records", "menus", () => new PantallasJuego(this).AbrirLibro(ui));
		pantallas[0x0041c5a2] = () => Segura("enciclopedia", "menus", () => new PantallasJuego(this).AbrirEnciclopedia(ui));
		pantallas[0x00440bbc] = () => Segura("campañas", "menus", () => new PantallasJuego(this).AbrirCampanas(ui));
		pantallas[0x00441493] = () => Segura("créditos", "menus", () => Creditos());
		pantallas[0x0047b934] = () => { };   // FUN_0047b934: «nada después» de una transición
		pantallas[0x00441473] = () => salida = OpenArsenal.Presentacion.Widgets.Flujo.SalirDelJuego(ui, this, this);   // FUN_00441473: tras los créditos, sale del juego con fundido
		pantallas[0x00441c7e] = () => Segura("acuerdo del editor", "menus", () => AcuerdoDelEditor());
		pantallas[0x00441c5d] = () => { NombrePantalla = "selector del editor"; Banco4 = "menus"; new SelectorJuego(this).Abrir(ui, raiz, 0, true); };   // FUN_00441c5d: entra al editor. NOTA DEL REMAKE (decisión del proyecto): el exe abre el generador de mapas (FUN_0043b1d9) y luego el editor; aquí se elige un escenario original (.agf) para editarlo
		pantallas[0x004603c2] = () => { NombrePantalla = "perfiles"; Banco4 = "menus"; PantallaPerfiles.Armar(ui, perfiles); };
		pantallas[0x0044f8b8] = () => Segura("solo game", "menus", () => new SoloGameJuego(this, ui, raiz).Abrir());   // Custom Game → Solo Game
	}

	/// <summary>FUN_00441c7e: la carta «editor agreement»; aceptarla sigue a ~FUN_00441c5d y la otra salida vuelve al menú (~FUN_00441e30).</summary>
	void AcuerdoDelEditor()
	{
		var carta = OpenArsenal.Presentacion.Widgets.Carta.Abrir(ui, "editor agreement", Pantalla(0x00441c5d), Pantalla(0x00441e30), true, ui.GrisOscuro);
		var dir = Datos.DirTextos;
		foreach (var w in carta.Texto.Hijos.Valores())
			if (w is OpenArsenal.Presentacion.Sala.DocumentoWin d)
				d.TextoDocumento = OpenArsenal.Motor.Infra.DocumentoAdf.Cargar("editor agreement." + Datos.Lengua, dir, n => File.Exists(n) ? File.ReadAllBytes(n) : null, null, d.Datos);
	}

	/// <summary>Abre el editor de escenarios sobre ese escenario (Principal.AbrirEditor); sus botones LOAD y salir vuelven al menú (Principal.VolverAlMenu).</summary>
	public void Editar(string archivo)
	{
		OpenArsenal.Godot.Principal.ModoPartida = 3;   // FUN_0047696f: DAT_004ca36c = 3 al entrar al editor
		OpenArsenal.Godot.Principal.PerfilJuego = Perfil;
		OpenArsenal.Godot.Principal.ArgsJuego = new() { ["partida"] = archivo, ["editor"] = "1", ["hud"] = "1", ["prueba"] = "1" };
		ConCarga("loading", () => IrALaPartida());
	}

	/// <summary>Los créditos: la carta con el documento «credits» (recursos/V2/datos/textos/&lt;lengua&gt;/credits.&lt;lengua&gt;).</summary>
	void Creditos()
	{
		var carta = OpenArsenal.Presentacion.Widgets.Flujo.Creditos(ui, this);
		var dir = Datos.DirTextos;
		foreach (var w in carta.Texto.Hijos.Valores())
			if (w is OpenArsenal.Presentacion.Sala.DocumentoWin d)
				d.TextoDocumento = OpenArsenal.Motor.Infra.DocumentoAdf.Cargar("credits." + Datos.Lengua, dir, n => File.Exists(n) ? File.ReadAllBytes(n) : null, null, d.Datos);
	}

	/// <summary>DAT_004bb36c y DAT_004c93f8: la tecla del cuadro (0x100 = ninguna) y los modificadores.</summary>
	public int Tecla => ui.Tecla;
	public uint Modificadores => ui.Teclado.Banderas;

	/// <summary>Arma una pantalla; si truena, el error va al log y se vuelve al menú principal.</summary>
	void Segura(string nombre, string banco, Action armar)
	{
		NombrePantalla = nombre;
		Banco4 = banco;
		try { armar(); }
		catch (Exception e) { GD.PrintErr($"[juego] la pantalla «{nombre}» no pudo armarse: {e}"); VolverAlMenu(); }
	}

	/// <summary>Arranca la partida de un escenario: la escena de la partida (Principal) con la rocola, el HUD y el ratón.</summary>
	string escenarioCampania;

	/// <summary>FUN_0044109e (al elegir una campaña, FUN_00441c06): el escenario (DAT_004d408a, el último del perfil) se carga y sigue FUN_004410d8. Sin
	/// escenario o si no carga vuelve al menú; la carta «purchase» del exe para un escenario que no carga es de la versión de demostración.</summary>
	public void EmpezarEscenarioDeCampania(string ruta)
	{
		raiz.MarcarHijos();   // FUN_0047d834
		var ultimo = System.Text.Encoding.Latin1.GetBytes(Path.GetFileName(ruta));
		Array.Clear(Perfil.Ultimo);
		Array.Copy(ultimo, Perfil.Ultimo, Math.Min(ultimo.Length, 29));
		if (!File.Exists(ruta))
		{
			VolverAlMenu();
			return;
		}

		var doc = OpenArsenal.Godot.Fin.FinDePartida.DatosCampania.De(OpenArsenal.Motor.Archivos.Escenario.Leer(ruta), ruta).Nombre;
		EmpezarCargado(ruta, doc);
	}

	/// <summary>FUN_004410d8: con documento (DAT_004ca121) la carta animada con empezar (FUN_00441059) y volver al menú (FUN_0044106f); sin él, o al
	/// empezar: rangos (DAT_004c835a |= 0x80), el perfil grabado (FUN_0045cfe8) y la partida (FUN_0044f772 → FUN_0040858a).</summary>
	void EmpezarCargado(string ruta, string doc)
	{
		escenarioCampania = ruta;
		var empezar = false;
		ejecutor
			.Paso(19, () =>
			{
				Banco4 = "menus";
				var carta = OpenArsenal.Presentacion.Widgets.Carta.Abrir(ui, doc, () => { ui.Manejador = null; raiz.QuitarId(0xa9); EmpezarCargado(ruta, null); },
					() => { ui.Manejador = null; raiz.QuitarId(0xa9); VolverAlMenu(); }, true, ui.GrisOscuro);   // FUN_00441059 · FUN_0044106f
				foreach (var w in carta.Texto.Hijos.Valores())
					if (w is OpenArsenal.Presentacion.Sala.DocumentoWin d)
					{
						d.Datos = DatosDeLaCarta();
						d.TextoDocumento = OpenArsenal.Motor.Infra.DocumentoAdf.Cargar(doc + "." + Datos.Lengua, Datos.DirTextos, n => File.Exists(n) ? File.ReadAllBytes(n) : null, null, d.Datos);
					}
			})
			.Paso(20, () => OpcionesPartida |= 0x80)
			.Paso(4, GuardarPerfil)
			.Paso(21, () => empezar = true)   // FUN_0044f772: la escena de la partida, al terminar los pasos
			.Paso(22, () => { }).Paso(23, () => { })   // la vista y la pantalla de partida (FUN_0040858a) las arma la escena al cargar
			.Ejecutar("FUN_004410d8", OpenArsenal.Motor.Partida.EmpezarDeCampania(!string.IsNullOrEmpty(doc)));
		if (empezar)
			Jugar(ruta);
	}

	/// <summary>FUN_00464449 (la sustitución de las marcas del documento: {name}, {date}, {rank}, {nation}) con el jugador en uso.</summary>
	MaquetaDocumento.Datos DatosDeLaCarta()
	{
		var p = OpenArsenal.Godot.Juego.PerfilesJuego.EnUso() ?? Perfil;
		var h = DateTime.Now;
		int rango = p.Rango;
		return new MaquetaDocumento.Datos
		{
			Fecha = Carrera.Fecha((Carrera.Idioma)ui.IdiomaActual, h.Day, ui.Texto((ushort)(0x27e + h.Month - 1)), h.Year),
			Rango = OpenArsenal.Logica.Diplomacia.Asesor.Titulo(t => ui.Texto((ushort)t), rango),
			Nombre = PerfilApf.Texto(p.Jugador), Nacion = ui.Texto((ushort)(0xe0 + p.Bytes6[1])), NacionIndice = p.Bytes6[1], RangoIndice = rango,
		};
	}

	public void Jugar(string archivo)
	{
		// FUN_004084a0: carga la partida elegida (~FUN_00433008) y, si cargó, arranca (pasos 21–23); si no, error fatal (paso 28)
		ejecutor
			.Paso(21, () =>   // arranca la partida (~FUN_0044f772): la escena de la partida con la rocola, el HUD y el ratón
			{
				OpenArsenal.Godot.Principal.PerfilJuego = Perfil;
				OpenArsenal.Godot.Principal.ModoPartida = modoPartida;
				OpenArsenal.Godot.Principal.ArgsJuego = new() { ["jugar"] = "1", ["hud"] = "1", ["fin"] = "1", ["partida"] = archivo };   // las claves de prueba de [pruebas] (ticks, derrotar_cpu…) se suman en Principal
				ConCarga("loading", () => IrALaPartida());   // la caja de progreso del exe mientras carga
			})
			.Paso(22, () => { })   // reinicia la vista (vslot 0x148): la escena nueva nace con la suya
			.Paso(23, () => { })   // agenda ~FUN_0040858a (arma la pantalla de la partida): lo hace Principal al cargar
			.Paso(28, () => GD.PrintErr($"[juego] INVALID GAME FILE {archivo}"));
		ejecutor.Ejecutar("FUN_004084a0", FlujoFin.CargarPartidaElegida(PartidasGuardadas.Existe(archivo)));
	}

	Carga cargando;

	/// <summary>La escena de la partida (Principal). Con el arnés de botones activo la partida no se abre: el arnés anota que ese botón la empezaría.</summary>
	void IrALaPartida()
	{
		if (arnesPantalla != null) { arnesPantalla.PartidaEmpezada(); return; }
		j.GetTree().ChangeSceneToFile("res://Principal.tscn");
	}

	/// <summary>FUN_00433008 («loading», FUN_00401508 con el modo 3 y FUN_00401543): la caja de progreso del exe mientras carga el escenario. Godot lo carga de una vez al cambiar de escena,
	/// así que la caja se muestra un instante (media barra) y la carga sigue en cuanto se ha pintado. FUN_004014bf (cada cuadro, vslot 0x14 de la caja y de la barra de
	/// arranque: entran a su capa de dibujo) es aquí el dibujo de la interfaz: la caja es un Win de la raíz y se pinta en cada cuadro.</summary>
	void ConCarga(string texto, Action cargar)
	{
		cargando = new Carga(ui);
		cargando.Iniciar(texto, 100, 2);
		cargando.Avanzar(50);
		j.GetTree().CreateTimer(0.2).Timeout += () => { if (arnesPantalla != null) { arnesPantalla.PartidaEmpezada(); return; } PantallaCarga.Mantener(j.GetTree(), j.GetViewport()); cargar(); };   // el último cuadro (con la caja) sigue a la vista hasta que la partida está armada
	}

	/// <summary>START de Solo Game: la partida de ese escenario con los jugadores de la sala (Principal → Partida.EmpezarSoloGame, FUN_0044f3be).</summary>
	public void JugarSoloGame(string archivo, System.Collections.Generic.List<OpenArsenal.Motor.JugadorDeSoloGame> jugadores, int local)
	{
		OpenArsenal.Godot.Principal.SoloGameJugadores = jugadores;
		OpenArsenal.Godot.Principal.SoloGameLocal = local;
		Jugar(archivo);
	}

	/// <summary>El lienzo de las pantallas (el nodo del juego).</summary>
	public CanvasItem Lienzo => j;
	/// <summary>FUN_0045cfe8: el perfil en curso a su archivo.</summary>
	public void GuardarPerfil() => perfiles?.GuardarPerfil();

	/// <summary>La música del CD (la rocola): arranca con el programa (Init SONGS = FUN_0046aeea) y suena desde la intro (FUN_0046adac).</summary>
	public OpenArsenal.Presentacion.Sonido.Rocola Rocola;
	OpenArsenal.Godot.Sonido.ReproductorMp3Godot mp3;
	/// <summary>La canción que suena (diagnóstico).</summary>
	public string Cancion => mp3?.Reproduciendo;

	void ArmarMusica()
	{
		mp3 = new OpenArsenal.Godot.Sonido.ReproductorMp3Godot();
		j.AddChild(mp3);
		Rocola = new OpenArsenal.Presentacion.Sonido.Rocola(ui, mp3, new OpenArsenal.Godot.Sonido.ArchivosRocolaGodot(), azar) { Volumen = ConfiguracionJuego.Actual.Bytes[0x86] };
		Mezclador.ReiniciarRocola(Rocola.Volumen);   // FUN_0046b6b1
		mp3.Volumen = () => Mezclador is { RocolaIniciada: true } z ? z.CanalRocola.VolI : Rocola.Volumen;   // la ganancia de la música es el volumen del canal 9
		Rocola.Listar = OpenArsenal.Godot.Sonido.ListadoRocolaGodot.Listar;
		Rocola.Unidades = OpenArsenal.Godot.Sonido.DiscosRocola.Unidades;
		Rocola.TipoUnidad = OpenArsenal.Godot.Sonido.DiscosRocola.Tipo;
		Rocola.Iniciar();
	}

	/// <summary>El arranque del programa (FUN_004092f2): el ratón apagado, la música y la intro; al acabar (o con una tecla) sigue el menú
	/// principal o, sin perfil, la pantalla de perfiles.</summary>
	public void Arrancar()
	{
		perfiles = new PerfilesJuego(this);
		if (BanderasPruebas.Texto("botones") is { } nombreBotones)
		{
			if (nombreBotones == "solo-game")
				botonesSolo = new ProbarBotonesSolo(this, ui);
			else if (ProbarPantalla.Pantallas.ContainsKey(nombreBotones))
				arnesPantalla = new ProbarPantalla(this, ui, nombreBotones);
			else if (nombreBotones == "salidas")
				salidas = new ProbarSalidas(this, ui);
			else
				botones = ProbarBotones.De(this, ui, nombreBotones);
		}

		ui.GuardarConfiguracion = perfiles.GuardarConfiguracion;
		perfiles.CargarConfiguracion();
		ArmarMusica();
		ui.Raton.Apagar();
		if (Juego.Volviendo)   // de una partida: sin intro, directo al menú principal
		{
			Juego.Volviendo = false;
			Rocola.Siguiente();
			VolverAlMenu();
			return;
		}

		NombrePantalla = "arranque";
		cargaArranque = new OpenArsenal.Presentacion.Sala.Carga(ui);
		SiguientePasoArranque();
	}

	// FUN_00409333: cada paso (FUN_004011fe) pone su línea con puntos, hace lo suyo y espera su temporizador (centésimas, FUN_0047174e) antes de
	// dejar su texto en verde (FUN_0040119d); las líneas bajan de 10 en 10 desde y = 0x14. NOTA DEL REMAKE: lo de cada paso ya lo hizo el arranque
	// de Godot; aquí queda la pantalla con su ritmo.
	static readonly (string Texto, int Cs)[] PasosArranque =
	{
		("Init CACHE", 200), ("Init SPRITES", 0x32), ("Init MEDIAS", 0x32), ("Init MESSAGES", 0x19), ("Init SOUNDS", 100), ("Init MIXER", 0x19),
		("Init SONGS", 0x19), ("Init MAP", 0x19), ("Init MOTIONS", 0x19), ("Init BUILDINGS", 0x19), ("Init DEVICES", 0x19), ("Init RESEARCH", 0x19),
		("Init CITIES", 0x19), ("Init TREES", 0x19), ("Init BIRDS", 0xf), ("Init WINONA", 0xf), ("Init RECORDS", 0x32), ("Load PLAYER", 0x19),
		("Inits completed", 0x32),
	};

	OpenArsenal.Presentacion.Sala.Carga cargaArranque;
	OpenArsenal.Presentacion.Sala.InitBar lineaArranque;
	readonly List<OpenArsenal.Presentacion.Widgets.Text> hechosArranque = new();
	int pasoArranque = -1, csArranque;

	void SiguientePasoArranque()
	{
		if (lineaArranque != null)
			hechosArranque.Add(lineaArranque.Cerrar(true));
		lineaArranque = null;
		if (++pasoArranque >= PasosArranque.Length)
		{
			hechosArranque.Clear();
			cargaArranque = null;
			ArrancarIntro();
			return;
		}

		var (texto, cs) = PasosArranque[pasoArranque];
		lineaArranque = new OpenArsenal.Presentacion.Sala.InitBar(cargaArranque, 0, (short)(0x14 + 10 * pasoArranque), texto);
		csArranque = cs;
	}

	/// <summary>FUN_004092f2: la música y la intro.</summary>
	void ArrancarIntro()
	{
		Rocola.Siguiente();
		NombrePantalla = "intro";
		// FUN_0045ab72(menupal, FUN_00408885, FUN_004092b3) en color verdadero = FUN_0045aa7a: la pantalla sube de negro con la cita (FUN_004092b3,
		// que el exe crea en cada cuadro del fundido) y al terminar arranca la intro
		cita = Intro.Texto(ui);
		OpenArsenal.Presentacion.Vista.Fundido.Iniciar(ui, () =>
		{
			cita = null;   // la cita solo vive durante el fundido
			Intro.Armar(ui, this);
		}, null, false);
	}

	/// <summary>Las centésimas que bajan los temporizadores de los menús en este cuadro (Juego.CentesimasDelCuadro).</summary>
	public System.Func<uint> CentesimasDelCuadro = () => 3;

	/// <summary>FUN_0046afa4: cada cuadro de la interfaz, la rocola.</summary>
	public void CadaCuadro()
	{
		aviso.Cuadro(NombrePantalla == "menú principal" && arnesPantalla == null && botones == null && salidas == null && ui.Manejador == pantallas[0x004414b6]);
		if (lineaArranque != null && (csArranque -= (int)CentesimasDelCuadro()) <= 0)   // el temporizador del paso baja con la lista
			SiguientePasoArranque();
		Rocola?.Tick();
		perfiles?.Cuadro();
		botones?.Cuadro();
		botonesSolo?.Cuadro();
		salidas?.Cuadro();
		arnesPantalla?.Cuadro();
		// la lista de temporizadores del exe (FUN_004715e3): baja los dados de alta (fundido del menú +0x60, fundido de la salida DAT_004d398c)
		// NOTA DEL REMAKE: uno por cuadro; el ritmo de la lista del exe no está medido
		if (ui.BuscarId(0x2a) is MenuPrincipal m && m.TemporizadorActivo && m.Temporizador > 0)
			m.Temporizador--;
		if (ui.Fundido is { EnLista: true, Espera: > 0 } fu)   // el fundido en curso (la salida del juego, la del generador de Solo Game)
			fu.Espera--;
	}

	// ---- IIntro ----
	/// <summary>FUN_0045cd14: el JPEG de un fondo como imagen; la decodificación y la copia de cada fila de RGBA a RGB (FUN_0045ccd6) las hace el cargador de Godot.</summary>
	public (object Imagen, short Ancho, short Alto) Jpg(string nombre)
	{
		var t = ImageTexture.CreateFromImage(Image.LoadFromFile(Path.Combine(Datos.V2(), "graficos", "fondos", nombre)));
		return (t, (short)t.GetWidth(), (short)t.GetHeight());
	}

	public bool HayPerfil => perfiles.HayConfiguracion();
	Action IIntro.Menu => Pantalla(0x00441e30);
	Action IIntro.Perfiles => Pantalla(0x004603c2);
	public void AlSalir() { }   // FUN_0040991d suelta el banco de sprites «intro» (FUN_0046ef09) y FUN_004027fe la carga: en Godot el banco pasa a «menus» con Banco4 y la memoria la libera el motor; el fondo (FUN_004427d3) lo crea ReiniciarMenu
	public void AyudaUnaVez() => ui.Raton.Encender();   // FUN_00446959
	public OpenArsenal.Logica.RandCrt Azar => azar;

	public void DibujarEncima(CanvasItem c, PintorGodot p)
	{
		foreach (var t in hechosArranque)
			t.Dibujar(p);
		lineaArranque?.Dibujar(p);
		cita?.Dibujar(p);   // FUN_004092b3 en su capa 7, mientras la pantalla sube de negro
		cargando?.Caja?.Dibujar(p);
	}

	OpenArsenal.Presentacion.Sala.TextoConSombra cita;   // la caja de la carga (FUN_00401345), encima de la interfaz

	// ---- IFlujoMenu ----
	public bool Bloqueado() => false;
	public bool Bloqueado2() => false;
	public ushort OpcionesPartida { get => ConfiguracionJuego.OpcionesPartida; set => ConfiguracionJuego.OpcionesPartida = value; }
	public byte ModoPartida { get => modoPartida; set => modoPartida = value; }
	byte modoPartida;
	readonly Dictionary<uint, uint> punteros = new();
	public void PonerPuntero(uint puntero, uint funcion) => punteros[puntero] = funcion;
	/// <summary>La función que dejó <see cref="PonerPuntero"/> (sin ella, el menú principal ~FUN_00441e30).</summary>
	public uint Puntero(uint puntero) => punteros.TryGetValue(puntero, out var f) ? f : 0x00441e30;
	public void SalirDelEditor() { }   // FUN_0047698c: el modo editor y el nombre viven en la escena de la partida, que se descarta al volver al menú

	/// <summary>La función del exe en esa dirección como pantalla; sin pantalla en Godot, el error va al log y la pantalla actual se queda.</summary>
	public Action Pantalla(uint funcion)
	{
		Pedidas?.Add(funcion);
		return PantallaSinRastro(funcion);
	}

	/// <summary><see cref="Pantalla"/> sin dejar rastro en <see cref="Pedidas"/>.</summary>
	public Action PantallaSinRastro(uint funcion) => pantallas.TryGetValue(funcion, out var a) ? a : () => { GD.PrintErr($"[juego] FUN_{funcion:x8} no tiene pantalla en Godot"); NombrePantalla = "sin pantalla"; };

	// ---- el arnés de botones (ProbarBotones) ----
	/// <summary>Las pantallas que pidió <see cref="Pantalla"/> desde que el arnés puso la lista (null = nadie anota).</summary>
	public List<uint> Pedidas;
	ProbarBotones botones;
	ProbarBotonesSolo botonesSolo;
	ProbarSalidas salidas;
	ProbarPantalla arnesPantalla;

	/// <summary>La pantalla que quedó abierta («sin pantalla» si el botón pidió una que Godot no tiene).</summary>
	public string NombreAbierto => NombrePantalla;

	/// <summary>De la pantalla abierta por el arnés de vuelta al menú principal, como al terminar el jugador.</summary>
	public void VolverAlMenuDePrueba() => VolverAlMenu();

	/// <summary>El arnés termina: cierra el programa.</summary>
	public void Cerrar() => j.GetTree().Quit();

	// ---- IMenuCilindros ----
	public Action Accion(uint funcion) => Flujo.Accion(ui, this, funcion);
	public bool SinPrimera => OpenArsenal.Logica.Puntuacion.Prision.EnPrision(Perfil);   // FUN_0045cf95: preso, sin el botón «Play»
	public bool Bandera10 => false;   // DAT_004c835a & 0x10 = la licencia (DAT_004c9424 & 0x80000000, FUN_00409674): la versión registrada no la pone
	public bool Red => false;
	public bool SinRed => true;

	/// <summary>FUN_00408489: cierra el programa. Como FUN_0040877b, graba antes la configuración (FUN_004599ac); lo demás que cierra el exe es memoria y red.</summary>
	void Salir()
	{
		perfiles?.GuardarConfiguracion();
		GD.Print("[openarsenal] salida del programa · configuración grabada");   // lo que comprueba herramientas/probar-instalador-linux.sh
		j.GetTree().Quit();
	}

	// ---- el menú principal ----
	/// <summary>FUN_00441e30: de vuelta al menú principal (los cilindros bajan y se queda esperando).</summary>
	void VolverAlMenu()
	{
		NombrePantalla = "menú principal";
		Banco4 = "menus";
		Flujo.VolverAlMenu(ui, this, this);
	}

	/// <summary>FUN_004084ca (el reinicio global) y FUN_004427d3: crea el panel del menú (id 0x2a) con un fondo al azar (FUN_00442771: un fond*.jpg de
	/// los fondos, con el rand() del CRT) si no está.</summary>
	void ReiniciarMenu()
	{
		ui.Mezclador?.VaciarColas();   // FUN_004437b7 (dentro de FUN_004084ca): las colas de voces y de avisos; el resto lo rehace la Partida nueva
		if (ui.BuscarId(0x2a) != null)
			return;
		var dir = Path.Combine(Datos.V2(), "graficos", "fondos");
		var fondos = Directory.GetFiles(dir, "fond*.jpg").OrderBy(f => f, StringComparer.Ordinal).ToList();
		var elegido = fondos.Count == 0 ? null : fondos[azar.Siguiente(fondos.Count)];
		var tex = elegido == null ? null : ImageTexture.CreateFromImage(Image.LoadFromFile(elegido));
		var menu = new MenuPrincipal(ui, (short)(tex?.GetWidth() ?? 640), (short)(tex?.GetHeight() ?? 480), "v" + VersionJuego.Completa)
		{
			Fecha = () => Hoy(),
			Fondo = new FondoGodot(j, tex),
		};
		raiz.Agregar(menu);
		GD.Print("[openarsenal] menú principal");   // lo que comprueba herramientas/probar-instalador-linux.sh
		if (BanderasPruebas.Tiene("menu_partida"))   // pruebas: del menú al selector de partidas (pantalla 0x004408f8)
			pantallas[0x004408f8]();
		else if (BanderasPruebas.Tiene("menu_salir"))   // pruebas: del menú al cierre del programa, con el archivo de configuración borrado antes
		{
			perfiles.BorrarConfiguracionDePrueba();
			pantallas[0x00408489]();
		}
	}

	string Hoy()
	{
		var h = DateTime.Now;
		return Carrera.Fecha((Carrera.Idioma)ui.IdiomaActual, h.Day, ui.Texto((ushort)(0x27e + h.Month - 1)), h.Year);
	}

	sealed class FondoGodot : IFondoMenu
	{
		readonly CanvasItem lienzo; readonly Texture2D imagen;
		public FondoGodot(CanvasItem l, Texture2D i) { lienzo = l; imagen = i; }
		public void Imagen(int x, int y, int ancho, int alto) { if (imagen != null) lienzo.DrawTextureRect(imagen, new Rect2(x, y, ancho, alto), false); }
		public void Fundido(int ancho, int alto, int nivel) => lienzo.DrawRect(new Rect2(0, 0, ancho, alto), new Color(0, 0, 0, nivel / 256f));
	}
}
