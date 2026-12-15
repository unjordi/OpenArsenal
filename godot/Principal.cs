using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using OpenArsenal.Godot.Vista;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot
{
	// Rebanada vertical: un escenario original cargado por el Motor, su terreno dibujado con el atlas del clima y los objetos que el Motor mueve tick a tick.
	// Las claves de prueba que lee (sección [pruebas] de user://remake.cfg, ver BanderasPruebas): partida (ruta .gam | .json) · ticks · captura · salir · fin ·
	// derrotar_cpu T · puntos_local N · jugar · hud · editor · editor_pasos · prueba · panel <puerto> (PanelEnVivo) · ruta <id de grupo> · terreno.
	public partial class Principal : Node2D
	{
		const int Celda = 24;
		Mundo mundo;
		Movil camion;
		Sprite2D sprite;
		Texture2D[] frames;
		Camera2D camara;
		TextosFlotantes textosFlotantes;
		int ticksMax = 300, tick, cuadrosTrasFin;   // la captura espera 5 cuadros dibujados tras el último tick (llvmpipe)
		string captura;
		bool finArg;   // fin: la partida corre hasta su fin (Partida.Terminada) y sigue el flujo del fin (FinDePartida)
		bool pruebaArg;   // prueba: el editor lanzado por el flujo; tras TEST GAME la partida corre hasta su fin y vuelve al menú (sin cuaderno)
		bool Probando => pruebaArg && juego != null && !juego.Editor;
		int puntosLocal = -1;   // puntos_local N: en el tick de derrotar_cpu el local gana N puntos (pruebas del alta en el libro de récords: sin puntos no hay máximo)
		int derrotarCpuEn = -1;   // derrotar_cpu T: en el tick T los campamentos de la CPU quedan derrotados (+0x4c |= 4) y el Motor sigue su propia victoria
		Fin.FinDePartida fin;
		int cuadrosFin, capturaFin;
		bool salir;   // salir: al llegar a ticks termina con código 0 (la prueba de los exportes, herramientas/exportar-godot.sh)
		double acumulado;
		string EscenarioCargado;
		Fin.FinDePartida.DatosCampania campania;   // la cabecera del escenario que se juega: su bit de campaña, su documento y el siguiente (DAT_004ca120, 004ca121, 004ca13f)
		/// <summary>Segundos por tick: el marcapasos del exe (DAT_004c4d6c centésimas por pulso, FUN_0044dad1 con la velocidad); sin partida, 1/20.</summary>
		double PasoTick => partida != null ? partida.Reloj.CentesimasPorPulso / 100.0 : 1.0 / 20;

		static (int, int) Par(string s) { var p = s.Split(','); return (int.Parse(p[0]), int.Parse(p[1])); }

		/// <summary>Lo que el flujo del juego pone para la partida que lanza (partida, jugar, hud, fin, editor, prueba); null si la escena se abrió sola con [pruebas] partida.</summary>
		public static System.Collections.Generic.Dictionary<string, string> ArgsJuego;
		/// <summary>El perfil del jugador en curso (el del flujo del juego), para el cuaderno y el libro de récords del fin; null = el inicial.</summary>
		public static OpenArsenal.Logica.Puntuacion.PerfilApf PerfilJuego;
		/// <summary>DAT_004ca36c: el modo de partida que eligió el menú (3 = campaña: el escritor de partida firma con el jugador).</summary>
		public static byte ModoPartida;
		/// <summary>Los jugadores de Solo Game y el campamento del local: la partida empieza con Partida.EmpezarSoloGame (FUN_0044f3be) en lugar de EmpezarPartida.</summary>
		public static System.Collections.Generic.List<JugadorDeSoloGame> SoloGameJugadores;
		public static int SoloGameLocal;
		/// <summary>Las claves de la partida: las de [pruebas] y, encima, las del flujo del juego.</summary>
		static Juego.BanderasPruebas.Opciones Args() => ArgsJuego == null ? Juego.BanderasPruebas.Valores : Juego.BanderasPruebas.Valores.Con(ArgsJuego);

		static string Recursos() => Datos.V2()?.TrimEnd(Path.DirectorySeparatorChar);

		Partida partida;
		InterfazPartida juego;
		readonly System.Collections.Generic.List<CapaPutMap> copiasMapa = new();
		/// <summary>Cargar un escenario desde el editor: la ruta que la escena recargada toma en lugar de «partida», y si vuelve a abrir el editor.</summary>
		static string EscenarioPendiente;
		static bool EditorAlRecargar;
		static string CentroPendiente;

		/// <summary>Sale al menú principal del juego (como al terminar una partida): sin intro, directo al menú.</summary>
		public void VolverAlMenu()
		{
			ArgsJuego = null;
			Juego.Juego.Volviendo = true;
			GetTree().ChangeSceneToFile("res://Juego/Juego.tscn");
		}

		/// <summary>Carga el escenario (.agf/.gam) y vuelve al editor: recarga la escena con esa partida.</summary>
		public void CargarEscenario(string ruta)
		{
			EscenarioPendiente = ruta;
			EditorAlRecargar = true;
			CentroPendiente = $"{(int)(camara.Position.X / Celda)},{(int)(camara.Position.Y / Celda)}";
			GetTree().ReloadCurrentScene();
		}

		CapaDebug capaDebug;

		/// <summary>La capa PutDebug del editor (lista de dibujo 7, solo con DAT_004d6678 &amp; 8: marcas de playas del generador y rutas navales de ese jugador como local), rehecha con
		/// la cámara de cada cuadro.</summary>
		void ActivarDebugEditor(int jugador)
		{
			if (capaDebug == null)
				AddChild(capaDebug = new CapaDebug());
			debugCadaCuadro = () =>
			{
				var vc2 = GetViewport().GetVisibleRect().Size / camara.Zoom;
				var origen = camara.Position - vc2 / 2;
				var vista = new PutDebug.Vista((int)origen.X, (int)vc2.X, (int)origen.Y, (int)vc2.Y, (int)origen.X, (int)origen.Y, (int)(origen.X + vc2.X), (int)(origen.Y + vc2.Y),
					mundo.Ancho, mundo.Alto);
				capaDebug.Mostrar(PutDebug.Dibujar(vista, partida.PlayasGeneradas.Elementos.Select(c => (int)c.Valor).ToList(),
					c => partida.Territorio.Capa(c & 0xff, c >> 8) & 0xff, jugador, partida.RutasNavalesDe(jugador),
					c => { var v = Cerca(new Vector2((c & 0xff) * Celda + 12, (c >> 8) * Celda + 12)); return ((int)v.X, (int)v.Y); }, null, mundo.Ancho * 12, mundo.Alto * 12));
			};
		}

		/// <summary>La pantalla del editor de escenarios (paso 24): el ratón de la partida en modo editor (DAT_004d6678 &amp; 8) con el modo colocar
		/// (huella y edificio nuevo, la mina con su zona restaurada), el pincel de terreno con PutMedia, la brocha (B sube / V baja con el clic) y
		/// el gancho de PutDebug (<see cref="InterfazPartida.DebugCadaCuadro"/>). Se abre con esta llamada (o con la clave «editor») sobre una partida cargada y se
		/// cierra con <see cref="CerrarEditor"/>.</summary>
		public InterfazPartida AbrirEditor()
		{
			if (partida == null)
				return null;
			Vista.ModosVideo.EscalaUi = 1f;   // el editor lleva sus paneles propios a 1×
			if (juego == null)
				AddChild(juego = new InterfazPartida(partida, () => canalSonidos) { ConHud = Args().Tiene("hud") });   // hud: las carpetas del HUD (paneles del editor)
			juego.CeldaCambiada = (x, y) => copiasMapa.ForEach(c => c.RefrescarCelda(x, y));
			juego.CentroCamara = () => camara.Position;
			juego.MoverCamara = p => camara.Position = new Vector2(Mathf.PosMod(p.X, mundo.Ancho * Celda), Mathf.PosMod(p.Y, mundo.Alto * Celda));
			juego.CargarEscenario = CargarEscenario;
			juego.AlSalirDelEditor = () => { debugCadaCuadro = null; capaDebug?.QueueFree(); capaDebug = null; };
			juego.VolverAlMenu = VolverAlMenu;
			juego.Centrar = (x, y) => { var (cx, cy) = OpenArsenal.Presentacion.Vista.Minimapa.CentroDeCelda((short)x, (short)y); camara.Position = new Vector2(cx, cy); };   // FUN_0047ae8c
			juego.EntrarEditor();
			ActivarDebugEditor(partida.Humano < 0 ? 0 : partida.Humano);   // PutDebug: el objeto del editor (FUN_0041f385) cuelga de la lista 7 mientras DAT_004d6678 & 8
			return juego;
		}

		/// <summary>Sale del editor: apaga DAT_004d6678 &amp; 8 y quita su pantalla.</summary>
		public void CerrarEditor()
		{
			if (juego == null)
				return;
			partida.ModoEditor = false;
			debugCadaCuadro = null;
			capaDebug?.QueueFree();
			capaDebug = null;
			juego.QueueFree();
			juego = null;
		}
		Banco sprites;

		public override void _Ready()
		{
			OpenArsenal.Godot.Widgets.PintorGodot.Banco4 = "sprites";   // el banco de la partida: el flujo del juego deja el de los menús (estático)
			Vista.ModosVideo.EscalarPartida(GetWindow());   // la escala de los menús (Juego) no aplica: la partida dibuja a la resolución del modo y llena la ventana
			var a = Args();
			if (!Instalacion.PrimerArranque.Asegurar(this, null))
				return;

			var v2 = Recursos();
			var rutaPartida = EscenarioCargado = EscenarioPendiente ?? a.Texto("partida");
			EscenarioPendiente = null;
			if (a.Texto("panel") is { } panel)
				AddChild(new PanelEnVivo(int.Parse(panel)));
			Escenario e;
			if (rutaPartida != null && rutaPartida.EndsWith(".json"))
			{
				var g = PartidaGuardada.DeJson(File.ReadAllText(rutaPartida));
				e = Escenario.Leer(Path.Combine(v2, g.Original));
				partida = g.Cargar(Escenario.Leer(Path.Combine(v2, g.Original)), BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			}
			else
			{
				e = rutaPartida != null ? Escenario.Leer(Juego.PartidasGuardadas.Bytes(rutaPartida))
					: Escenario.Leer(Path.Combine(v2, "mapas", "market garden.agf"));
				var jugando = a.Tiene("jugar");
				var roles = new[] { Camion.RolMina, Camion.RolFundicion };
				var nombres = BasesNombres.Leer(Path.Combine(v2, "datos", "nombres"));
				if (rutaPartida != null)
					partida = jugando ? Partida.Completa(e, roles, nombres)   // jugando: todo encendido, como el exe
						: new Partida(e, roles, nombres, null);
			}
			campania = Fin.FinDePartida.DatosCampania.De(e, rutaPartida);
			mundo = partida?.Mundo ?? new Mundo(e);
			TextureFilter = TextureFilterEnum.Nearest;

			// capa PutMap (terreno + marcas de territorio) y, con partida, sus 8 copias del toroide alrededor
			sprites = new Banco("sprites");
			var color = e.Jugadores.ToDictionary(j => j.Indice, j => (int)j.Color);
			colorDe = d => partida != null && (uint)d < 8 ? partida.ColorDeCampamento(d) : color.TryGetValue(d, out var c) ? c : 8;   // FUN_0046bb72: sin campamento (la mina y la plataforma, dueño 0xff) es el 8, la rampa blanca
			var terr = partida?.Territorio;
			var copias = copiasMapa;
			for (var oy = -1; oy <= 1; oy++)
				for (var ox = -1; ox <= 1; ox++)
					if (partida != null || (ox == 0 && oy == 0))
					{
						var capa = new CapaPutMap(mundo.Ancho, mundo.Alto, mundo.Clima, mundo.Celda, terr == null ? null : terr.Capa, sprites, colorDe)
							{ Position = new Vector2(ox * mundo.Ancho * Celda, oy * mundo.Alto * Celda) };
						AddChild(capa);
						copias.Add(capa);
					}
			if (terr != null)
				terr.Cambio += (x, y) => copias.ForEach(c => c.Actualizar(x, y));
			mundo.AlCambiarBaldosa = (x, y) => copias.ForEach(c => c.RefrescarCelda(x, y));   // la obra del bulldozer, los cráteres y la erosión cambian baldosas en la partida
			if (partida != null && a.Texto("terreno") is { } pt)   // pruebas: «x,y,ancho,tile,t1,t2,alto» (la cámara de Flatlandia arranca hacia la celda 50,26): a los t1 s pone esa baldosa y a los t2 s la deja en pasto 0x8f, como la rasura del bulldozer (Partida.BajarTerreno)
			{
				var v = pt.Split(',').Select(int.Parse).ToArray();
				void Poner(int tile) { GD.Print($"[prueba-terreno] baldosa {tile:x} en {v[0]},{v[1]} x{v[2]}"); for (var j = 0; j < v[6]; j++) for (var i = 0; i < v[2]; i++) mundo.PonerCelda(v[0] + i, v[1] + j, (mundo.Celdas[mundo.Indice(v[0] + i, v[1] + j)] & ~0xff) | tile); }
				GetTree().CreateTimer(v[4]).Timeout += () => Poner(v[3]);
				GetTree().CreateTimer(v[5]).Timeout += () => Poner(0x8f);
			}
			// capa PutFog (lo no explorado del jugador local, máscara 0xf000 de la rejilla) en la lista de dibujo 6, con sus copias
			for (var oy = -1; oy <= 1; oy++)
				for (var ox = -1; ox <= 1; ox++)
					if (partida != null || (ox == 0 && oy == 0))
					{
						var niebla = new CapaPutFog(mundo.Ancho, mundo.Alto, mundo.Celda, sprites)
							{ Position = new Vector2(ox * mundo.Ancho * Celda, oy * mundo.Alto * Celda) };
						AddChild(niebla);
						nieblas.Add(niebla);
					}
			mundo.AlCambiarNiebla = (x, y) => nieblas.ForEach(n => n.RefrescarCelda(x, y));   // FUN_0043eda5 la dibuja de la rejilla en cada cuadro
			ticksMax = a.Entero("ticks", 300);
			captura = a.Texto("captura");
			salir = a.Tiene("salir");
			finArg = a.Tiene("fin");
			pruebaArg = a.Tiene("prueba");
			derrotarCpuEn = a.Entero("derrotar_cpu", -1);
			puntosLocal = a.Entero("puntos_local", -1);
			// píxeles de la ventana por píxel del juego: 1 (un píxel del juego = un píxel físico; decisión del proyecto)
			camara = new Camera2D { Zoom = Vector2.One };
			AddChild(camara);
			Vista.ModosVideo.Zoom = camara.Zoom.X;
			// la interfaz de la partida a 2×2 con el mapa a 1×1 (decisión del proyecto); el editor, con sus paneles propios, a 1×
			Vista.ModosVideo.EscalaUi = a.Tiene("editor") || EditorAlRecargar ? 1f : Juego.OpcionesRemake.EscalaInterfaz;
			// FUN_0040858a: la partida (fuera del editor) en la resolución de la configuración (DAT_004d3650/52) o, si no se puede, en 640 × 480
			if (partida != null && a.Tiene("jugar") && !a.Tiene("editor") && !EditorAlRecargar)
			{
				var cfg = Juego.ConfiguracionJuego.Actual;
				// NOTA DEL REMAKE: si no cabe, el modo más grande que quepa (el exe cae a 640 × 480)
				if (!Vista.ModosVideo.Fijar(GetWindow(), cfg.AnchoPantalla, cfg.AltoPantalla) && Vista.ModosVideo.Lista.LastOrDefault() is { } mayor)
					Vista.ModosVideo.Fijar(GetWindow(), mayor.Ancho, mayor.Alto);
				Vista.ModosVideo.EscalarPartida(GetWindow());
			}

			Vista.ModosVideo.RegistrarVentana("partida", GetWindow());

			if (partida != null)
			{
				CargarPartida(e, CentroPendiente);
				CentroPendiente = null;
				return;
			}

			camion = new Movil(mundo, new Ocupacion(), 1, 82, 83, 0, 1000);
			camion.Mover(70 | 70 << 8);
			frames = Enumerable.Range(0, 16).Select(k => Banco.Textura(Datos.Originales($"unidades/truck-vacio_{k:00}.png"))).ToArray();
			sprite = new Sprite2D();
			AddChild(sprite);
			Dibujar();
		}

		// edificios: base y techo (frame siguiente) del banco del clima, frame = sprite − 5852; camiones: base de sprite (+0x14) + rumbo
		// o cuadro (+0x4d) del banco de unidades
		void CargarPartida(Escenario e, string centro)
		{
			var clima = new Banco(new[] { "0_irland", "1_winter", "2_sahara" }[mundo.Clima]);
			var ColorDe = colorDe;
			AddChild(objetos);
			// los puntos flotantes de los eventos del local (ScoreTextObj), encima de todo
			OpenArsenal.Godot.Widgets.PintorGodot.ArchivoFuentes ??= Path.Combine(Recursos(), "graficos", "fuentes", "arsfonts.pcx");
			// el cuadro del alcance del arma (FUN_0041844f) que pide el renglón de armas del recuadro de la unidad enfocada (vslot 0x304)
			capaAlcanceVivo = new CapaAlcance();
			AddChild(capaAlcanceVivo);
			var textosAlcance = Datos.Mensajes();
			OpenArsenal.Presentacion.SeleccionDelJugador.ObjetoPartida.AlMostrarAlcance = (x, y, arma) =>
			{
				var cp = Cerca(new Vector2(x, y));
				alcanceUltimo = Engine.GetProcessFrames();
				if (alcanceClave != (cp, arma))
				{
					alcanceClave = (cp, arma);
					capaAlcanceVivo.Mostrar((int)cp.X, (int)cp.Y, arma, textosAlcance);
				}
			};
			textosFlotantes = new TextosFlotantes(mundo.Ancho * Celda, mundo.Alto * Celda, Cerca, () =>
			{
				var v = GetViewport().GetVisibleRect().Size / camara.Zoom;
				return new Rect2(camara.Position - v / 2, v);
			});
			AddChild(textosFlotantes);
			arboles = new Arboles(clima, objetos);
			// edificios: base y techo del banco del clima (frame = sprite − 5852) y las partes animadas del edificio del Motor
			edificios = new Edificios(clima, sprites, objetos, ColorDe, j => e.Jugadores.FirstOrDefault(x => x.Indice == j)?.Ciudad ?? "");
			// efectos globales (humo, fuego, explosiones, cráteres…: Partida.EfectosGlobales) en su capa
			efectos = new Efectos(partida.EfectosGlobales, sprites, objetos, ColorDe);
			proyectiles = new Proyectiles(partida.Proyectiles, sprites, objetos);
			// lo que el dibujo crea con su propio rand() del CRT (humo de edificios incendiados, escape del jet): NOTA DEL REMAKE, decisión 8
			efectosVista = new EfectosDeVista(mundo.Ancho * Celda, mundo.Alto * Celda);
			efectosDeLaVista = new Efectos(efectosVista.Lista, sprites, objetos, ColorDe);

			// las unidades quietas del archivo (listas de tierra, mar y aire) que no corre el Motor, sin los camiones: cada cuadro se dibujan mientras sigan en el juego
			var vivas = partida.Unidades.Select(u => u.Id).ToHashSet();
			foreach (var u in e.Unidades.Where(u => u.Lista < 3 && u.Tipo != 1 && !vivas.Contains(u.Id)).OrderBy(u => u.Py))
			{
				// los aviones en vuelo llevan +0x6e y la altura +0x73 en sus bytes de vuelo (como Avion: [18] y [23])
				var vuelo = u.Vuelo is { Length: >= 24 } v ? (B6e: (int)v[18], Altura: (int)v[23]) : (B6e: 0, Altura: 0);
				quietosArchivo.Add(new QuietoDelArchivo { U = u, B6e = vuelo.B6e, Altura = vuelo.Altura });
			}

			// jugar: el ratón real sobre la vista (cursor por contexto, selección con clic y recuadro de información)
			if (Args().Tiene("jugar"))
			{
				juego = new InterfazPartida(partida, () => canalSonidos)
				{
					ConHud = Args().Tiene("hud"),
					Escala = Vista.ModosVideo.PxPorUi,
					EscalaMapa = camara.Zoom.X,
					CentroCamara = () => camara.Position,
					MoverCamara = p => camara.Position = new Vector2(Mathf.PosMod(p.X, mundo.Ancho * Celda), Mathf.PosMod(p.Y, mundo.Alto * Celda)),
				};
				AddChild(juego);
				// FUN_0044f772: la partida empieza con el perfil en uso, la velocidad (DAT_004d35fd) y el umbral de reparación (DAT_004d3649) de la
				// configuración; la partida reanudada es la que el escritor guardó desde la partida (DAT_004ca120 & 8, FUN_00432e95 con 0): conserva niebla y diplomacia
				if (!Args().Tiene("editor") && !EditorAlRecargar)
				{
					var cf = Juego.ConfiguracionJuego.Actual.Bytes;
					var pf = PerfilJuego ?? OpenArsenal.Logica.Puntuacion.PerfilApf.Inicial();
					var b6 = pf.Bytes6;   // DAT_004d40a8…ad: color, nación, comandante, base de nombres, rango e ideología
					if (SoloGameJugadores is { } sgj)
					{
						// FUN_0044f3be; luego el anfitrión manda la velocidad (FUN_0044dab4: DAT_004d35fd) y los servicios a aliados (FUN_0044db89)
						partida.EmpezarSoloGame(sgj, SoloGameLocal, (e.Bytes24[4] & 8) != 0,
							Juego.ConfiguracionJuego.ConRangos, pf.Veteranos);   // DAT_004c835a & 0x80
						partida.FijarVelocidad(cf[0x3d]);
						SoloGameJugadores = null;
					}
					else
					partida.EmpezarPartida(new PerfilDePartida
					{
						Nombre = OpenArsenal.Logica.Puntuacion.PerfilApf.Texto(pf.Jugador), Color = b6[0], Comandante = b6[2], BaseNombres = b6[3],
						Generosidad = pf.Generosidad, Valentia = pf.Valentia, Lealtad = pf.Lealtad, Rango = b6[4], Ideologia = b6[5],
					}, cf[0x3d], cf[0x89], false, (e.Bytes24[4] & 8) != 0,
						Juego.ConfiguracionJuego.ConRangos, pf.Veteranos);   // DAT_004c835a & 0x80
					foreach (var c in copiasMapa)   // el color del perfil o el de la sala ya está en el registro: las marcas de territorio se habían hecho con el del archivo
						c.RefrescarMarcas();
					partida.ServiciosAliados = (cf[0x41] & 0x20) == 0;   // FUN_00409674: DAT_004c835a & 0x800 sin DAT_004d3601 & 0x20
				}

			}

			// editor: la pantalla del editor de escenarios; editor_pasos = pasos de captura separados por ';': col n · pincel b · teclas t · raton x,y[,clic]
			if (Args().Tiene("editor") || EditorAlRecargar)
			{
				var recargada = EditorAlRecargar;   // tras cargar un escenario el guion de captura no se repite
				EditorAlRecargar = false;
				var ed = AbrirEditor();
				if (!recargada && Args().Texto("editor_pasos") is { } pasos)
					ed.GuionEditor.AddRange(pasos.Split(';'));
			}

			// ruta <id de grupo>: la ruta +0x88 y el punto +0x82 de ese grupo de la IA con el color de su dueño (en el exe, la del grupo del
			// seleccionado del jugador local: la selección es del paso 15)
			if (Args().Texto("ruta") is { } ru && partida.Edificios.FirstOrDefault(g => g.Id == uint.Parse(ru) && g.Tipo == 14) is { } grupo)
			{
				var capaRuta = new CapaRuta();
				AddChild(capaRuta);
				// cada cuadro: los puntos se envuelven hacia la cámara (FUN_0047adbf) y la línea se decide con esas distancias
				rutaCadaCuadro = () => capaRuta.Mostrar(DrawPath.Dibujar(grupo.Puntos[5], grupo.Ruta.Select(r => (int)r).ToArray(), ColorDe(grupo.Dueno),
					mundo.Ancho, mundo.Alto, (x, y) => { var v = Cerca(new Vector2(x, y)); return ((int)v.X, (int)v.Y); }));
			}

			if (centro != null)
			{
				var (cx, cy) = Par(centro);
				camara.Position = new Vector2(cx * Celda + 12, cy * Celda + 12);
			}
			else
			{
				// FUN_0047aecd: la vista arranca en la celda del HQ del campamento local (DAT_004c83d4; FUN_0047aeaf: celda · 24); sin HQ (0xffff), en el centro del mapa
				var hq = e.Jugadores.FirstOrDefault(j => j.Indice == partida.Local)?.CiudadPos ?? 0xffff;
				camara.Position = hq == 0xffff ? new Vector2(mundo.Ancho / 2 * Celda, mundo.Alto / 2 * Celda) : new Vector2((hq & 0xff) * Celda, (hq >> 8) * Celda);
			}
			ArmarSonido(Recursos());
			if (juego is { ConHud: true } jh)
			{
				// la pantalla de partida (FUN_004797c7) con sus recursos, reloj y HUD; «Display Size» la rehace (FUN_0047aef9)
				jh.AlCambiarModo = c =>
				{
					jh.AplicarEscalaUi(Vista.ModosVideo.PxPorUi);
					var mm = CrearMinimapa(e);
					camara.Position = c;   // FUN_0047a74f: el mismo centro
					jh.ArmarPantalla(mm);
				};
				jh.ArmarPantalla(CrearMinimapa(e));
				jh.Bienvenida();
			}
			else
			{
				CrearHud();
				CrearMinimapa(e);
			}
		}


		// MINIMAPA (PutMiniMap, lista 7): en una capa de pantalla con la escala de la cámara, así la pantalla lógica del exe es el
		// viewport / zoom y la colocación (FUN_0047a842) cae abajo a la derecha; la celda del HQ local centra el mundo (FUN_00443e95).
		CanvasLayer capaMinimapa;

		Minimapa.Marco CrearMinimapa(Escenario e)
		{
			capaMinimapa?.QueueFree();
			var capa = capaMinimapa = new CanvasLayer { Layer = 2, Scale = new Vector2(Vista.ModosVideo.PxPorUi, Vista.ModosVideo.PxPorUi) };
			AddChild(capa);
			var pantalla = Vista.ModosVideo.Ancho > 0 ? new Vector2(Vista.ModosVideo.AnchoUi, Vista.ModosVideo.AltoUi) : GetViewport().GetVisibleRect().Size / Vista.ModosVideo.PxPorUi;
			var local = e.Jugadores.FirstOrDefault(j => j.Indice == (partida.Humano < 0 ? 0 : partida.Humano));
			var marco = Minimapa.Colocar((int)pantalla.X, (int)pantalla.Y, mundo.Ancho, mundo.Alto, local?.CiudadPos ?? 0xffff);
			GD.Print($"[partida] minimapa en {marco.X0},{marco.Y0}–{marco.X1},{marco.Y1} de una pantalla de {pantalla.X}x{pantalla.Y} (ventana {GetWindow().Size.X}x{GetWindow().Size.Y}, zoom {camara.Zoom.X})");
			var terr = partida.Territorio;
			var minimapa = new CapaMinimapa(mundo.Ancho, mundo.Alto, mundo.Clima, marco, mundo.Celda, terr == null ? (_, _) => 0xff : terr.Capa,
				(x, y) => partida.Ocupacion.En(x | y << 8) is OpenArsenal.Motor.Unidades.IOcupante o ? o.Dueno : -1, colorDe)
			{
				TextureFilter = TextureFilterEnum.Nearest,
				Opciones = () => Juego.ConfiguracionJuego.Actual.Bytes[0x3f],
				Camara = () =>
				{
					var v = GetViewport().GetVisibleRect().Size / camara.Zoom;
					var x0 = (int)Mathf.Floor((camara.Position.X - v.X / 2) / Celda);
					var y0 = (int)Mathf.Floor((camara.Position.Y - v.Y / 2) / Celda);
					return (x0, y0, (int)Mathf.Floor((camara.Position.X + v.X / 2 - 1) / Celda), (int)Mathf.Floor((camara.Position.Y + v.Y / 2 - 1) / Celda));
				},
			};
			capa.AddChild(minimapa);
			if (juego != null)
				juego.MinimapaDesdeArriba = minimapa.DesdeArriba;
			return marco;
		}


		/// <summary>El objeto salió del juego (+0x30 &amp; 4, SalirDelJuego / la cola de bajas) o ya no está en la partida.</summary>
		/// <summary>El objeto del archivo dejó de ser ese quieto: salió del juego (+0x30 &amp; 4), ya no está, o el Motor lo reemplazó con el mismo id
		/// (el avión que cae pasa a ser un Avion, PartidaVuelo.CorrerCayendo) y lo dibuja él.</summary>
		bool FueraDelJuego(uint id) => !partida.Objetos.TryGetValue(id, out var o) || o is not Quieto q || (q.BanderasObjeto & 4) != 0;
		readonly System.Collections.Generic.List<CapaPutFog> nieblas = new();
		readonly Objetos objetos = new();
		Arboles arboles;
		Edificios edificios;
		Efectos efectos;
		Proyectiles proyectiles;

		// la copia del mundo (toroide) más cercana a la cámara
		Vector2 Cerca(Vector2 p)
		{
			float an = mundo.Ancho * Celda, al = mundo.Alto * Celda;
			var dx = Mathf.PosMod(p.X - camara.Position.X + an / 2, an) - an / 2;
			var dy = Mathf.PosMod(p.Y - camara.Position.Y + al / 2, al) - al / 2;
			return new Vector2(camara.Position.X + dx, camara.Position.Y + dy);
		}

		// BARRA DE RECURSOS del campamento humano: los SupplyPanel de w (FUN_00476140 / FUN_00476310) en una capa de pantalla con la escala
		// de la cámara, así la pantalla lógica del exe es el viewport / zoom (como el minimapa)
		void CrearHud()
		{
			var capa = new CanvasLayer { Layer = 3, Scale = new Vector2(Vista.ModosVideo.PxPorUi, Vista.ModosVideo.PxPorUi) };
			AddChild(capa);
			var pantalla = GetViewport().GetVisibleRect().Size / Vista.ModosVideo.PxPorUi;
			capa.AddChild(new BarraRecursos(partida, (int)pantalla.X, (int)pantalla.Y, () => parpadeo.Fase5d) { TextureFilter = TextureFilterEnum.Nearest });
		}

		System.Func<int, int> colorDe;

		// el cuerpo de una unidad (sus cuadros en orden, con su boca y su color = dueño o 6; presentacion/Vista/VistaUnidad), con la rampa
		// abierta del transporte y el aerodeslizador (capa 2, antes del casco)
		static System.Collections.Generic.List<SpriteEnCapa> Cuerpo(int tipo, int x, int y, int sprite, int rumbo, int torreta, int dueno, int banderas,
			int torreta2, int recarga, int b6e = 0, int altura = 0, bool conSombra = false, int rumboMeta = 0)
		{
			return VistaUnidad.Piezas(tipo, 0, x, y, sprite, rumbo, torreta, dueno, (uint)banderas, -1, false, torreta2, recarga, b6e, altura,
					rumboMeta: rumboMeta)
				.Sprites.Where(p => p.Capa == 0 || p.Capa == 2 && tipo is 25 or 28 || conSombra && p.Sombra).ToList();
		}

		static readonly Color Sombra = new(0, 0, 0, 0.5f);

		// una unidad del archivo que el Motor no corre (defensa montada, avión posado o en vuelo): su registro del archivo y, si vuela, su +0x6e y
		// su altura, que avanza la vista (FUN_00405886 / FUN_00407f96 / FUN_00408082)
		sealed class QuietoDelArchivo
		{
			public OpenArsenal.Motor.Archivos.Unidad U;
			public int B6e, Altura;
		}

		readonly System.Collections.Generic.List<QuietoDelArchivo> quietosArchivo = new();
		EfectosDeVista efectosVista;
		Efectos efectosDeLaVista;

		/// <summary>Encola las piezas de una unidad en su capa, ordenadas por su ancla (<paramref name="anclaY"/>, en la copia que se ve).</summary>
		void EncolarPiezas(System.Collections.Generic.IEnumerable<SpriteEnCapa> piezas, int capa, int anclaY)
		{
			foreach (var p in piezas)
				if (p.Sombra)
					objetos.Agregar(sprites, p.Frame, p.X, p.Y, 4, anclaY, null, Sombra);   // la sombra del avión en vuelo: capa 4, negro al 50 %
				else
					objetos.Agregar(sprites, p.Frame, p.X, p.Y, capa, anclaY, Tintes.De(colorDe(p.Color)));
		}

		/// <summary>FUN_004185c7: el aviso de contaminado (+0x31 &amp; 8 con DAT_004d4b5e, sprite 2378 con el color 6 en (x − 10, y − 10), capa + 1), solo con el
		/// cuerpo en la vista.</summary>
		void EncolarContaminado(int tipo, int x, int y, int sprite, int rumbo, uint banderas)
		{
			if (sprite < 0 || sprite >= sprites.Cantidad)
				return;
			var capa = OrdenDeDibujo.CapaUnidad(tipo);
			var hay = VistaUnidad.Piezas(tipo, capa, x, y, sprite, rumbo, 0, 0, banderas, -1, parpadeo.Fase5e, enVista: EnVistaSprites)
				.Sprites.Exists(p => p.Frame == VistaEdificio.Contaminado && p.Capa == capa + 1);
			if (hay)
				objetos.Agregar(sprites, VistaEdificio.Contaminado, x - 10, y - 10, capa + 1, y - 10, Tintes.De(6));
		}

		bool EnVistaSprites(int f, int x, int y)
		{
			if (f < 0 || f >= sprites.Cantidad)
				return false;
			var (w, h, dx, dy) = sprites.Cabecera(f);
			return VistaEdificio.EnVista(w, h, dx, dy, (short)x, (short)y, (short)vistaActual.Position.X, (short)vistaActual.Position.Y,
				(short)(vistaActual.End.X - 1), (short)(vistaActual.End.Y - 1));
		}

		/// <summary>Las unidades que corre el Motor fuera de la lista de adentro (casco, torreta, partes +0x44 y aviso de contaminado) y el rótulo del portaaviones.</summary>
		void EncolarUnidades()
		{
			textosFlotantes.Rotulos.Clear();
			foreach (var u in partida.Unidades)
			{
				if (partida.Adentro.Contains(u))
					continue;
				var m = u.Movil;
				var c = Cerca(new Vector2(m.Px, m.Py));
				int cx = (int)c.X, cy = (int)c.Y;
				var capa = OrdenDeDibujo.CapaUnidad(u.Tipo);
				EncolarPiezas(Cuerpo(u.Tipo, cx, cy, u.Sprite, m.Rumbo, u.Torreta, u.Dueno, (int)m.Banderas, u.Lanzador, u.Recarga, rumboMeta: m.RumboDeseado), capa, cy);
				// las partes +0x44: tras el cuerpo, cada una en su capa en la posición de la unidad + la suya; sin el cuerpo en la vista (FUN_0046fb19 →
				// FUN_0046f992 con su cuadro +0x14), la unidad no deja partes
				if (u.Partes.Count > 0 && EnVistaSprites(u.Sprite, cx, cy))
				{
					var partes = u.Partes.Select(p => new ParteVista(p.Capa, p.X, p.Y, p.Sprite, p.Dueno)).ToList();
					var piezas = VistaUnidad.Piezas(u.Tipo, 0, cx, cy, u.Sprite, m.Rumbo, u.Torreta, u.Dueno, (uint)m.Banderas, -1, false,
						u.Lanzador, u.Recarga, partes: partes).Sprites;
					var desde = piezas.Count - partes.Count;
					for (var k = 0; k < partes.Count; k++)
					{
						var q = piezas[desde + k];
						objetos.Agregar(sprites, q.Frame, q.X, q.Y, u.Partes[k].Capa, cy + u.Partes[k].Y, Tintes.De(colorDe(q.Color)));
					}
				}

				EncolarContaminado(u.Tipo, cx, cy, u.Sprite, m.Rumbo, (uint)m.Banderas);
				if (u.Tipo == 26 && EnVistaSprites(u.Sprite, cx, cy) && VistaUnidad.RotuloPortaaviones(m.Px, m.Py, u.Dueno, partida.Local, (uint)m.Banderas, partida.AvionesABordo(u)) is { } rot)
				{
					var cr = Cerca(new Vector2(rot.X, rot.Y));
					textosFlotantes.Rotulos.Add(((int)cr.X, (int)cr.Y, rot.Texto));
				}
			}

			foreach (var camion in partida.Camiones)   // los camiones: base de sprite (+0x14) + rumbo, en el color de su dueño
			{
				var m = camion.Movil;
				var c = Cerca(new Vector2(m.Px, m.Py));
				objetos.Agregar(sprites, camion.BaseSprite + m.Rumbo, (int)c.X, (int)c.Y, OrdenDeDibujo.CapaUnidad(1), (int)c.Y, Tintes.De(colorDe(m.Dueno)));
			}
		}

		/// <summary>Los aviones en vuelo que corre el Motor (los que despegan de un aeródromo o de un portaaviones): cuerpo y sombra.</summary>
		void EncolarAvionesDelMotor()
		{
			foreach (var av in partida.Vuelo.OfType<OpenArsenal.Motor.Unidades.Avion>())
			{
				var c = Cerca(new Vector2(av.Px, av.Py));
				EncolarPiezas(Cuerpo(av.Tipo, (int)c.X, (int)c.Y, av.Sprite, av.Rumbo, 0, av.Dueno, (int)av.Banderas, 0, av.Espera54, av.B6e, av.Altura73, true, av.B4c),
					OrdenDeDibujo.CapaUnidad(av.Tipo), (int)c.Y);
				EncolarContaminado(av.Tipo, (int)c.X, (int)c.Y, av.Sprite, av.Rumbo, av.Banderas);
			}
		}

		/// <summary>Las unidades del archivo que el Motor no corre, mientras sigan en el juego: su cuerpo con los datos del archivo; las que vuelan avanzan su
		/// +0x6e cuando se ven y el jet echa su escape (FUN_00405705).</summary>
		void EncolarQuietosDelArchivo()
		{
			foreach (var a in quietosArchivo)
			{
				var u = a.U;
				if (FueraDelJuego(u.Id))
					continue;
				var c = Cerca(new Vector2(u.Px, u.Py));
				int cx = (int)c.X, cy = (int)c.Y;
				var enVuelo = u.Tipo >= 45;
				EncolarPiezas(Cuerpo(u.Tipo, cx, cy, u.Sprite, u.B4c[1], u.Propio.Length > 0 ? u.Propio[0] : 0, u.Dueno, (int)u.Banderas,
					!enVuelo && u.Tipo is (>= 22 and <= 24) or (>= 29 and <= 38) && u.Propio.Length > 2 ? u.Propio[2] : 0, u.U54, a.B6e, a.Altura, true, u.B4c[0]),
					OrdenDeDibujo.CapaUnidad(u.Tipo), cy);
				EncolarContaminado(u.Tipo, cx, cy, u.Sprite, u.B4c[1], u.Banderas);
				if (enVuelo && EnVistaSprites(u.Sprite, cx, cy))
				{
					efectosVista.Escape(u.Tipo, u.Px, u.Py, u.Sprite, u.B4c[1], u.Banderas, OrdenDeDibujo.CapaUnidad(u.Tipo));
					a.B6e = EfectosDeVista.Siguiente6e(u.Tipo, a.B6e);
				}
			}
		}

		// las fases de parpadeo del exe (DAT_004d4b5e / DAT_004d4b5d: el marcapasos FUN_004715e3 las invierte cada 10 cs), de la
		// presentación: la barra de recursos y los avisos de contaminado y de aviso
		readonly OpenArsenal.Motor.Marcapasos parpadeo = new();
		bool parpadeoArrancado;

		OpenArsenal.Godot.Sonido.Altavoz altavoz;
		OpenArsenal.Presentacion.Sonido.CanalSonidos canalSonidos;

		/// <summary>El mezclador del exe con sus bancos (FUN_0046b7ac: menus.sbk, sound01.sbk y la voz speech.eng) y el canal de sonidos del
		/// Motor enlazado a la partida; sin los archivos la partida corre muda y lo dice.</summary>
		void ArmarSonido(string v2)
		{
			try
			{
				var audio = Path.Combine(v2, "audio", "source-audios");
				altavoz = new OpenArsenal.Godot.Sonido.Altavoz();
				var banco = altavoz.ArmarBancos(v2);
				banco.CargarPartida(File.ReadAllBytes(Path.Combine(audio, "game.sbk")));   // FUN_004086ec: los sonidos de la partida desde la ranura 6
				AddChild(altavoz);
				canalSonidos = new OpenArsenal.Presentacion.Sonido.CanalSonidos(altavoz.Mezclador, banco);
				canalSonidos.Enlazar(partida);
				if (OS.GetEnvironment("OPENARSENAL_LOG_SONIDO") == "1") canalSonidos.Diagnostico = t => GD.Print($"[sonido] {t}");
				var mezclador = altavoz.Mezclador;
				partida.VozOcupada = mezclador.Siguiente;   // FUN_00443611 en el ciclo de los avisos
				ActualizarVistaSonido();
			}
			catch (System.Exception ex)
			{
				GD.PrintErr($"[openarsenal] sin sonido: {ex.Message}");
				altavoz = null;
				canalSonidos = null;
			}
		}

		/// <summary>La vista del jugador local para el oído del exe (FUN_0047b05d, FUN_0047affc): la esquina de la cámara envuelta en el mundo.</summary>
		void ActualizarVistaSonido()
		{
			if (canalSonidos == null) return;
			var v = GetViewport().GetVisibleRect().Size / camara.Zoom;
			var e = camara.Position - v / 2;
			canalSonidos.Vista = OpenArsenal.Presentacion.Sonido.VistaSonido.DeCamara(mundo.Ancho, mundo.Alto,
				(int)Mathf.PosMod(e.X, mundo.Ancho * Celda), (int)Mathf.PosMod(e.Y, mundo.Alto * Celda), (int)v.X, (int)v.Y);
		}

		CapaRuta capaRutaVivo;

		/// <summary>FUN_0040f367 (Indicadores.Actualizar, cada cuadro): con una enfocada del jugador local que tiene punto de reunión y grupo (vslots 0x84 y 0x1a4), su ruta
		/// (FUN_0040f5f5 → DrawPath) con el color de su dueño.</summary>
		CapaSeleccion capaSeleccionVivo;

		/// <summary>FUN_004185c7 (dibujo de cada unidad con +0x30 &amp; 1): su DeviceFocus, el principal (FUN_0041899d) si es la enfocada (DAT_004d6674) o la guía
		/// de su grupo (+0x31 &amp; 0x20) con un grupo elegido (DAT_004bab74 ≠ −1), si no el secundario (FUN_00418845); la vida y el combustible se ven
		/// con la fase de parpadeo DAT_004d4b5e o según el umbral de reparación del dueño (registro +0x3f) y la mitad del depósito.</summary>
		void IndicadoresDeSeleccion()
		{
			if (juego == null)
				return;
			if (capaSeleccionVivo == null)
				AddChild(capaSeleccionVivo = new CapaSeleccion(sprites));
			capaSeleccionVivo.Limpiar();
			textosFlotantes.Etiquetas.Clear();
			foreach (var s in juego.EnGrupos)   // la etiqueta de FUN_004185c7: el número de grupo y, en la guía, su nombre
				if (s is ObjetoPartida w && w.Enfoque() is { } e && !partida.Adentro.Any(u => u.Movil == w.Ocupante))
				{
					var c = Cerca(new Vector2(e.X, e.Y));
					var seleccion = ReferenceEquals(s, juego.Enfocada) && w.Marcada || w.Guia && w.Marcada && juego.HayGrupoElegido ? 2 : w.Marcada ? 1 : 0;
					if (VistaUnidad.Etiqueta((int)c.X, (int)c.Y, w.Grupo == 0xff ? -1 : w.Grupo, w.Guia ? w.NombreUnidad : null, seleccion, e.Color) is { } t)
						textosFlotantes.Etiquetas.Add((t.X, t.Y, t.Texto, OpenArsenal.Godot.Widgets.PintorGodot.ColorCamps(colorDe(e.Color), 10)));
				}
			foreach (var s in juego.Seleccionadas)
				if (s is ObjetoPartida w && w.Enfoque() is { } e)
				{
					var c = Cerca(new Vector2(e.X, e.Y));
					var principal = ReferenceEquals(s, juego.Enfocada) || (w.Guia && juego.HayGrupoElegido);
					capaSeleccionVivo.Agregar(e with { X = (int)c.X, Y = (int)c.Y }, principal, parpadeo.Fase5e, partida.RegistroDe(e.Color, 0x3f), colorDe);
				}

			// FUN_0040f367 → FUN_0040f45f: la enfocada pide su indicador de edificio (vslot 0x60 = FUN_00401f6e, verdadera en los edificios): esquinas, corazón y barra de vida
			if (juego.Enfocada is ObjetoPartida { Edificio: { } be } && be.Tipo < OpenArsenal.Motor.Datos.Edificios.VidaMax.Length && OpenArsenal.Motor.Datos.Edificios.VidaMax[be.Tipo] > 0)
			{
				var (px, py) = partida.PxDeEdificio(be);
				var c = Cerca(new Vector2(px, py));
				capaSeleccionVivo.AgregarEdificio((int)c.X, (int)c.Y, be.Tipo, be.Vida, be.Dueno, colorDe);
			}
		}

		void RutaDelEnfocado()
		{
			if (juego == null)
				return;
			var e = juego.EdificioConReunionEnfocado;
			var id = e != null ? partida.GrupoDeReunion(e) : null;
			var grupo = id != null ? partida.Edificios.FirstOrDefault(g => g.Id == id && g.Tipo == 14) : null;
			if (grupo == null)
			{
				capaRutaVivo?.Mostrar(new());
				return;
			}

			if (capaRutaVivo == null)
				AddChild(capaRutaVivo = new CapaRuta());
			capaRutaVivo.Mostrar(DrawPath.Dibujar(grupo.Puntos[5], grupo.Ruta.Select(r => (int)r).ToArray(), colorDe(grupo.Dueno),
				mundo.Ancho, mundo.Alto, (x, y) => { var v = Cerca(new Vector2(x, y)); return ((int)v.X, (int)v.Y); }));
		}

		CapaAlcance capaAlcanceVivo;
		(Vector2, int) alcanceClave;
		ulong alcanceUltimo;
		System.Action debugCadaCuadro;   // --debug-editor: la capa PutDebug con la cámara de cada cuadro
		System.Action rutaCadaCuadro;   // --ruta: la capa DrawPath se rehace con la cámara de cada cuadro
		Rect2 vistaActual;   // lo que ve la cámara (en el mundo) en este cuadro

		/// <summary>El dibujo de la partida en cada cuadro, como el exe: la lista de dibujo se vacía, cada objeto de las listas del Motor encola sus piezas
		/// (edificios, unidades y camiones, unidades del archivo, aviones en vuelo, plantas, efectos y proyectiles) y se dibuja en el orden de capas.</summary>
		void DibujarPartida()
		{
			var vc = GetViewport().GetVisibleRect().Size / camara.Zoom;
			vistaActual = new Rect2(camara.Position - vc / 2, vc);
			if (!parpadeoArrancado)
			{
				parpadeo.Arrancar(Widgets.RelojInterfaz.Ms());
				parpadeoArrancado = true;
			}
			parpadeo.Paso(Widgets.RelojInterfaz.Ms());
			if (alcanceClave != default && Engine.GetProcessFrames() - alcanceUltimo > 2)
			{
				alcanceClave = default;
				capaAlcanceVivo.Limpiar();   // el recuadro ya no pide el cuadro
			}

			objetos.Empezar();
			edificios.Encolar(partida.Edificios, partida.PxDeEdificio, Cerca, vistaActual, parpadeo.Fase5e, parpadeo.Fase5d);
			foreach (var (eb, ax, ay) in edificios.Vistos)   // FUN_00409e45 → vslot 0x310 del edificio que se ve
				if (EfectosDeVista.Humea(eb.Banderas, partida.ContadorRecuento % 12, partida.ContadorRecuento % 6))
					efectosVista.Humo(OpenArsenal.Motor.Datos.Edificios.Huella[eb.Tipo], ax, ay);
			EncolarUnidades();
			EncolarQuietosDelArchivo();
			EncolarAvionesDelMotor();
			arboles.Encolar(partida.Plantas, Cerca, vistaActual);
			efectos.Encolar(Cerca);
			efectosDeLaVista.Encolar(Cerca);
			proyectiles.Encolar(Cerca);
			objetos.Terminar();

			rutaCadaCuadro?.Invoke();
			RutaDelEnfocado();
			IndicadoresDeSeleccion();
			debugCadaCuadro?.Invoke();
		}

		/// <summary>Con --captura: guarda el cuaderno contado (…-cuaderno.png), el libro de récords (…-libro.png) y el destino (…-destino.png),
		/// pulsando la tecla que el flujo espera entre uno y otro; al final sale.</summary>
		bool ProcesarFin()
		{
			if (captura == null || !(salir || captura != null))
				return false;
			cuadrosFin++;
			string Guardar(string sufijo)
			{
				var ruta = captura.Replace(".png", $"-{sufijo}.png");
				if (DisplayServer.GetName() != "headless") GetViewport().GetTexture().GetImage().SavePng(ruta);   // sin ventana (--headless) no hay imagen: quedan los pasos en el log
				GD.Print($"[openarsenal] captura {ruta} · pasos {string.Join(" | ", fin.Pasos)}");
				cuadrosFin = 0;
				capturaFin++;
				return ruta;
			}

			switch (capturaFin)
			{
				case 0 when fin.Actual == Fin.FinDePartida.Etapa.EsperaTecla && cuadrosFin > 120:
					Guardar("cuaderno");
					fin.Pulsar();
					break;
				case 1 when fin.Actual == Fin.FinDePartida.Etapa.Documentos && cuadrosFin > 90:
					Guardar("documento");
					capturaFin = 1;   // puede haber varios documentos
					fin.Pulsar();
					break;
				case 1 when fin.Actual == Fin.FinDePartida.Etapa.Libro && cuadrosFin > 150:
					Guardar("libro");
					fin.Pulsar();
					break;
				case 1 when fin.Actual == Fin.FinDePartida.Etapa.Destino:
					capturaFin = 2;
					break;
				case 2 when fin.Actual == Fin.FinDePartida.Etapa.Destino && cuadrosFin > 10:
					Guardar("destino");
					GetTree().Quit();
					break;
			}

			return true;
		}

		void Dibujar()
		{
			sprite.Texture = frames[camion.Rumbo & 15];
			sprite.Position = new Vector2(camion.Px, camion.Py);
			camara.Position = sprite.Position;
		}

		public override void _Process(double delta)
		{
			if (partida != null)
			{
				var mover = juego == null ? Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down") : Vector2.Zero;   // con la interfaz, las flechas son FUN_0041eb79
				if (mover != Vector2.Zero)
				{
					var p = camara.Position + mover * (float)(600 * delta);
					camara.Position = new Vector2(Mathf.PosMod(p.X, mundo.Ancho * Celda), Mathf.PosMod(p.Y, mundo.Alto * Celda));
				}

				// NOTA DEL REMAKE: el exe corre a lo más un tick por vuelta, así que tras un tirón (otra aplicación, la ventana arrastrada) sigue donde iba; aquí se recupera
				// a lo más una décima de segundo, que sostiene la velocidad hasta en 10 cuadros por segundo
				acumulado = System.Math.Min(acumulado + delta, System.Math.Max(PasoTick, 0.1));
				if (juego?.FueraDeLaPartida == true)   // la pantalla de guardar tapa la partida: el exe cambió el manejador del cuadro y la partida no corre
					acumulado = 0;
				ActualizarVistaSonido();
				while (acumulado >= PasoTick && (tick < ticksMax || (finArg && !partida.Terminada && fin == null) || (Probando && !partida.Terminada)))
				{
					acumulado -= PasoTick;
					if (tick == derrotarCpuEn)   // con eventos: el resumen del fin suma los eventos, no los puntos
						for (var faltan = puntosLocal; faltan > 0; faltan -= 255)
							partida.Puntuar(partida.Local, 7, System.Math.Min(faltan, 255), null, 0xff);
					if (tick == derrotarCpuEn)
						for (var j = 0; j < 8; j++)
							if (j != partida.Local && partida.RegistroDeFin(j).Presente)
								partida.Registro504[j] |= 4;
					if (partida.Pausada)   // FUN_0041f223: en pausa solo el ciclo de los avisos (FUN_004436e4)
					{
						partida.TickAvisos();
						continue;
					}
					partida.Tick();
					juego?.AlTick();
					canalSonidos?.Vaciar();
					efectosVista.Tick();
					textosFlotantes?.TrasTick(partida.TextosPuntos);
					tick++;
				}

				if (Probando && partida.Terminada)
				{
					// FUN_0044dfcb: con el modo de editor o de prueba (DAT_004d6678 & 0x18) el fin no pasa por el cuaderno: sale del modo (FUN_0047698c) y va al menú (FUN_00441e30)
					VolverAlMenu();
					return;
				}

				if (finArg && partida.Terminada)
				{
					if (fin == null)
					{
						fin = new Fin.FinDePartida(partida, colorDe, campania, altavoz?.Mezclador);
						// el fin es de 640×480: el exe pone ese modo (FUN_0042157a(0x280, 0x1e0)) y llena el monitor; aquí se escala a la ventana con 4:3, sobre
						// negro, encima de la pantalla de partida (capa 50) y debajo del cursor (100); la partida ya no recibe el ratón
						var v = GetViewport().GetVisibleRect().Size;
						var k = Mathf.Min(v.X / 640f, v.Y / 480f);
						var fondo = new CanvasLayer { Layer = 95 };
						fondo.AddChild(new ColorRect { Color = Colors.Black, Size = v, MouseFilter = Control.MouseFilterEnum.Ignore });
						AddChild(fondo);
						var capa = new CanvasLayer { Layer = 96, Transform = new Transform2D(0, new Vector2(k, k), 0, new Vector2((v.X - 640 * k) / 2, (v.Y - 480 * k) / 2)) };
						capa.AddChild(fin);
						AddChild(capa);
						if (juego != null) juego.SoloCursor = true;
						GD.Print($"[openarsenal] fin de la partida en el tick {tick}");
					}

					if (ArgsJuego != null && fin.Terminado)
					{
						// el destino del fin: reiniciar la partida o volver al menú principal del juego
						if (fin.SiguienteEscenario != null)   // campaña: ganó, sigue el siguiente escenario del .acf (FUN_004410fc → FUN_0044109e)
						{
							ArgsJuego["partida"] = fin.SiguienteEscenario;
							GetTree().ChangeSceneToFile("res://Principal.tscn");
						}
						else if (fin.Reiniciar)   // «Restart this game?» → sí: FUN_00408713 recarga el escenario y arranca (FlujoFin.CargarYEmpezar)
							new Fin.EjecutorFlujoFin()
								.Paso(21, () => GetTree().ChangeSceneToFile("res://Principal.tscn"))   // arranca la partida (~FUN_0044f772)
								.Paso(22, () => { })   // reinicia la vista (vslot 0x148): la escena nueva nace con la suya
								.Paso(23, () => { })   // agenda ~FUN_0040858a: lo hace la escena al cargar
								.Ejecutar("FUN_00408713", OpenArsenal.Motor.Partida.CargarYEmpezar(true));
						else { ArgsJuego = null; Juego.Juego.Volviendo = true; GetTree().ChangeSceneToFile("res://Juego/Juego.tscn"); }
						return;
					}

					if (ProcesarFin())
						return;
				}

				DibujarPartida();
				if (tick >= ticksMax && salir)   // también con --fin: la prueba del instalador abre la partida desde el menú (herramientas/probar-instalador-linux.sh)
				{
					GD.Print($"[openarsenal] salida · tick {tick} · datos {(Recursos() != null && Directory.Exists(Datos.Originales()) ? "sí" : "NO")} · sonido {(canalSonidos != null ? "sí" : "NO")} · edificios {partida.Edificios.Count} · metal {string.Join(" ", partida.Metal)}");
					GetTree().Quit();
					return;
				}

				if (tick >= ticksMax && !finArg && captura != null && ++cuadrosTrasFin > 5)
				{
					GetViewport().GetTexture().GetImage().SavePng(captura);
					GD.Print($"[openarsenal] captura {captura} · tick {tick} · sonidos {canalSonidos?.Aceptados}/{canalSonidos?.Pedidos} (por clase, aceptados/pedidos: lugar {canalSonidos?.AceptadosPorClase[0]}/{canalSonidos?.PedidosPorClase[0]} · voz {canalSonidos?.AceptadosPorClase[1]}/{canalSonidos?.PedidosPorClase[1]} · acuse {canalSonidos?.AceptadosPorClase[2]}/{canalSonidos?.PedidosPorClase[2]} · fuego {canalSonidos?.AceptadosPorClase[3]}/{canalSonidos?.PedidosPorClase[3]}; sin banco: {string.Join(",", canalSonidos?.SinBanco ?? new System.Collections.Generic.SortedSet<int>())}) · metal {string.Join(" ", partida.Metal)} · efectos {efectos.Cuenta()} · de la vista {efectosVista.Lista.Count} (en vuelo {string.Join(" ", quietosArchivo.Where(a => a.U.Tipo >= 45 && !FueraDelJuego(a.U.Id)).Select(a => $"{a.U.Tipo}@{a.U.Px / 24},{a.U.Py / 24}"))}; del Motor {string.Join(" ", partida.Vuelo.OfType<OpenArsenal.Motor.Unidades.Avion>().Select(a => $"{a.Id}:{a.Tipo}@{a.Px / 24},{a.Py / 24}"))}) · proyectiles {partida.Proyectiles.Count}{(partida.Proyectiles.Count > 0 ? $" ({partida.Proyectiles[0].P.X / 24},{partida.Proyectiles[0].P.Y / 24})" : "")} · unidades con partes {string.Join(" ", partida.Unidades.Where(u => u.Partes.Count > 0).Take(3).Select(u => $"{u.Movil.Px / 24},{u.Movil.Py / 24}:{u.Partes.Count}"))} · puntos flotantes {textosFlotantes.Creados.Count} {string.Join(" ", textosFlotantes.Creados.Take(4).Select(t => $"{t.X / 24},{t.Y / 24}:{t.Puntos}@{t.Tick}"))} · {textosFlotantes.Estado()}");
					GetTree().Quit();
				}

				return;
			}

			acumulado += delta;
			while (acumulado >= PasoTick && tick < ticksMax)
			{
				acumulado -= PasoTick;
				camion.Seguir();
				camion.Tick();
				tick++;
			}

			Dibujar();
			if (tick >= ticksMax && captura != null && ++cuadrosTrasFin > 5)
			{
				GetViewport().GetTexture().GetImage().SavePng(captura);
				GD.Print($"[openarsenal] captura {captura} · tick {tick} · camión en {camion.Celda & 0xff},{camion.Celda >> 8}");
				GetTree().Quit();
			}
		}
	}
}
