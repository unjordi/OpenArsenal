using System.Linq;
using Godot;
using OpenArsenal.Godot.Juego;
using OpenArsenal.Presentacion.Widgets;
using Button = OpenArsenal.Presentacion.Widgets.Button;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La pantalla de partida (FUN_004797c7, <see cref="PantallaPartida.Armar"/>) en la interfaz del jugador con los datos de la partida
	/// del Motor y de la configuración (<see cref="ConfiguracionJuego"/>), y el cambio de resolución de «Display Size» (FUN_00475290 →
	/// FUN_0047aef9).</summary>
	public partial class InterfazPartida
	{
		/// <summary>FUN_0047aef9 tras fijar el modo: la vista recoloca el minimapa (FUN_0047a842) y recentra en el centro de antes
		/// (FUN_0047a74f); el argumento es ese centro en px del mundo.</summary>
		public System.Action<Vector2> AlCambiarModo;

		/// <summary>La vista de la partida (GameView 0x1d) de la última pantalla armada.</summary>
		GameView vistaPartida;

		sealed class DatosPantalla : IPantallaPartida, IRocola, IDatosReloj
		{
			public InterfazPartida J;
			public Presentacion.Vista.Minimapa.Marco Marco;
			Motor.Partida P => J.partida;
			static byte[] C => ConfiguracionJuego.Actual.Bytes;
			short W => ModosVideo.AnchoUi;
			short H => ModosVideo.AltoUi;

			// FUN_0047a842: la vista ocupa el ancho y el alto menos la barra de 24; la lista de mensajes llega hasta el minimapa (DAT_004ca486)
			public (short X, short Y, short Ancho, short Alto) VistaRect => (0, 0, W, (short)(H - 0x18));
			public short DerechaVista => (short)(W - 1);
			public short AltoJuego => (short)Marco.Y0;
			public (short X, short YVista, short Ancho) Vista => (0, (short)(H - 0x18 - 1), W);
			public IDatosReloj Reloj => this;
			public IDatosSuministro Suministro => new BarraRecursos.Datos { P = P };
			/// <summary>FUN_00456493: la vslot 0x198 de la enfocada (DAT_004d6674) rearma su recuadro. FUN_0042235f (rehacer los grupos desde el +0x50 de
			/// cada unidad) no hace falta: los grupos viven en GruposDeControl y no se borran al rearmar.</summary>
			public void AlTerminar()
			{
				if (J.g.Enfocada is Presentacion.SeleccionDelJugador.ObjetoPartida w)
					J.AbrirMenu(w);
			}

			// la partida de un jugador (FUN_0044f772 y el arranque local: DAT_004d3428 = 0x10, DAT_004d342a = 1; DAT_004d6678 = 0 fuera del editor)
			public byte Opciones => 0x10;
			public byte Pantalla => J.pruebaDelEditor ? (byte)0x10 : (byte)0;   // DAT_004d6678: 0x10 tras TEST GAME del editor (el panel del observador)
			public byte Modo => 1;
			public bool MiniMapa => false;   // DAT_004d673c: la perspectiva, apagada en el V2.0D
			public (bool, bool, bool) Radares => (true, true, true);   // DAT_004c9178/80/88: NOTA DEL REMAKE, Godot pinta las cuatro profundidades; el exe las pone con la prueba de color de FUN_00421bb1 (200 cuadros a 640 × 480 por profundidad, desde FUN_00409333 tras FUN_00421daa) y FUN_00421d34 elige entre ellas, así que aquí todas salen disponibles y no hay profundidad que elegir
			public int Radar => C[0x94];
			public byte Sonido => C[0x3f];
			public byte Velocidad => C[0x3d];
			public byte Reparacion => C[0x89];
			public byte Opciones3601 => C[0x41];
			public ushort OpcionesPartida => (ushort)((P.ServiciosAliados ? 0x800 : 0) | (P.OpcionNivelLocal ? 0x100 : 0));   // DAT_004c835a/5b
			public byte[] Volumenes => new[] { C[0x42], C[0x43], J.Rocola?.Volumen ?? C[0x86], C[0x87], C[0x88] };
			public IGruposControl Grupos => J.g;
			public System.Collections.Generic.IReadOnlyList<ModoVideo> Modos => ModosVideo.Lista;
			public bool? PantallaCompleta => J.GetWindow().Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
			public System.Action<Button> AlternarPantallaCompleta => _ => J.AlternarPantallaCompleta();
			public IRocola Rocola => this;

			public System.Action<Button> Accion(uint f) => f switch
			{
				0x00475290 => b => { if (b is VideoResBtn r) J.CambiarModo(r.Modo.Ancho, r.Modo.Alto); },   // «Display Size»
				0x00474e27 => _ => Presentacion.Widgets.Opciones.AlternarSonido(J.ui, Op),                 // Mini Map: «Hidden»
				0x00443fa6 => _ => Presentacion.Widgets.Opciones.AlternarMinimapa(Op, 2),                 // Mini Map: «Radar Mode»
				0x00443fba => _ => Presentacion.Widgets.Opciones.AlternarMinimapa(Op, 8),                 // Mini Map: «Territories»
				0x00474e57 => _ => Presentacion.Widgets.Opciones.Perspectiva(J.ui, Op),                   // «Deep View»
				0x0047783a => _ => J.CambiarProfundidad(1),                          // FUN_0047783a: 256 / 65536 colores, 24 y 32 bits (FUN_0047af67)
				0x00477843 => _ => { if (!Op.Bloqueado) J.CambiarProfundidad(2); },   // FUN_00477843: FUN_0047af67(2) salvo el bloqueo de versión (FUN_00475c46)
				0x00477855 => _ => { if (!Op.Bloqueado) J.CambiarProfundidad(3); },   // FUN_00477855: FUN_0047af67(3) salvo el bloqueo de versión (FUN_00475c46)
				0x00477867 => _ => { if (!Op.Bloqueado) J.CambiarProfundidad(4); },   // FUN_00477867: FUN_0047af67(4) salvo el bloqueo de versión (FUN_00475c46)
				0x00474fab => b => Presentacion.Widgets.Opciones.Reparacion(Op, b.Texto),                 // «Go Repair»
				0x00474f90 => b => OkPanel.Pregunta(J.ui, System.Text.Encoding.Latin1.GetBytes(J.ui.Texto(0x37e) + "\0"), () =>   // «Trainer Mode»: FUN_00474f90 pregunta y el sí es FUN_00474f54
				{
					P.OpcionNivelLocal = true;                                       // DAT_004c835b |= 1
					Hud.AgregarMensaje(J.ui, J.ui.Texto(0x37d), J.ui.Azul, 0xffff);  // «Trainer ON» (FUN_00443064 con DAT_004d3cb8)
					b.Estado |= 0x100;
				}, null),
				0x00474ecf => _ => Presentacion.Widgets.Opciones.Alternar3601Bit2(J.ui, Op, 0xffff),     // «Keep Focus»
				0x00474f43 => _ => Presentacion.Widgets.Opciones.Alternar3601(Op),                        // «Refuel allies»
				0x00474ddc => b => Presentacion.Widgets.Opciones.VelocidadDesdeRadio(Op, (byte)b.Texto),  // la velocidad del radio
				// la carpeta de diplomacia: el compositor (FUN_0041285b) con su título, el texto (DAT_004ca3f4 + n·4) y el filtro de cada botón
				0x004162d0 => _ => J.Diplomacia.Componer(0x17d, 0x187),   // guerra
				0x004162fd => _ => J.Diplomacia.Componer(0x17e, 0x188),   // alto el fuego
				0x0041632a => _ => J.Diplomacia.Componer(0x17f, 0x189),   // alianza
				0x00416357 => _ => J.Diplomacia.Componer(0x181, 0x18a),   // pedir ataque
				0x00416384 => _ => J.Diplomacia.Componer(0x180, 0x18b),   // romper alianza
				0x004163b1 => _ => J.Diplomacia.Componer(0x21c, 0),       // regalar recursos
				0x004163da => _ => J.Diplomacia.Componer(0x182, 0),       // ceder territorio
				0x00475e0e => _ => PantallaAyuda.Abrir(J.ui, new AyudaArchivos(J.Editor)),   // «HELP»
				0x00475d9f => _ => J.VolverAlEditor(),   // el botón 0xf7 de la carpeta SYSTEM tras TEST GAME: de vuelta al editor
				0x00475d26 => _ => Presentacion.Widgets.Guardar.Rapido(J.ui, J.Guardado, J.Guardado),   // «Guardar»
				0x00475cf9 => _ => Presentacion.Widgets.Guardar.Como(J.ui, J.Guardado, J.Guardado),     // «Guardar como»
				0x00475822 => _ => new OpenArsenal.Godot.Fin.EjecutorFlujoFin().Paso(24, () => OkPanel.Pregunta(J.ui, System.Text.Encoding.Latin1.GetBytes(J.ui.Texto(0x2eb) + "\0"), () => { if (J.Editor) J.VolverAlMenu?.Invoke(); else P.Terminada = true; }, null)).Ejecutar("FUN_00475822", OpenArsenal.Motor.Partida.PreguntarSalir()),   // salir (FUN_0044dfba)
				0x0046adf1 => _ => J.Rocola?.Detener(),   // la carpeta MUSIC: parar, tocar, pausa, siguiente y buscar
				0x0046ae2a => _ => J.Rocola?.Tocar(),
				0x0046ae12 => _ => J.Rocola?.Pausar(),
				0x0046adac => _ => J.Rocola?.Siguiente(),
				0x0046abea => _ => J.Rocola?.AbrirExplorador(OpenArsenal.Godot.Sonido.ArchivosRocolaGodot.CarpetaMusica),
				_ => null,
			};

			/// <summary>El potenciómetro de la música (FUN_0047524c): el volumen de la rocola; a 0 la detiene.</summary>
			public System.Action<int> AlCambiar(uint f) => f switch
			{
				0x004751f5 => v => Presentacion.Widgets.Opciones.VolumenLinea0(Op, (byte)v),
				0x0047520c => v => Presentacion.Widgets.Opciones.VolumenLinea1(J.ui, Op, (byte)v),
				0x0047524c => v => { if (J.ui.Mezclador != null) Presentacion.Widgets.Opciones.VolumenMusica(J.ui.Mezclador, Op, v); else { Op.VolumenMusica = (byte)v; Op.VolumenRocola(v); if (v == 0) Op.DetenerRocola(); } },
				0x0047526f => v => { C[0x87] = (byte)v; if (J.ui.Mezclador != null) Presentacion.Widgets.Opciones.VolumenVoz(J.ui.Mezclador, v); },
				0x0047522b => v => { C[0x88] = (byte)v; if (J.ui.Mezclador != null) Presentacion.Widgets.Opciones.VolumenEfectos(J.ui.Mezclador, v); },
				_ => null,
			};

			OpcionesGodot op;
			OpcionesGodot Op => op ??= new OpcionesGodot { J = J };
			/// <summary>FUN_004764bf (Pantalla &amp; 0x10): el panel del observador con su Auto Player en la vista de la partida; los del editor (FUN_00476f3b, FUN_00476724) los arma
			/// InterfazPartida.EntrarEditor sobre uiLat.</summary>
			public void Laterales(uint f)
			{
				if (f == 0x004764bf && J.datosLat != null)
					PanelesLaterales.Observador(J.ui, (Panel)J.ui.Raiz, J.datosLat);
			}
			/// <summary>FUN_00474df5 (+ / −): la velocidad sube o baja.</summary>
			public void CambiarVelocidad(bool subir) => Presentacion.Widgets.Opciones.Velocidad(Op, subir);

			// IRocola
			public bool Sonando => J.Rocola?.Sonando ?? false;
			public bool EnPausa => J.Rocola?.EnPausa ?? false;
			public string Marquesina(int ancho, byte fuente) => J.Rocola?.TextoMarquesina(ancho, fuente);
			public ListaExe<Presentacion.Sonido.CancionObj> Canciones => J.Rocola?.Lista;

			// IDatosReloj: el reloj de la partida (NOTA DEL REMAKE: sale de los ticks) y el registro de poder DAT_004c8758 + 0x68·campamento
			public (ushort Horas, ushort Minutos, ushort Segundos) Hora
			{
				get { var s = P.SegundosDeJuego; return ((ushort)(s / 3600), (ushort)(s / 60 % 60), (ushort)(s % 60)); }
			}

			public byte Local => (byte)(P.Humano < 0 ? 0 : P.Humano);
			public int Registro(int c, int d) => d switch
			{
				0 => P.Nivel[c & 7], 4 => P.Puesto[c & 7], 8 => P.Poder[c & 7], 0xc => P.CuentaUnidades[c & 7], 0x10 => P.CuentaEdificios[c & 7],
				0x14 => P.Territorio?.Cuenta(c & 7) ?? 0, 0x18 => P.Puntos[c & 7], _ => 0,
			};

			public int Cuenta => P.PuntosPendientes;   // DAT_004c9144
			public (short X, short Y) CeldaRaton() { var (x, y) = J.CeldaBajo(); return ((short)x, (short)y); }
		}

		DatosPantalla datosPantalla;
		DiplomaciaGodot diplomacia;
		internal DiplomaciaGodot Diplomacia => diplomacia ??= new DiplomaciaGodot { J = this };

		/// <summary>La ventana de diplomacia del jugador (presentacion/Widgets/Diplomacia.cs) sobre la diplomacia del Motor: lo que manda el
		/// local entra a la cola de la CPU (FUN_0041609d → Partida.EnviarDelJugador / AceptarDelJugador / RechazarDelJugador).</summary>
		internal sealed class DiplomaciaGodot : IDiplomaciaPanel
		{
			public InterfazPartida J;
			Motor.Partida P => J.partida;
			Motor.Archivos.Jugador[] jugadores;
			Motor.Archivos.Jugador Jug(int j) => (jugadores ??= P.ComoEscenario().Jugadores.ToArray()).FirstOrDefault(x => x.Indice == j);

			/// <summary>FUN_004162d0…FUN_004163da: abre el compositor (FUN_0041285b) con el título, su texto (0 = ninguno) y el filtro del
			/// botón (Partida.ObjetivosDelPanel = Logica.Diplomacia.Panel.EsObjetivo).</summary>
			public void Componer(ushort titulo, ushort texto)
			{
				var objetivos = P.ObjetivosDelPanel(titulo);
				new DealPanel(J.ui, this, titulo, texto == 0 ? "" : J.ui.Texto(texto), (_, j) => objetivos.Contains(j));
			}

			public byte Local => J.cp.Local;
			public Panel Vista => J.vistaPartida;
			public byte Campamento(int j, int o) => Jug(j) is not { } x ? (byte)0 : (byte)(o switch { 2 => x.Color, 3 => x.Nacion, 4 => x.Comandante, 5 => x.BaseNombres, _ => 0 });
			public uint Recurso(int o) => (uint)(o switch { 0x2c => P.Finanzas, 0x30 => P.Metal, _ => P.Combustible })[Local & 7];
			public string Nombre(int j) => P.Diplo.NombreDe(j);
			public string Jefe(int j) => P.CiudadDe[j & 7] ?? "";
			public bool Contacto(int j) => P.Contacto[Local * 8 + (j & 7)] != 0;
			public bool Fuera(int j) => P.Diplo.Derrotado(j);   // FUN_00410f89 (bit 2 del registro +0x4c), lo que mira FlagColorBtn; FUN_00410f9e (Vivo) añade que el campamento esté presente
			public bool Enemigo(int j) => P.EnGuerra(Local, j);
			public int Disponible(int j) => P.AgraviosDe(Local, j);
			public uint ColorCampamento(int j, int tono) => J.ui.ColorJugador?.Invoke((byte)j, tono) ?? J.ui.Blanco;
			public string Consejo(uint f, int j) => P.ConsejoDelAsesor(id => J.ui.Texto((ushort)id), Local, j, f == 0x00413b6c);
			public void Enviar(byte a, ushort texto) => P.RechazarDelJugador(texto, a);   // la cuenta acabó: FUN_0041609d(0, local, a, 0xff, …)

			/// <summary>Los botones del mensaje: el panel es el padre del widget que tomó el clic (DAT_004d675c + 0x3c) y se cierra (0x6c).</summary>
			public System.Action Funcion(uint f) => f switch
			{
				0x00411bda => () => Con(m => P.EnviarDelJugador(m.Titulo, m.B, m.C, m.Cuerpo)),
				0x00411c4f => () => Con(m => P.AceptarDelJugador(m.Titulo, m.A, m.C, m.Cuerpo)),
				0x00411cbb => () => Con(m => P.RechazarDelJugador(m.Titulo, m.A)),
				_ => () => { },
			};

			void Con(System.Action<MailPanel> accion)
			{
				if (J.ui.Capturado?.Padre is not MailPanel m)
					return;
				accion(m);
				m.Desactivar();
			}
		}


		/// <summary>Lo que cambian las acciones de opciones (presentacion/Widgets/Opciones.cs) sobre la configuración y la partida: los comandos de
		/// velocidad (FUN_0044dab4), servicios a aliados (FUN_0044db89) y umbral de reparación del local (FUN_0044dc2e) se ejecutan al
		/// momento con su receptor.</summary>
		sealed class OpcionesGodot : IOpcionesSonido
		{
			public InterfazPartida J;
			static byte[] C => ConfiguracionJuego.Actual.Bytes;
			public byte Velocidad { get => C[0x3d]; set => C[0x3d] = value; }
			public ushort OpcionesPartida { get => 0; set { } }
			public byte Sonido { get => C[0x3f]; set => C[0x3f] = value; }
			public byte Opciones3601 { get => C[0x41]; set => C[0x41] = value; }
			public byte VolumenLinea0 { get => C[0x42]; set => C[0x42] = value; }
			public byte VolumenLinea1 { get => C[0x43]; set => C[0x43] = value; }
			public byte VolumenMusica { get => C[0x86]; set => C[0x86] = value; }
			public void Guardar() => ConfiguracionJuego.Grabar();
			public byte Reparacion { get => C[0x89]; set => C[0x89] = value; }
			public bool Perspectiva { get => false; set { } }   // DAT_004d673c: apagada en el V2.0D
			public bool Bloqueado => false;                     // FUN_00475c46: el bloqueo por fecha de la versión no aplica
			// Los comandos de la partida de un jugador se procesan al momento con su receptor (FUN_0044e3e8).
			public void EnviarVelocidad()
			{
				J.partida.FijarVelocidad(C[0x3d]);   // FUN_0044db1b → FUN_0044dad1
				Presentacion.Widgets.Opciones.VelocidadRecibida(J.ui, C[0x3d], C[0x3d], 0xffff);
			}

			public void EnviarServicios()
			{
				bool on = (C[0x41] & 0x20) == 0;     // FUN_0044db89: el byte es NOT(DAT_004d3601) >> 5 & 1
				J.partida.ServiciosAliados = on;     // FUN_0044dbad: DAT_004c835a & 0x800
				Presentacion.Widgets.Opciones.ServiciosRecibidos(J.ui, on, 0xffff);
			}

			public void EnviarReparacion()
			{
				var p = J.partida;
				p.FijarUmbralReparacion(p.Humano < 0 ? 0 : p.Humano, C[0x89]);   // FUN_0044dc56
			}

			public void ReiniciarMinimapa() => J.MinimapaDesdeArriba?.Invoke();
			public void LineaWindows(byte linea, byte volumen) => OpenArsenal.Godot.Sonido.Altavoz.LineaWindows(linea, volumen);
			public void VolumenRocola(int volumen) { if (J.Rocola != null) J.Rocola.Volumen = (byte)volumen; }
			public void DetenerRocola() => J.Rocola?.Detener();
		}

		/// <summary>DAT_004ca494 = 0: el minimapa se repinta desde la primera fila (Principal).</summary>
		public System.Action MinimapaDesdeArriba;

		/// <summary>FUN_0047daa3 + FUN_004797c7: la raíz del tamaño del modo vigente y la pantalla de partida armada en ella; el menú del recuadro
		/// cuelga de la vista (DAT_004d667c).</summary>
		public void ArmarPantalla(Presentacion.Vista.Minimapa.Marco marco)
		{
			var (w, h) = ModosVideo.Ancho > 0 ? ((int)ModosVideo.AnchoUi, (int)ModosVideo.AltoUi) : ((int)(GetViewport().GetVisibleRect().Size.X / Escala), (int)(GetViewport().GetVisibleRect().Size.Y / Escala));
			(ui.AnchoPantalla, ui.AltoPantalla) = ((short)w, (short)h);
			ui.Recorte = new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = (short)(w - 1), Y1 = (short)(h - 1) };
			var raiz = (Panel)ui.Raiz;
			raiz.X1 = (short)(w - 1);
			raiz.Y1 = (short)(h - 1);
			datosPantalla ??= new DatosPantalla { J = this };
			datosPantalla.Marco = marco;
			menu.Cerrar();
			ConectarSonido();
			vistaPartida = PantallaPartida.Armar(ui, datosPantalla);
			(vistaPartida.Clic, vistaPartida.Encima) = (ClicDeLaVista, RatonSobreLaVista);
			g.Reconstruir(partida.Objetos.Values.Select(o => (OpenArsenal.Presentacion.SeleccionDelJugador.ISeleccionable)cp.De(o)).Where(o => o != null).ToList());   // FUN_0042235f (FUN_004797c7): los grupos de control vuelven de lo que trae cada objeto (+0x50)
			// FUN_00445ee0 (iniciar el mezclador de Windows): FUN_00445ccd quita el silencio de las líneas y FUN_00445d1c lee sus volúmenes para devolverlos al salir; los buses
			// de Godot no son del sistema (nacen sin silencio y no hay nada que devolver), así que solo se fijan los volúmenes de arsenal2.cfg
			OpenArsenal.Godot.Sonido.Altavoz.LineaWindows(0, ConfiguracionJuego.Actual.Bytes[0x42]);   // Main y Wave de arsenal2.cfg (DAT_004d3602/03)
			OpenArsenal.Godot.Sonido.Altavoz.LineaWindows(1, ConfiguracionJuego.Actual.Bytes[0x43]);
			menu.Raiz = vistaPartida;
			GD.Print($"[partida] pantalla de partida armada en {w}x{h}");
			Juego.PantallaCarga.SoltarTras(GetTree(), 3);   // el último cuadro del menú sostenido durante la carga
		}

		/// <summary>FUN_00479f01, al final de FUN_0040858a (el arranque de la partida, después de armar la pantalla): el mensaje de bienvenida y la carpeta que abre, con el
		/// rango del perfil en uso (DAT_004d40ac) y las canciones de la rocola (DAT_004d444c). «Display Size» rehace la pantalla sin él (FUN_0047aef9).</summary>
		public void Bienvenida() => PantallaPartida.Bienvenida(ui, 0, (byte)(OpenArsenal.Godot.Juego.PerfilesJuego.EnUso()?.Rango ?? 0), Rocola?.Lista?.Cuenta ?? 0);

		/// <summary>FUN_0047af67: la profundidad de color (DAT_004d3654) en la configuración, la pantalla rehecha en el mismo modo y la configuración
		/// grabada. NOTA DEL REMAKE: Godot pinta igual en las cuatro.</summary>
		public void CambiarProfundidad(byte bytesPorPixel)
		{
			ConfiguracionJuego.Actual.Bytes[0x94] = bytesPorPixel;
			AlCambiarModo?.Invoke(CentroCamara?.Invoke() ?? Vector2.Zero);
			ConfiguracionJuego.Grabar();
		}

		/// <summary>«Full Screen» de Display Size (NOTA DEL REMAKE): alterna pantalla completa y ventana, lo guarda en user://remake.cfg y, como al cambiar de
		/// modo, rehace la vista en el mismo centro (si el modo cambió por no caber, lo guarda en la configuración).</summary>
		public void AlternarPantallaCompleta()
		{
			var centro = CentroCamara?.Invoke() ?? Vector2.Zero;
			var completa = GetWindow().Mode is not (Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen);
			OpenArsenal.Godot.Juego.OpcionesRemake.PantallaCompleta = completa;
			if (ModosVideo.CambiarPantallaCompleta(GetWindow(), completa))
			{
				ModosVideo.EscalarPartida(GetWindow());
				ConfiguracionJuego.Actual.AnchoPantalla = ModosVideo.Ancho;
				ConfiguracionJuego.Actual.AltoPantalla = ModosVideo.Alto;
				ConfiguracionJuego.Grabar();
			}
			AlCambiarModo?.Invoke(centro);
		}

		/// <summary>FUN_00475290 → FUN_0047aef9: fija el modo (FUN_0042157a; si no se puede queda el vigente, en rojo en la lista), guarda la
		/// resolución vigente en la configuración (DAT_004d3650/52) y la vista se rehace en el mismo centro; graba la configuración (FUN_004599ac).</summary>
		public void CambiarModo(short w, short h)
		{
			var centro = CentroCamara?.Invoke() ?? Vector2.Zero;
			var antes = GetViewport().GetVisibleRect().Size;
			ModosVideo.Fijar(GetWindow(), w, h);
			ModosVideo.EscalarPartida(GetWindow());
			// el puntero guardado era de la pantalla anterior: sin un movimiento nuevo quedaría fuera de la nueva (y el borde empujaría la cámara)
			var despues = new Vector2(ModosVideo.Ancho, ModosVideo.Alto);
			if (antes.X > 0 && antes.Y > 0)
				raton = Limitado(raton * despues / antes);
			ConfiguracionJuego.Actual.AnchoPantalla = ModosVideo.Ancho;
			ConfiguracionJuego.Actual.AltoPantalla = ModosVideo.Alto;
			AlCambiarModo?.Invoke(centro);
			ConfiguracionJuego.Grabar();
		}
	}
}
