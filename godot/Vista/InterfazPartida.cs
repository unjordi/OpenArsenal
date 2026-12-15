using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Motor;
using AccionesEditor = OpenArsenal.Presentacion.EditorDelMapa.AccionesEditor;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;
using Button = OpenArsenal.Presentacion.Widgets.Button;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La interfaz del jugador sobre la partida: el ratón (el cursor por contexto, GruposDeControl.CursorDelMapa con CursorPorClase; el
	/// clic, GruposDeControl.ClicEnVista) y el recuadro de información (MenuDelRecuadro), la pantalla de partida (PantallaDePartida.cs), la
	/// selección (.Seleccion), la entrada de teclas y borde (.Entrada), la rocola (.Rocola) y el editor (.Editor), con los widgets y las
	/// fuentes originales.</summary>
	public partial class InterfazPartida : Node2D
	{

		/// <summary>La ayuda (IAyuda) de los archivos help*.ash y help.eng de recursos/V2; en el editor abre en la última página.</summary>
		sealed class AyudaArchivos : IAyuda
		{
			readonly bool editor;
			public AyudaArchivos(bool editor) => this.editor = editor;
			readonly string dir = ProjectSettings.GlobalizePath("res://../recursos/V2/datos/ayuda");
			readonly string[] textos = File.ReadAllText(Datos.Texto("help"), System.Text.Encoding.Latin1)
				.Split("\r\n").Select(l => l.Replace('#', '\r')).ToArray();
			public System.Collections.Generic.IReadOnlyList<string> Paginas => Directory.GetFiles(dir, "help*.ash").Select(Path.GetFileName).OrderBy(n => n).ToList();
			public byte[] Archivo(string nombre) => File.ReadAllBytes(Path.Combine(dir, nombre));
			public string Texto(int id) => id < textos.Length ? textos[id] : "";
			public bool AbrirAlFinal => editor;   // DAT_004d6678 & 8 (FUN_00475e3c): solo en el editor abre en la última página
		}

		sealed partial class Capa : Node2D
		{
			public System.Action<Node2D> Pintar;
			public override void _Draw() => Pintar?.Invoke(this);
		}

		readonly Partida partida;
		readonly System.Func<OpenArsenal.Presentacion.Sonido.CanalSonidos> sonidos;
		readonly CursorPartida cp;
		readonly GruposDeControl g;
		readonly Banco bancoRaton = new("mouse");
		readonly Interfaz ui = new();
		MenuDelRecuadro menu;
		Capa dibujo, dibujoMapa;
		/// <summary>La pantalla del mapa (en píxeles del mapa) para el recuadro de selección: sus rectángulos nacen aquí y los dibuja <see cref="dibujoMapa"/>.</summary>
		readonly Interfaz uiMapa = new();
		Sprite2D sprite;
		Vector2 raton;
		/// <summary>DAT_004cae84: el cursor es uno solo, el del ratón de la interfaz; lo ponen el mapa (FUN_004739d8), el borde (FUN_0041ea1a) y cada widget al
		/// entrar el ratón (vslot 0x88).</summary>
		byte cursor { get => ui.Raton.Cursor; set => ui.Raton.PonerCursor(value); }

		/// <summary>El centro de la cámara del mundo en px y cómo moverla: el desplazamiento por el borde de la pantalla (FUN_0041ea1a) la usa.</summary>
		public System.Func<Vector2> CentroCamara;
		public System.Action<Vector2> MoverCamara;
		readonly Camara camaraBorde = new();

		/// <summary>Modo de terreno del editor: la baldosa del pincel (DAT_004c4f04) que se dibuja bajo el ratón.</summary>
		public byte? Medio;
		CapaPutMedia putMedia;
		CapaHuella huella;
		string[] mensajes;
		// los paneles laterales del editor (FUN_00476f3b), a su resolución de 1024×768 escalados al alto de la ventana
		Interfaz uiLat;
		Capa dibujoLat;
		Laterales datosLat;
		float escalaLat = 1;
		byte baldosa = 50;
		public const int AltoLateral = 768;
		/// <summary>Guardar el escenario: la ruta escrita. Cargar un escenario: lo pide a la pantalla que aloja el editor. Centrar la vista en una celda.</summary>
		public System.Action<string> CargarEscenario;
		public System.Action<int, int> Centrar;
		/// <summary>Salir del editor al menú principal del juego (el flujo de w).</summary>
		public System.Action VolverAlMenu;
		public string RutaEscenario { get; private set; }
		Label rotulo;
		static bool AyudaDeEditor => Juego.BanderasPruebas.Tiene("ayuda_editor");
		bool pincel, pintando;
		static bool rangosAlRecargar;
		AccionesEditor acc;
		Panel vistaLatField;
		HudEd hudEd;
		SysBar barraHud;
		string ultimoError = "";
		// lo que el editor recuerda al recargar el escenario (las globales del exe): densidades del generador (DAT_004c4ef8…, DAT_004bc12c…) y tamaño de los campamentos (DAT_004bbe70)
		static byte[] opcionesGen = { 50, 50, 50, 0x14, 0x1e, 0x46, 0x50 };
		static byte tamanoCampamentos = 2;
		int alRehacerEn;
		uint teclasForzadas;
		(int X, int Y) ultimaBrocha = (-1, -1);

		/// <summary>Modo editor (DAT_004d6678 &amp; 8): se selecciona lo de cualquier dueño, se coloca edificios y se pinta el terreno.</summary>
		public bool Editor { get; private set; }
		/// <summary>Una celda cuya baldosa cambió (la vista la vuelve a leer).</summary>
		public System.Action<int, int> CeldaCambiada;
		/// <summary>La capa PutDebug del editor (de a) se rehace cada cuadro con la cámara.</summary>
		public System.Action DebugCadaCuadro;

		/// <summary>FUN_0040f367: la enfocada (DAT_004d6674) del jugador local con punto de reunión (vslot 0x84: fábrica, astillero, aeródromo, HQ); null si no hay.</summary>
		public Motor.Unidades.Edificio EdificioConReunionEnfocado =>
			g.Enfocada is ObjetoPartida { ConReunion: true, Edificio: { } e } && e.Dueno == partida.Local ? e : null;
		/// <summary>Las seleccionadas (+0x30 &amp; 1) y la enfocada (DAT_004d6674), para el indicador de cada una (FUN_004185c7).</summary>
		public System.Collections.Generic.IEnumerable<ISeleccionable> Seleccionadas =>
			g.Enfocada is { EsUnidad: true, Marcada: true } e && !g.Seleccion.Contains(e) ? g.Seleccion.Append(e) : g.Seleccion;   // la enfocada ajena se marca sin entrar a la selección (FUN_0047393e)
		public ISeleccionable Enfocada => g.Enfocada;
		/// <summary>DAT_004bab74 ≠ −1: hay un grupo de control elegido (su guía lleva el indicador principal).</summary>
		public bool HayGrupoElegido => g.Activo != GruposDeControl.Ninguno;

		/// <summary>Los miembros de los diez grupos de control del jugador local (DAT_004c91e8).</summary>
		public System.Collections.Generic.IEnumerable<ISeleccionable> EnGrupos => g.Miembros.SelectMany(m => m);

		/// <summary>Capturas: pasos del editor (col n · pincel b · teclas t · raton x,y[,clic] · soltar) uno cada 8 cuadros.</summary>
		public System.Collections.Generic.List<string> GuionEditor = new();
		int cuadro, soltarEn, pulsarEn;
		readonly bool diagCamara = OpenArsenal.Godot.Juego.BanderasPruebas.Tiene("diag_camara");
		Vector2 ultimoCentro;
		Vector2 soltarPos;
		/// <summary>Capturas sin ratón físico: el ratón (y un clic) simulados en ese cuadro.</summary>
		public System.Collections.Generic.List<(Vector2 Pos, bool Clic)> Guion = new();

		/// <summary>La rocola de la partida (las MP3 de user://musica/, como en el exe): arranca con la partida (FUN_0046aeea y FUN_0046adac), avanza cada cuadro
		/// (FUN_0046afa4) y, con <see cref="ConHud"/>, la carpeta MUSIC del HUD la maneja con el ratón. <see cref="SinMusica"/> la apaga.</summary>
		public OpenArsenal.Presentacion.Sonido.Rocola Rocola;
		public bool SinMusica, ConHud;
		/// <summary>Píxeles de la ventana por píxel del juego (el zoom de la cámara): la interfaz mide en píxeles del juego, como la pantalla del exe.</summary>
		/// <summary>Otra pantalla tapa la partida (el cuaderno de fin): el ratón sigue moviendo el cursor, pero sus clics no llegan al mapa ni al HUD.</summary>
		public bool SoloCursor;
		public float Escala = 1;
		/// <summary>Píxeles de la ventana por píxel del mapa (el zoom de la cámara): la selección sobre el mapa mide en ellos, la interfaz en <see cref="Escala"/>.</summary>
		public float EscalaMapa = 1;
		Vector2 RatonUi => raton / Escala;
		CanvasLayer capaUi, capaRatonUi;

		/// <summary>La escala de la interfaz cambió (otro modo de vídeo): las capas de la interfaz y del puntero la toman.</summary>
		public void AplicarEscalaUi(float escala)
		{
			Escala = escala;
			if (capaUi != null)
				capaUi.Scale = new Vector2(escala, escala);
			if (capaRatonUi != null)
				capaRatonUi.Scale = new Vector2(escala, escala);
		}
		Vector2 RatonMapa => raton / EscalaMapa;

		/// <summary>El puntero dentro de los límites del ratón (FUN_00446a3b, en coordenadas de la interfaz) pasados a píxeles: mientras se arrastra
		/// el recuadro no sale de la vista.</summary>
		Vector2 Limitado(Vector2 p)
		{
			var r = ui.Raton;
			if (r.MinX == 0 && r.MinY == 0 && r.MaxX == 0xffff && r.MaxY == 0xffff)
				return p;
			return new Vector2(Mathf.Clamp(p.X, r.MinX * Escala, (r.MaxX + 1) * Escala - 1), Mathf.Clamp(p.Y, r.MinY * Escala, (r.MaxY + 1) * Escala - 1));
		}
		OpenArsenal.Godot.Sonido.ReproductorMp3Godot mp3;

		public InterfazPartida(Partida p, System.Func<OpenArsenal.Presentacion.Sonido.CanalSonidos> sonidos = null)
		{
			partida = p;
			this.sonidos = sonidos;
			cp = new CursorPartida(p);
			entradaBorde = new EntradaBorde { J = this };
			g = new GruposDeControl { JugadorLocal = cp.Local };
			g.PonerCursor = k => cursor = k;
			g.Dominios[0] = CursorPorClase.Mar.Aggregate(0UL, (m, t) => m | 1UL << t);
			g.Dominios[1] = CursorPorClase.Tierra.Aggregate(0UL, (m, t) => m | 1UL << t);
			g.Dominios[2] = Enumerable.Range(0x1d, 10).Concat(Enumerable.Range(0x2d, 10)).Aggregate(0UL, (m, t) => m | 1UL << t);
		}

		public override void _Ready()
		{
			ModoRaton();
			PintorGodot.ArchivoFuentes ??= Datos.V2("graficos/fuentes/arsfonts.pcx");
			var lineas = mensajes = Datos.Mensajes();
			ui.Fuentes = PintorGodot.Fuentes;
			ui.Animar = false;
			ui.Texto = id => id == 0 ? "" : id < lineas.Length ? lineas[id].Split('$')[0] : $"#{id}";
			partida.DecirAviso = DecirAviso;
			if (Juego.BanderasPruebas.Tiene("contacto"))   // pruebas: contacto de todos con todos (la diplomacia lo exige para negociar)
				for (var i = 0; i < partida.Contacto.Length; i++)
					partida.Contacto[i] = (byte)(partida.RegistroDeFin(i % 8).Presente ? 1 : 0);   // solo con campamentos presentes, como el contacto real
			partida.Diplo.Textos = id => id >= 0 && id < lineas.Length ? lineas[id] : "";            // DAT_004ca3f4 (las cartas)
			ui.ColorJugador = (j, t) => PintorGodot.ColorCamps(partida.RegistroDeFin(j & 7).Color, t);   // FUN_0046bb72(color del campamento j, tono)
			partida.Diplo.ColorDe = j => ui.ColorJugador?.Invoke((byte)j, 10) ?? ui.Blanco;            // FUN_0046bb72(j, 10)
			partida.Diplo.AlLocal = m =>   // ~FUN_00411d13; sin la pantalla de partida (sin HUD) no hay dónde abrirla
			{
				if (vistaPartida != null)
					_ = new MailPanel(ui, Diplomacia, m.Tipo, m.De, m.A, m.Param, m.Id, m.Texto);
			};
			var v = ModosVideo.Ancho > 0 ? new Vector2(ModosVideo.AnchoUi, ModosVideo.AltoUi) : GetViewport().GetVisibleRect().Size / Escala;
			ui.AnchoPantalla = (short)v.X;
			ui.AltoPantalla = (short)v.Y;
			ui.Recorte = new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = (short)(v.X - 1), Y1 = (short)(v.Y - 1) };
			var vista = ui.RaizNueva(0x50, 0, 0, 0);   // FUN_0047daa3
			menu = new MenuDelRecuadro(ui, vista) { Enfocada = () => g.Enfocada, Grupos = g, JugadorLocal = cp.Local };
			menu.RangoProduccion = t => (Motor.Datos.Edificios.ProduceDesde[t], Motor.Datos.Edificios.ProduceHasta[t]);
			// FUN_00456aed: el emisor del comando 3 (cantidad) del botón del menú del edificio
			menu.OrdenCantidad = c => (g.Enfocada as ObjetoPartida)?.PonerCantidad(((OpenArsenal.Presentacion.Widgets.Button)c).Texto - 0x22);
			menu.DestruirPorRed = id =>
			{
				if (g.Enfocada is ObjetoPartida w && w.Id == id)
					partida.OrdenDestruirOcupante(w.Ocupante);
				else if (partida.EdificiosPorId.TryGetValue((uint)id, out var grupo))   // el punto de reunión: su grupo
					partida.OrdenDestruir(grupo);
			};
			menu.GrupoEnEdificio = o => o is ObjetoPartida { Edificio: { } e } ? (int?)partida.GrupoDeReunion(e) : null;
			partida.RearmarEdificio = e =>
			{
				if (g.Enfocada is ObjetoPartida { Edificio: { } f } w && f == e)
					AbrirMenu(w);
			};
			partida.AcuseDeEdificio = e =>
			{
				var canal = sonidos?.Invoke();
				GD.Print($"[juego] encargo {e.Encargo} del edificio {e.Tipo}; canal de sonidos {(canal == null ? "no" : "sí")}");
				if (canal == null)
					return;
				if (e.Tipo == 10)
					GD.Print($"[juego] acuse de investigación {e.Encargo}: sonido {canal.AcuseDeInvestigacion(e.Dueno, e.Encargo)}");
				else
					GD.Print($"[juego] acuse del edificio {e.Tipo} (encargo {e.Encargo}): sonido {canal.AcuseDeEdificio(e.Dueno, e.Tipo, e.Encargo != 0xff, e.Trabajos.Leer(10), e.Trabajos.Leer(9))}");
			};
			g.CerrarMenu = menu.Cerrar;
			var opciones = Juego.ConfiguracionJuego.Actual.Bytes;   // DAT_004d35ff (+0x3f): colocando un edificio el minimapa se oculta
			g.OcultarMinimapa = () => { opciones[0x3f] = (byte)Minimapa.Ocultar(opciones[0x3f]); GD.Print("[juego] minimapa oculto"); };
			g.MostrarMinimapa = () => { opciones[0x3f] = (byte)Minimapa.Mostrar(opciones[0x3f]); GD.Print("[juego] minimapa visible"); };
			g.MostrarMinimapa();   // NOTA DEL REMAKE: si el juego se cerró colocando, la configuración se grabó con el minimapa oculto
			partida.RearmarRecuadro = g.RearmarRecuadro;
			partida.RearmarObjeto = o => cp.DeObjeto(o)?.Recuadro();   // la vslot 0x198 del objeto: el menú solo se abre si es del local y el enfocado   // FUN_00461e88: al terminar una investigación del local, 0x198 del enfocado
			menu.PuedeInvestigar = (o, tema) => o is ObjetoPartida { Edificio: { } hq } && partida.PuedeInvestigar(hq, tema);
			menu.Investigado = (dueno, tema) => partida.Investigado(dueno, tema);
			menu.Investigable = (dueno, tema) => dueno < 8 && (partida.Conjunto(false)[dueno] >> tema & 1) != 0;   // DAT_004d40f8: lo investigable, que el editor amplía con FUN_004576e0
			menu.MarcarInvestigado = (dueno, tema) => partida.HacerInvestigable(dueno, tema);   // FUN_00457739 → FUN_004576e0 (la lista de investigación del HQ en el editor)
			cp.Rearmar = AbrirMenu;
			ui.CentrarVista = (x, y) => MoverCamara?.Invoke(new Vector2(x * 24, y * 24));   // FUN_0047aeaf (clic en un mensaje, campamento del editor) → FUN_0047a74f
			g.MenuSeleccion = armar => menu.MenuSeleccion(g, armar);   // ~FUN_00474046
			g.OrdenDeObraPorRed = (t, x, y) =>   // FUN_0040f774 → su receptor FUN_0040f7ad
			{
				if (g.Enfocada is not ObjetoPartida w)
					return;
				if ((byte)t != 0xff && g.Colocando)
					g.TerminarColocar();
				partida.OrdenObraDelJugador(w.Ocupante, t, x, y);
				GD.Print($"[juego] obra {t} en ({x},{y})");
				AbrirMenu(w);   // 0x198
			};
			g.MenuAbierto = () => menu.Opcion4;                        // DAT_004d6678 & 4
			g.FuerzaDe = o => o is ObjetoPartida w ? partida.Fuerza(w.Ocupante) : 0;   // vslot 0x10c
			g.DistanciaEntre = (a, b) => a is ObjetoPartida wa && b is ObjetoPartida wb ? partida.DistanciaEntre(wa.Ocupante, wb.Ocupante) : 0;
			g.EnviarGuia = (o, poner) => { if (o is ObjetoPartida w) partida.EnviarGuia(w.Ocupante, poner); };   // FUN_004223c0 → FUN_0044ded1
			partida.RecuentoGruposDeControl = g.RevisarGuias;                                                   // FUN_00422401
			menu.Patrullar = o => { if (o is ObjetoPartida w) partida.OrdenPatrulla(w.Ocupante); };   // FUN_00456410 → FUN_00456432
			menu.Adentro = o => o is ObjetoPartida w && partida.Adentro.Any(u => u.Movil == w.Ocupante);   // DAT_004c8e48
			var capa = capaUi = new CanvasLayer { Layer = 50, Scale = new Vector2(Escala, Escala) };
			AddChild(capa);
			dibujo = new Capa { Pintar = n =>
			{
				var pg = new PintorGodot(n, ui);
				if (vistaPartida != null)   // la pantalla de partida: los hijos de la raíz (la vista con sus mensajes y el menú, el reloj, los recursos y la barra)
				{
					((Panel)ui.Raiz).DibujarHijos(pg);   // FUN_0047c24e: destruye a los marcados (el aviso que se aceptó) y dibuja a los demás
					Capas.Vaciar(ui);   // el exe vacía las capas en cada cuadro (FUN_00469120); el recuadro de arrastre (capa 7) vive en uiMapa
				}
				else
				{
					menu.Actual?.Dibujar(pg);
				}
			} };
			capa.AddChild(dibujo);
			// el recuadro de arrastre (capa 7) mide en píxeles del mapa, no de la interfaz: su capa propia con la escala del mapa, sobre la interfaz
			var capaMapa = new CanvasLayer { Layer = 51, Scale = new Vector2(EscalaMapa, EscalaMapa) };
			AddChild(capaMapa);
			dibujoMapa = new Capa { Pintar = n =>
			{
				var pm = new PintorGodot(n, uiMapa);
				foreach (var r in uiMapa.Capas[7].OfType<Bar>().ToList())
					r.Dibujar(pm);
				Capas.Vaciar(uiMapa);
			} };
			capaMapa.AddChild(dibujoMapa);
			var capaLat = new CanvasLayer { Layer = 55 };
			AddChild(capaLat);
			dibujoLat = new Capa { Pintar = n => { if (Editor) uiLat.Raiz.Dibujar(new PintorGodot(n, uiLat)); } };
			capaLat.AddChild(dibujoLat);
			var capaRaton = capaRatonUi = new CanvasLayer { Layer = 100, Scale = new Vector2(Escala, Escala) };
			AddChild(capaRaton);
			sprite = new Sprite2D();
			capaRaton.AddChild(sprite);
		}

		/// <summary>La vslot 0x198 de cada clase: unidad, casa (0), HQ (10), plataforma y mina (11, 12) o el resto de los edificios.</summary>
		void AbrirMenu(ObjetoPartida w)
		{
			if (w.EsUnidad && w.Tipo == 0)   // la 0x198 del Bulldozer (vtable 0x4a6270): FUN_004575ba
				menu.MenuBulldozer(w);
			else if (w.EsUnidad && w.Tipo is 25 or 26 or 28)   // la 0x198 del Transport, del Carrier y del Hovercraft (vtables 0x49eef4, 0x49ea58, 0x49e11c): FUN_004572d2
				menu.MenuTransporte(w);
			else if (w.EsUnidad)
				menu.MenuUnidad(w, (int)RatonUi.X, (int)RatonUi.Y);
			else
				switch (w.Tipo)
				{
					case 0: menu.MenuCasa(w); break;
					case 10: menu.MenuInvestigacion(w); break;
					case 11 or 12: menu.MenuSoloDestruir(w); break;
					default: menu.MenuEdificio(w); break;
				}
		}

		/// <summary>FUN_0044364d: el texto del aviso (el de su id en messages.eng, o el propio de un mensaje de texto) hasta el primer «$» entra al
		/// registro de mensajes (FUN_00443003: gris claro DAT_004d399c, o su color, con su celda) y cada «$n» que sigue va a la cola de voces
		/// (FUN_004438e5, FUN_00471999 = atoi).</summary>
		void DecirAviso(Partida.Aviso a)
		{
			var texto = a.Texto ?? (a.Id >= 0 && a.Id < mensajes.Length ? mensajes[a.Id] : "");
			var partes = texto.Split('$');
			if (System.Environment.GetEnvironmentVariable("OPENARSENAL_LOG_SONIDO") == "1")
				GD.Print($"[sonido] u={Time.GetUnixTimeFromSystem():F3} texto-aviso=«{partes[0]}» voces={string.Join(",", partes.Skip(1))}");
			Hud.AgregarMensaje(ui, partes[0], a.Texto != null ? a.Color : ui.GrisClaro, (ushort)a.Lugar, 0xffff);
			var voces = sonidos?.Invoke()?.Mezclador;
			for (var i = 1; i < partes.Length && partes[i].Length != 0; i++)
				voces?.Voces.Add((ushort)(int.TryParse(partes[i].Trim(), out var n) ? n : 0));
		}

		internal (int X, int Y) CeldaBajo()
		{
			var w = GetCanvasTransform().AffineInverse() * raton;
			return (((int)(w.X / 24) % partida.Mundo.Ancho + partida.Mundo.Ancho) % partida.Mundo.Ancho,
				((int)(w.Y / 24) % partida.Mundo.Alto + partida.Mundo.Alto) % partida.Mundo.Alto);
		}

		bool EnMenu() => menu.Actual != null && RatonUi.X >= menu.Actual.X0 && RatonUi.X <= menu.Actual.X1 && RatonUi.Y >= menu.Actual.Y0 && RatonUi.Y <= menu.Actual.Y1;

		/// <summary>¿El ratón está sobre un widget de la pantalla de partida fuera de la vista (reloj, recursos, la barra o una carpeta abierta)? Entonces el clic es
		/// del widget y no llega al mapa.</summary>
		bool EnPantalla()
		{
			if (vistaPartida == null)
				return false;
			// FUN_0047d998: el clic es del widget que devuelve la vslot 0xd8 de la raíz (el último hijo bajo el ratón, la carpeta abierta con su pestaña
			// incluida); solo llega al mapa si ese widget es la vista de la partida o algo que cuelga de ella. Un modal se queda todos los clics.
			if (ui.Modal != null)
				return true;
			var tocado = ui.Raiz.Tocar();
			for (Win w = tocado; w != null; w = w.Padre)
			{
				if (w is MailPanel)   // las cartas de la diplomacia cuelgan de la vista, pero el clic sobre una carta es de ella y no del mapa ni del minimapa
					return true;
				if (w == vistaPartida)
					return false;
			}
			return tocado != null && tocado != ui.Raiz;
		}

		/// <summary>Diagnóstico: el widget de la pantalla de partida bajo el ratón (el que se queda el clic), o «mapa».</summary>
		string WidgetBajo()
		{
			if (vistaPartida == null)
				return "mapa";
			int x = (int)RatonUi.X, y = (int)RatonUi.Y;
			bool Dentro(Win w) => (w.Estado & 0x10) == 0 && w.X0 <= x && x <= w.X1 && w.Y0 <= y && y <= w.Y1;
			string Sobre(Panel p, int nivel)
			{
				foreach (var w in p.Hijos.Valores())
				{
					if (w == vistaPartida)
						continue;
					if (Dentro(w))
						return $"{w.GetType().Name} id {w.Id:x} {w.X0},{w.Y0}-{w.X1},{w.Y1}";
					if (nivel < 3 && w is Panel hijo && Sobre(hijo, nivel + 1) is { } r)
						return r;
				}

				return null;
			}

			return Sobre((Panel)ui.Raiz, 0) ?? "mapa";
		}

		Minimapa.Marco MarcoMinimapa => datosPantalla?.Marco ?? new Minimapa.Marco(0, 0, -1, -1, 0, 0);

		/// <summary>FUN_004739d8, primera prueba: el ratón sobre el minimapa visible (opciones DAT_004d35ff = byte 0x3f de la configuración).</summary>
		bool SobreMinimapa() => vistaPartida != null && Minimapa.RatonEncima(Juego.ConfiguracionJuego.Actual.Bytes[0x3f], MarcoMinimapa, (int)RatonUi.X, (int)RatonUi.Y);

		void Actualizar()
		{
			var teclas = (int)Teclas();   // DAT_004c93f8: 3 mayúsculas (agregar o quitar de la selección), 0xc control (girar), 0x30 alt
			cp.Shift = (teclas & 3) != 0;
			g.CursorDelMapa(SobreMinimapa(), CeldaBajo(), menu.PoniendoReunion, teclas, cp);
		}

		/// <summary>El ratón en el borde de la pantalla (DAT_004c835a &amp; 2): manda su flecha y la vista no atiende el clic.</summary>
		bool EnElBorde => (entradaBorde.OpcionesPartida & 2) != 0;

		bool SobreElMapa => !EnElBorde && !EnPantalla() && !EnMenu() && !EnLateral();

		/// <summary>FUN_004748de, el clic de la vista (vslot 0x100, GameView.Clic): cada cuadro con un botón abajo desde que se pulsó sobre ella, y el cuadro en que se
		/// suelta. En el editor el clic lo lleva <see cref="EditorBoton"/>.</summary>
		void ClicDeLaVista()
		{
			if (Editor || SoloCursor)
				return;
			g.ClicEnVista((int)Teclas(), ui.Raton.Palabra, cursor, false, EnElBorde, (Juego.ConfiguracionJuego.Actual.Bytes[0x41] & 2) != 0, MarcoMinimapa,   // Keep Focus = DAT_004d3601 & 2
				(int)RatonUi.X, (int)RatonUi.Y, partida.Mundo.Ancho * 24, partida.Mundo.Alto * 24, new Acciones { J = this });
		}

		/// <summary>FUN_00474b6d, el ratón sobre la vista (vslot 0x108, GameView.Encima), cada cuadro: sin botones, el cursor del mapa (la unidad o la cámara se mueven
		/// aunque el ratón no); colocando un edificio, lo pone al pulsar el izquierdo y lo deja con el derecho.</summary>
		void RatonSobreLaVista()
		{
			if (Editor || SoloCursor || !ratonVisto)
				return;
			var pincelDeTerreno = false;
			g.SoltarEnMapa((int)Teclas(), ui.Raton.Palabra, false, ref pincelDeTerreno, cp.Local, (uint)partida.Finanzas[cp.Local & 7],
				t => OpenArsenal.Motor.Datos.Edificios.Costo[t], new Suelta { J = this });
		}

		bool ArrastraEnElEditor => cursor is 3 or 0x19 && Input.IsMouseButtonPressed(MouseButton.Left);

		double efectosEditor;

		public override void _Input(InputEvent e)
		{
			switch (e)
			{
				case InputEventKey { Pressed: true, Echo: false } kk when Editor:
					TeclaEditor(kk.Keycode);
					break;
				case InputEventKey { Pressed: true, Keycode: >= Key.Kp1 and <= Key.Kp9 } kn when !Editor && ui.Foco == null && CantidadPorNumpad((int)(kn.Keycode - Key.Kp0)):
					break;
				case InputEventKey kp when !Editor:
					if (ui.Teclado == null) { ui.Teclado = new Teclado(ui); Juego.BloqueosTeclado.Aplicar(ui.Teclado); }
					TeclasGodot.Recibir(ui.Teclado, kp, ui.Foco != null);
					break;
				case InputEventMouseMotion m:
					raton = Limitado(m.Position);
					ratonVisto = true;
					(ui.Raton.CrudoX, ui.Raton.CrudoY) = ((short)RatonUi.X, (short)RatonUi.Y);
					if (Editor)
						(uiLat.Raton.CrudoX, uiLat.Raton.CrudoY) = RatonLat();
					if (SoloCursor)
						cursor = 1;   // la flecha
					else if (Editor && !ArrastraEnElEditor && SobreElMapa)
						Actualizar();
					if (pintando)
						PintarBrocha(Input.IsMouseButtonPressed(MouseButton.Left));
					break;
				case InputEventMouseButton when SoloCursor:
					break;   // con otra pantalla encima (el cuaderno de fin) el ratón solo mueve el cursor
				case InputEventMouseButton b:
					raton = Limitado(b.Position);
					(ui.Raton.CrudoX, ui.Raton.CrudoY) = ((short)RatonUi.X, (short)RatonUi.Y);
					RatonGodot.Boton(ui.Raton, b);
					if (Editor)
					{
						RatonGodot.Boton(uiLat.Raton, b);
						(uiLat.Raton.CrudoX, uiLat.Raton.CrudoY) = RatonLat();
					}

					if (Editor && b.ButtonIndex is (MouseButton.Left or MouseButton.Right) && !EnMenu() && !EnLateral() && !EnPantalla())
					{
						if (EditorOcupa(Teclas()) || pintando)
							EditorBoton(b, Teclas());
						else
							ClicLibreDelEditor(b);
					}
					break;
			}
		}

		/// <summary>Selecciona por id como el clic (GruposDeControl.Seleccionar), para las capturas de un objeto que se mueve.</summary>
		public void Seleccionar(uint id, int grupo = -1)
		{
			g.JugadorLocal = cp.Local;
			if (cp.PorId(id) is { } w)
			{
				g.Seleccionar(w);
				if (grupo >= 0)
					g.Asignar((byte)grupo);
				GD.Print($"[juego] seleccionada {w.Tipo} dueño {w.Dueno} (local {cp.Local}) grupo {w.Grupo}; recuadro {(menu.Actual != null ? "abierto" : "cerrado")}");
			}
			else
				GD.Print($"[juego] no hay objeto {id}");
		}

		/// <summary>Tras cada tick: FUN_00473824 para los objetos que entraron a un edificio o salieron del juego (Partida.SalenDeLaSeleccion).</summary>
		public void AlTick()
		{
			var antes = g.Seleccion.Count;
			foreach (var o in partida.SalenObjetosDeLaSeleccion)
				if (cp.DeObjeto(o) is { } w)
				{
					var grupoAntes = w.Grupo;
					g.Quitar(w);
					if (g.Seleccion.Count != antes || grupoAntes != w.Grupo)
						GD.Print($"[juego] sale {w.Tipo}: grupo {grupoAntes} → {w.Grupo}, marcada {w.Marcada}");
				}
			if (g.Seleccion.Count != antes)
				GD.Print($"[juego] salen de la selección {antes - g.Seleccion.Count} (ids {string.Join(",", partida.SalenDeLaSeleccion)}); quedan {g.Seleccion.Count}");
		}

		T AddChildRet<T>(T n) where T : Node { GetParent().AddChild(n); return n; }

		public override void _ExitTree() => Rocola?.Cerrar();

		DisplayServer.WindowMode modoVentana = (DisplayServer.WindowMode)(-1);

		/// <summary>En pantalla completa el ratón no sale de la pantalla, como en el exe (el borde, FUN_0041ea1a, se alcanza); en ventana (NOTA DEL REMAKE:
		/// el exe solo corre a pantalla completa) se oculta sobre el juego pero sale libre a las demás ventanas.</summary>
		void ModoRaton()
		{
			var m = DisplayServer.WindowGetMode();
			if (m == modoVentana)
				return;
			modoVentana = m;
			ModosVideo.Raton(GetWindow());
		}

		readonly RelojInterfaz relojUi = new();
		bool rocolaArmada;

		/// <summary>FUN_004715e3 para la interfaz de la partida (la del editor incluida): los pulsos de animación y de parpadeo y las centésimas del cuadro.</summary>
		void RelojDeLaInterfaz(double delta)
		{
			relojUi.Cuadro(delta, ui, uiLat);
			(ui.Fuentes.RelojArcoiris, ui.Fuentes.Parpadeo) = (relojUi.Pulsos.PulsoParpadeo, relojUi.Pulsos.Fase5e);
			ConectarSonido();
		}

		/// <summary>El mezclador de la partida en la interfaz (los sonidos de los paneles, los botones y las teclas, y los volúmenes) y la rocola sobre él. La
		/// partida arma el sonido después de crear esta interfaz y antes de su pantalla.</summary>
		void ConectarSonido()
		{
			ui.Mezclador ??= sonidos?.Invoke()?.Mezclador;
			if (uiLat != null)
				uiLat.Mezclador ??= ui.Mezclador;
			if (rocolaArmada || SinMusica)
				return;
			rocolaArmada = true;
			ArmarRocola();
		}

		ProbarHud arnesHud;

		public override void _Process(double delta)
		{
			if (arnesHud == null && OpenArsenal.Godot.Juego.BanderasPruebas.Texto("botones") == "hud")
				arnesHud = new ProbarHud(ui, () => GetTree().Quit());
			arnesHud?.Cuadro();
			RelojDeLaInterfaz(delta);
			ModoRaton();
			TeclasDeLaPartida();
			if (SoloCursor)
				ui.Raton.CrudoBotones = 0;
			if (Editor && ratonVisto && vistaPartida != null && !g.Colocando && SobreElMapa
			    && !Input.IsMouseButtonPressed(MouseButton.Left) && !Input.IsMouseButtonPressed(MouseButton.Right))
				Actualizar();
			BordeDeLaVista();
			if (Editor && ArrastraEnElEditor)   // en cada cuadro con el botón abajo, se mueva o no el ratón: el recuadro y el minimapa
				g.ClicEnVista(0, 0x201, cursor, false, false, false, MarcoMinimapa, (int)RatonUi.X, (int)RatonUi.Y, partida.Mundo.Ancho * 24, partida.Mundo.Alto * 24,
					new Acciones { J = this });
			if (diagCamara && CentroCamara != null && CentroCamara() is var cc && cc != ultimoCentro)   // [pruebas] diag_camara: registra cada cambio de la cámara
			{
				ultimoCentro = cc;
				GD.Print($"[cam] centro {cc.X:0},{cc.Y:0} · ratón {raton.X:0},{raton.Y:0} · cursor {cursor}");
			}

			if (g.Colocando && g.EnMano >= 0)   // PutBuildShape (FUN_00458af2): la huella bajo el ratón, en el editor y en la partida
			{
				huella ??= AddChildRet(new CapaHuella(new Banco("sprites")));
				var c = CeldaBajo();
				var bajo = (GetCanvasTransform().AffineInverse() * raton / 24).Floor();   // sin envolver: la copia del mundo que se ve
				var costo = OpenArsenal.Motor.Datos.Edificios.Costo[g.EnMano];
				var finanzas = Editor ? costo : (uint)partida.Finanzas[cp.Local & 7];
				huella.Visible = true;
				huella.Mostrar(OpenArsenal.Motor.Datos.Edificios.Huella[g.EnMano], c.X, c.Y, finanzas, costo,
					(dx, dy) => Partida.CeldaDeHuella(partida.Mundo, g.EnMano, partida.VarianteDeCosta(g.EnMano, c.X, c.Y),
						c.X, c.Y, dx, dy, OpenArsenal.Motor.Datos.Edificios.Huella[g.EnMano] - 1));
				huella.Position = (bajo - new Vector2(c.X, c.Y)) * 24;
			}
			else if (huella != null)
				huella.Visible = false;

			if (Editor)
			{
				rotulo.Visible = AyudaDeEditor;   // la línea de teclas no es del exe: solo con [pruebas] ayuda_editor de remake.cfg
				rotulo.Text = $"EDITOR · {(g.Colocando ? $"colocando tipo {g.EnMano}" : pincel ? $"pincel, baldosa {Medio}" : "libre")} · H F U S A R T B O P Q M edificios · Ctrl/Alt+clic brocha · +/− baldosa · Esc";
				var ciudad = System.Text.Encoding.Latin1.GetString(datosLat.Ciudad).Split('\0')[0];   // «City Name» (InputBox edita el arreglo en su sitio)
				if (ciudad != partida.CiudadDeCampamento(partida.Local))
					partida.FijarCiudad(partida.Local, ciudad);
				if (alRehacerEn != 0 && cuadro >= alRehacerEn)
				{
					alRehacerEn = 0;
					Rehacer();
				}

				DebugCadaCuadro?.Invoke();
				if (cuadro % 8 == 0 && cuadro / 8 - 1 < GuionEditor.Count && cuadro / 8 >= 1)
					PasoEditor(GuionEditor[cuadro / 8 - 1]);
			}

			if (Medio is { } baldosa)
			{
				if (putMedia == null)
					GetParent().AddChild(putMedia = new CapaPutMedia(partida.Mundo.Clima));
				var cm = CeldaBajo();
				putMedia.Colocar(cm, baldosa);
				putMedia.Position = ((GetCanvasTransform().AffineInverse() * raton / 24).Floor() - new Vector2(cm.X, cm.Y)) * 24;   // la copia del mundo que se ve
			}

			g.JugadorLocal = cp.Local;   // --humano se aplica después de crear el nodo
			cuadro++;
			if (Rocola != null)
			{
				var u = Editor ? uiLat : ui;   // la rocola vive en la interfaz de su HUD
				Rocola.Tick();
			}

			ui.Cuadro(relojUi.Centesimas);
			CuadroDelManejador();
			CuadroPausa();
			if (filtroProfundidad == null)   // bajo la pausa (93) y el oscurecimiento (94): los fundidos del exe en 8 bits mueven la paleta ya puesta
				GetParent().AddChild(filtroProfundidad = new FiltroProfundidad(92));
			filtroProfundidad.Actualizar(new[] { "0_irland", "1_winter", "2_sahara" }[partida.Mundo.Clima]);   // FUN_0043f1b0: la paleta del clima
			if (Editor)
			{
				// el bucle del exe (FUN_0041f223) corre el tick entero a cada pulso también con el editor (DAT_004d6678 & 8): sin él, los efectos, los escombros de bajar
				// terreno y sus estelas no caducan, se guardan en el .map y al cargarlo se ven eternos
				efectosEditor = System.Math.Min(efectosEditor + delta, 0.2);   // a lo sumo cuatro pulsos por cuadro
				while (efectosEditor >= 0.05)
				{
					efectosEditor -= 0.05;
					partida.Tick();
				}

				capaUi.Layer = CarpetaAbierta().HasValue ? 56 : 50;   // la carpeta abierta (SYSTEM: NEW, LOAD, QUIT) sale por encima de los paneles del editor, que la tapaban
				(uiLat.Raton.CrudoX, uiLat.Raton.CrudoY) = RatonLat();
				uiLat.Cuadro(relojUi.Centesimas);
				dibujoLat.QueueRedraw();
			}

			if (cuadro == pulsarEn)
				Input.ParseInputEvent(new InputEventMouseButton { Position = soltarPos, GlobalPosition = soltarPos, ButtonIndex = MouseButton.Left, Pressed = true });
			if (cuadro == soltarEn)
				Input.ParseInputEvent(new InputEventMouseButton { Position = soltarPos, GlobalPosition = soltarPos, ButtonIndex = MouseButton.Left, Pressed = false });
			if (cuadro % 8 == 0 && cuadro / 8 - 1 < Guion.Count && cuadro / 8 >= 1)
				Simular(Guion[cuadro / 8 - 1].Pos, Guion[cuadro / 8 - 1].Clic);
			// FUN_00446a8b: el cuadro del cursor avanza cada tantas centésimas como diga su tabla (Raton.Leer, en ui.Cuadro)
			var s = bancoRaton.Sprite((EnLateral() ? uiLat : ui).Raton.CursorCuadro, 0, 0, null);
			sprite.Texture = s.Texture;
			sprite.RegionEnabled = true;
			sprite.RegionRect = s.RegionRect;
			sprite.Centered = false;
			sprite.Position = RatonUi + s.Position;
			s.Free();
			dibujo.QueueRedraw();
			dibujoMapa.QueueRedraw();
		}

		/// <summary>Para las capturas sin ratón físico: lleva el ratón (y opcionalmente un clic) por los mismos eventos que el real.</summary>
		public void Simular(Vector2 pos, bool clic)
		{
			Input.ParseInputEvent(new InputEventMouseMotion { Position = pos, GlobalPosition = pos });
			if (clic)
			{
				(pulsarEn, soltarEn, soltarPos) = (cuadro + 2, cuadro + 5, pos);
			}
		}
	}
}
