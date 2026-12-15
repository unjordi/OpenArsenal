using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Godot.Juego;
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
	/// <summary>El editor de escenarios: soltar sobre el mapa, los paneles laterales, el HUD del editor, el generador, guardar y cargar y sus teclas.</summary>
	public partial class InterfazPartida
	{
		/// <summary>Lo que FUN_00474b6d pide a la partida al soltar el ratón sobre el mapa. Fuera del editor solo el cursor, el aviso y la obra
		/// (la orden por red es del 0.4); en el editor la celda de colocar (FUN_00458cc6 con la huella y el prototipo en mano), el edificio
		/// nuevo, la zona de la mina, PutMedia y la baldosa.</summary>
		sealed class Suelta : ISoltarMapa, IColocacionEditor
		{
			public InterfazPartida J;
			public void AplicarGenerado() => J.acc.AplicarGenerado();
			public int Celda(out int x, out int y)
			{
				short cx = 0, cy = 0;
				var t = ColocacionEditor.Celda(this, ref cx, ref cy);   // FUN_00458cc6: también fuera del editor (0x474cd6)
				(x, y) = (cx, cy);
				return t;
			}

			public object CrearEdificio(int tipo, int dueno, int x, int y)
			{
				var e = J.partida.CrearEdificio(tipo, dueno, dueno, x, y);
				GD.Print($"[editor] edificio {tipo} dueño {dueno} en ({x},{y}) huella {e.Huella}");
				return e;
			}

			public int Huella(object edificio) => ((OpenArsenal.Motor.Unidades.Edificio)edificio).Huella;
			public void RestaurarMina(int x, int y, int huella)
			{
				var antes = J.partida.Mundo.Celdas.ToArray();
				J.partida.RestaurarMina(x, y, huella);
				J.Refrescar(antes);
				GD.Print($"[editor] zona de la mina ({x},{y}) huella {huella} restaurada");
			}

			public void CrearPutMedia() { }   // la capa PutMedia la crea InterfazPartida al entrar al pincel (CapaPutMedia, perezosa)
			public (int X, int Y) CeldaDelRaton() => J.CeldaBajo();
			public void PonerBaldosa(int x, int y)
			{
				var m = J.partida.Mundo;
				m.PonerCelda(x, y, m.Celda(x, y) & 0xff00 | J.Medio ?? 0);   // FUN_00430dd9
				J.CeldaCambiada?.Invoke(x, y);
				GD.Print($"[editor] baldosa {J.Medio} en ({x},{y})");
			}

			public void Aviso(int clase, int jugador, int mensaje, int argumento) => J.partida.Avisar(clase, jugador, mensaje, 0xffff, argumento);
			public void CursorDelMapa()
			{
				if (!J.EnElBorde)
					J.Actualizar();
			}

			// IColocacionEditor
			public Raton Raton => J.ui.Raton;
			public (short X0, short Y0, short X1, short Y1) Vista => (0, 0, (short)(J.GetViewport().GetVisibleRect().Size.X - 1), (short)(J.GetViewport().GetVisibleRect().Size.Y - 1));
			public void CrearHuella() { }   // la huella la crea InterfazPartida al tomar un prototipo (CapaHuella, perezosa)
			public (short X, short Y) CeldaRaton() => ((short)J.CeldaBajo().X, (short)J.CeldaBajo().Y);
			public bool PuedeColocar(short x, short y) => Partida.CabeEn(J.partida.Mundo, J.g.EnMano, x, y);
			public byte TipoPrototipo => (byte)J.g.EnMano;
		}

		/// <summary>Los datos de los paneles laterales del editor sobre la partida: el campamento local y sus registros (+1 CPU, +2 color, +3
		/// nación, +4 comandante, +0x3c…0x3e personalidad, +0x49), la ciudad, la baldosa del pincel y las acciones de sus botones por la función
		/// del exe que llaman.</summary>
		sealed class Laterales : IDatosLaterales
		{
			public InterfazPartida J;
			public Motor.Archivos.Jugador[] Jugadores = System.Array.Empty<Motor.Archivos.Jugador>();
			public byte Local => (byte)J.partida.Local;
			public byte Byte(int c, int d) => J.partida.RegistroDe(c, d);
			public string Nombre(int c) => Jugadores.FirstOrDefault(j => j.Indice == c)?.Nombre ?? "";
			static readonly string[] Nombres = { "House", "Factory", "fUrnace", "Shipyard", "Airfield", "Refinery", "Tech center", "Bunker", "Rotonde", "Radar", "Hq", "Platform", "Mine" };
			public string NombreEdificio(int t) => Nombres[t];
			public char TeclaEdificio(int t) => "HFUSARTBOD QPM"[t];
			public void CambiarComandante(int c, int k) => J.partida.FijarComandante(c, k);
			public byte[] Ciudad { get; set; } = new byte[0x20];
			public ushort OpcionesPartida => OpenArsenal.Godot.Juego.ConfiguracionJuego.OpcionesPartida;   // DAT_004c835a
			public int Valor4f04 => J.baldosa;
			public byte[] AutorOfuscado { get; } = System.Text.Encoding.Latin1.GetBytes("Editor").Select(b => (byte)(b + 'c')).Concat(new byte[26]).ToArray();

			public System.Action<OpenArsenal.Presentacion.Widgets.Button> Accion(uint f) => f switch
			{
				0x004751e1 => b => { J.pincel = false; J.Medio = null; J.acc.EmpezarDelBoton(b); },                       // el botón de un edificio (DAT_004d675c + 0x40 = tipo)
				0x00474ffb => _ => { if (J.pincel) J.QuitarPincel(); else J.ActivarPincel(J.baldosa); },   // «Put Media»
				0x004768de => _ => J.GuardarEscenario(),                                     // «MAKE GAME»
				0x0043be2d => _ => Presentacion.Widgets.AccionesEditor.BorrarMapa(J.DatosEd),   // «Make Camps»: pregunta antes de borrar el nivel (FUN_0043be2d)
				0x00476a94 => _ => J.AbrirNuevoPaisaje(),                                    // «New Landscape»
				0x00475e0e => _ => PantallaAyuda.Abrir(J.uiLat, new AyudaArchivos(J.Editor)),         // «HELP»
				0x004408df => b => OpenArsenal.Godot.Juego.ConfiguracionJuego.Rangos((b.Estado & 0x20) != 0),   // FUN_004408df «Play with Ranks»: FUN_00409648(estado del botón >> 5 & 1) = bit 0x80 de las opciones, 0x10 de la configuración y la graba
				0x004766cb => _ => J.Jugar(),                                                // «TEST GAME»
				0x00476114 => _ => { Presentacion.Widgets.AccionesEditor.AlternarAutoJugador(J.DatosEd); J.partida.FijarCpu(J.partida.Local, J.DatosEd.AutoJugador[J.partida.Local] != 0); },   // «Auto Player» del observador
				0x00475bc3 => _ => Presentacion.Widgets.AccionesEditor.JugarConRangos(J.DatosEd),   // «SUBMIT GAME» (FUN_00475bc3): sin el rango 9 solo avisa; el servidor de rangos es del 0.4
				_ => null,
			};

			public System.Action<int> AlCambiar(uint f) => f switch
			{
				0x00475162 => v => J.partida.FijarRangoJefe(Local, v),                       // el byte +0x49 del campamento local
				0x00475003 => v => J.baldosa = PanelesLaterales.Pincel(J.uiLat, v, true),    // DAT_004c4f04
				0x004750d1 => v => J.CambiarLocal(v),                                       // el campamento local
				_ => null,
			};
		}

		/// <summary>El HUD del editor (FUN_00477879 por <see cref="ArmadoHud.Armar"/>) en la interfaz de los paneles: Pantalla 8 (editor) o 0x28 (con los rangos); los paneles
		/// laterales que le tocan (FUN_00476f3b, FUN_00476724) los arma <see cref="Laterales"/>.</summary>
		sealed class HudEd : IArmadoHud, IRocola
		{
			public InterfazPartida J;
			public byte PantallaV = 8;
			public (short X, short YVista, short Ancho) Vista => (0, AltoLateral - 25, (short)(J.GetViewport().GetVisibleRect().Size.X / J.escalaLat));
			// las carpetas de opciones del editor leen las mismas globales que las de la partida (configuración y partida): las da el HUD de la partida
			DatosPantalla Juego => J.datosPantalla ??= new DatosPantalla { J = J };
			public byte Opciones => Juego.Opciones;
			public byte Pantalla => PantallaV;
			public byte Modo => 1;
			public bool MiniMapa => Juego.MiniMapa;
			public (bool, bool, bool) Radares => Juego.Radares;
			public int Radar => Juego.Radar;
			public byte Sonido => Juego.Sonido;
			public byte Velocidad => Juego.Velocidad;
			public byte Reparacion => Juego.Reparacion;
			public byte Opciones3601 => Juego.Opciones3601;
			public ushort OpcionesPartida => Juego.OpcionesPartida;
			public byte[] Volumenes => Juego.Volumenes;
			public IGruposControl Grupos => J.g;
			public System.Collections.Generic.IReadOnlyList<ModoVideo> Modos => Juego.Modos;
			public IRocola Rocola => this;
			public bool Sonando => J.Rocola?.Sonando ?? false;
			public bool EnPausa => J.Rocola?.EnPausa ?? false;
			public string Marquesina(int ancho, byte fuente) => J.Rocola?.TextoMarquesina(ancho, fuente);
			public ListaExe<OpenArsenal.Presentacion.Sonido.CancionObj> Canciones => J.Rocola?.Lista;
			public System.Action<OpenArsenal.Presentacion.Widgets.Button> Accion(uint f) => f switch
			{
				0x00475e0e => _ => PantallaAyuda.Abrir(J.uiLat, new AyudaArchivos(J.Editor)),   // la carpeta de juego: «HELP»
				0x00475d26 => _ => Presentacion.Widgets.Guardar.Rapido(J.uiLat, J.Guardado, J.Guardado),   // «Guardar» (en el editor, nombre.map)
				0x00475cf9 => _ => Presentacion.Widgets.Guardar.Como(J.uiLat, J.Guardado, J.Guardado),     // «Guardar como»
				0x00475d9f => _ => J.VolverAlEditor(),                                  // tras TEST GAME: de vuelta al editor
				0x00475dff => _ => J.acc.AbrirGenerador(),                            // «NEW»: la pantalla del generador de mapas (FUN_0043b1d9)
				0x00475d69 => _ => Flujo.SalirConFundido(J.uiLat, J.Guardado, J.Guardado.Pantalla(0x00475d51), null),   // «LOAD» (FUN_00475d69): FUN_0044144f(FUN_00475d51): el selector de los .map
				0x00475822 => _ => new OpenArsenal.Godot.Fin.EjecutorFlujoFin().Paso(24, () => J.Preguntar(0x2eb, () => J.VolverAlMenu?.Invoke())).Ejecutar("FUN_00475822", OpenArsenal.Motor.Partida.PreguntarSalir()),   // salir: la pregunta de salir
				0x0046adf1 => _ => J.Rocola?.Detener(),                                   // la carpeta MUSIC: parar, tocar, pausa, siguiente y buscar
				0x0046ae2a => _ => J.Rocola?.Tocar(),
				0x0046ae12 => _ => J.Rocola?.Pausar(),
				0x0046adac => _ => J.Rocola?.Siguiente(),
				0x0046abea => _ => J.Rocola?.AbrirExplorador(OpenArsenal.Godot.Sonido.ArchivosRocolaGodot.CarpetaMusica),
				_ => Juego.Accion(f),   // la carpeta de opciones (Display Size, minimapa, profundidad, reparación, velocidad…) como en la partida
			};

			/// <summary>El potenciómetro de la música (FUN_0047524c): el volumen de la rocola; a 0 la detiene. Los demás potenciómetros, como en la partida.</summary>
			public System.Action<int> AlCambiar(uint f) => J.Rocola != null && f == 0x0047524c ? v => { J.Rocola.Volumen = (byte)v; J.uiLat?.Mezclador?.Volumen(8, 8, v); if (v == 0) J.Rocola.Detener(); } : Juego.AlCambiar(f);
			public void Laterales(uint f)
			{
				if (f == 0x00476f3b)
					PanelesLaterales.Editor(J.uiLat, J.vistaLatField, J.datosLat, Enumerable.Range(56, 13).Select(k => (ushort)k).ToArray());
				else if (f == 0x00476724)
					PanelesLaterales.Rangos(J.uiLat, J.vistaLatField, J.datosLat);
				else if (f == 0x004764bf)
					PanelesLaterales.Observador(J.uiLat, J.vistaLatField, J.datosLat);
			}
		}

		/// <summary>Entra al modo editor (DAT_004d6678 |= 8).</summary>
		public void EntrarEditor()
		{
			Editor = true;
			partida.ModoEditor = true;
			g.Editor = true;
			rotulo = new Label { Position = new Vector2(140, 96) };
			rotulo.AddThemeColorOverride("font_color", Colors.White);
			rotulo.AddThemeColorOverride("font_outline_color", Colors.Black);
			rotulo.AddThemeConstantOverride("outline_size", 4);
			var capa = new CanvasLayer { Layer = 90 };
			capa.AddChild(rotulo);
			AddChild(capa);
			escalaLat = GetViewport().GetVisibleRect().Size.Y / AltoLateral;
			dibujoLat.Scale = new Vector2(escalaLat, escalaLat);
			uiLat = new Interfaz { Fuentes = PintorGodot.Fuentes, ColorJugador = (j, t) => PintorGodot.ColorCamps(j, t), Animar = true, Paleta = PintorGodot.Paleta("gamepal"), AnchoPantalla = 1024, AltoPantalla = 768 };
			uiLat.Texto = id => id == 0 ? "" : id < mensajes.Length ? mensajes[id].Split('$')[0] : $"#{id}";
			uiLat.Recorte = new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = 1023, Y1 = 767 };
			var vistaLat = vistaLatField = uiLat.RaizNueva(0, 0, 0, 0);   // FUN_0047daa3
			datosLat = new Laterales { J = this };
			try
			{
				datosLat.Jugadores = partida.ComoEscenario().Jugadores.ToArray();
			}
			catch (System.InvalidOperationException)
			{
			}

			if (datosLat.Jugadores.FirstOrDefault(j => j.Indice == partida.Local) is { } jl)
				System.Array.Copy(jl.CiudadCruda ?? System.Array.Empty<byte>(), datosLat.Ciudad, System.Math.Min(0x20, jl.CiudadCruda?.Length ?? 0));
			acc = new AccionesEditor(g)
			{
				Nombre = "escenario-editor", PartidaActiva = true, Local = () => partida.Local, Clima = (byte)partida.Mundo.Clima,
				EscribirByte49 = (j, v) => partida.FijarRangoJefe(j, v), Fuera = FueraEditor,
				CargarBancos = () => partida.Mundo.Clima = acc.Clima,   // FUN_0046f587 (InitMainInterfaceSprites): los bancos de sprites son los del clima DAT_004ca11d (sprites, sprites01 y el del clima); el atlas lo carga la recarga de abajo
				CargarTerreno = Rehacer,   // FUN_0043f2fb
			};
			partida.FijarProbSiembra(0, opcionesGen[0]);
			partida.FijarProbSiembra(1, opcionesGen[1]);
			partida.FijarProbSiembra(2, opcionesGen[2]);
			(partida.DensidadRocasAgua, partida.DensidadPiedras, partida.DensidadRocasArena, partida.DensidadRecursos) = (opcionesGen[3], opcionesGen[4], opcionesGen[5], opcionesGen[6]);
			if (!SinMusica)
			{
				Rocola?.Cerrar();
				Rocola = CrearRocola(uiLat);
				if (Rocola.Iniciar())
					Rocola.Siguiente();
				GD.Print($"[musica] editor: {Rocola.Lista.Cuenta} canciones · volumen {Rocola.Volumen}");
			}

			hudEd = new HudEd { J = this };
			barraHud = ArmadoHud.Armar(uiLat, hudEd);   // el HUD y, por su Pantalla, el panel lateral del editor
			if (rangosAlRecargar)
			{
				rangosAlRecargar = false;
				acc.Rangos = true;
				EntrarRangos();
			}

			GD.Print("[editor] modo editor encendido");
		}

		/// <summary>FUN_00458c93: empieza a colocar el edificio del tipo (el prototipo en mano).</summary>
		public void ColocarEdificio(int tipo)
		{
			pincel = false;
			Medio = null;
			acc.Empezar((byte)tipo);   // FUN_004751bc: aplica el mapa generado pendiente, termina lo que se colocaba y empieza el tipo
			GD.Print($"[editor] colocando el tipo {tipo}");
		}

		/// <summary>FUN_00474ffb: el pincel de terreno con la baldosa (DAT_004c4f04) que se dibuja bajo el ratón.</summary>
		public void ActivarPincel(byte baldosa)
		{
			if (g.Colocando)
				g.TerminarColocar();
			pincel = true;
			this.baldosa = baldosa;
			Medio = baldosa;
			GD.Print($"[editor] pincel de terreno, baldosa {baldosa}");
		}


		/// <summary>FUN_00475003: el valor del contador de la baldosa; FUN_00474ffb apagado.</summary>
		void QuitarPincel()
		{
			pincel = false;
			Medio = null;
		}

		/// <summary>FUN_004750d1: el campamento local pasa a ser <paramref name="v"/> (0–7): su ciudad y su byte +0x49 en el panel, y la vista centrada en su ciudad.</summary>
		void CambiarLocal(int v)
		{
			uiLat.CentrarVista ??= (x, y) => Centrar?.Invoke(x, y);
			EleccionCampamento.Elegir(uiLat, new EleccionLocal { J = this }, (byte)(v & 7));   // FUN_004750d1
			GD.Print($"[editor] campamento local {v & 7}");
		}

		/// <summary>Lo que FUN_004750d1 lee y cambia: el campamento local (DAT_004c835c), el nombre de su ciudad, su byte +0x49 y la celda de su base.</summary>
		sealed class EleccionLocal : IEleccionCampamento
		{
			public InterfazPartida J;
			public byte Local
			{
				get => (byte)J.partida.Local;
				set
				{
					J.partida.Humano = value & 7;
					J.g.JugadorLocal = J.cp.Local;
				}
			}

			public byte[] Ciudad(int campamento)
			{
				System.Array.Clear(J.datosLat.Ciudad);
				var nombre = System.Text.Encoding.Latin1.GetBytes(J.partida.CiudadDeCampamento(campamento));
				System.Array.Copy(nombre, J.datosLat.Ciudad, System.Math.Min(0x1f, nombre.Length));
				return J.datosLat.Ciudad;
			}

			public byte Byte49(int campamento) => (byte)J.partida.RegistroDe(campamento, 0x49);
			public (byte X, byte Y) Posicion(int campamento)
			{
				var pos = J.partida.EntradaHqDe(campamento & 7) & 0xffff;
				return pos == 0xffff ? ((byte)0xff, (byte)0xff) : ((byte)(pos & 0xff), (byte)(pos >> 8));
			}
		}

		void Avisar(string texto)
		{
			GD.Print($"[editor] aviso: {texto}");
			OkPanel.Aviso(uiLat, System.Text.Encoding.Latin1.GetBytes(texto + "\0"), null);   // FUN_0047583d: la caja con OK
		}


		/// <summary>DAT_004d6678 &amp; 0x10: la partida de prueba del editor (TEST GAME), con el panel del observador.</summary>
		bool pruebaDelEditor;

		/// <summary>Quien dibuja capas solo del editor (PutDebug) las quita al pasar a jugar.</summary>
		public System.Action AlSalirDelEditor;
		EditorDatos datosEd;
		EditorDatos DatosEd => datosEd ??= new EditorDatos { J = this };

		/// <summary>Lo que las acciones de los botones del editor (Widgets.AccionesEditor) leen y llaman fuera de la interfaz: los modos de pantalla, el rango del perfil y las
		/// funciones del exe que resuelve el editor de Godot (<see cref="Paso"/>).</summary>
		sealed class EditorDatos : IAccionesEditor
		{
			public InterfazPartida J;
			public byte ModoPantalla { get => J.hudEd.PantallaV; set => J.hudEd.PantallaV = value; }
			public byte Marca4c4d6c { set { } }
			public ushort OpcionesPartida => OpenArsenal.Godot.Juego.ConfiguracionJuego.OpcionesPartida;   // DAT_004c835a
			public byte[] AutoJugador { get; } = new byte[8];
			public byte Local => (byte)J.partida.Local;
			public byte Perfil40ac => (byte)(OpenArsenal.Godot.Juego.PerfilesJuego.EnUso()?.Rango ?? 0);
			public byte NombrePartida { get; set; }
			public byte ModoPartida { get; set; }
			public byte ModoPrevio { set { } }
			public uint Manejador { set { } }
			public uint Puntero4bc19c { set { } }
			public bool PaletaDelMenu => false;
			public Raton Raton => J.uiLat.Raton;
			public string Texto(ushort id) => J.uiLat.Texto(id);

			public void Paso(uint f, params object[] a)
			{
				switch (f)
				{
					case 0x004757a3:   // FUN_004757a3(texto, función al aceptar, 0): la pregunta
						J.Pregunta((string)a[0], (uint)a[1]);
						break;
					case 0x0047d80b: J.uiLat.MarcarId((ushort)(int)a[0]); break;
					case 0x004750d1: J.CambiarLocal((int)a[0]); break;
					case 0x0044f0e2: J.partida.RearmarNombres(); break;   // FUN_0044f0e2: las bolsas de nombres y el nombre de cada unidad
					case 0x0044f203: J.partida.DesplegarEjercito(); break;   // Play with Ranks reparte el ejército
					case 0x00476470: case 0x00476140:   // la lista de mensajes y los paneles de recursos: los arma la pantalla de partida (PantallaPartida.Armar)
					case 0x004764bf: break;   // el panel del observador lo arma la pantalla de partida (DatosPantalla.Laterales)
					case 0x00477879:   // FUN_00477879: la pantalla de partida con la carpeta del juego «volver al editor» (0xf7)
						if (J.ConHud) J.ArmarPantalla(J.MarcoMinimapa);
						else J.barraHud = ArmadoHud.Armar(J.uiLat, J.hudEd);
						break;
					case 0x00431008: J.partida.RevelarMapa(); break;
					case 0x0043108e: J.partida.ReiniciarNiebla(); break;
					case 0x0047583d:   // FUN_0047583d(texto, 0): un aviso
						J.Avisar(((string)a[0]).Split('$')[0]);
						break;
					default:
						GD.PushWarning($"[editor] paso sin conectar: FUN_{f:x8}");
						break;
				}
			}
		}

		/// <summary>Una pregunta con su texto cuya aceptación llama a la función del exe en esa dirección (FUN_004757a3).</summary>
		void Pregunta(string texto, uint alAceptar) =>
			OkPanel.Pregunta(uiLat, System.Text.Encoding.Latin1.GetBytes(texto + "\0"), () =>
			{
				switch (alAceptar)
				{
					case 0x0043bc84: AbrirCampamentos(); break;   // FUN_0043bc84: «Make Camps»
					case 0x004769f8: GuardarImagen(); break;      // «mapsave.pcx»
					case 0x00476a1f: CargarImagen(); break;       // «mapload.pcx»
					case 0x00475ba2: Avisar("SUBMIT GAME: el servidor de rangos es de la red (0.4)"); break;
				}
			}, null);

		/// <summary>FUN_004757a3: una pregunta con su texto que acepta o cancela.</summary>
		void Preguntar(ushort texto, System.Action aceptar) =>
			OkPanel.Pregunta(uiLat, System.Text.Encoding.Latin1.GetBytes(uiLat.Texto(texto) + "\0"), aceptar, null);

		/// <summary>FUN_004769f8 (FUN_0043be6a): la imagen de las bandas del mapa en «mapsave.pcx» (FUN_0045c8ed) junto a los escenarios.</summary>
		void GuardarImagen()
		{
			var ruta = Path.Combine(DirEscenarios(), "mapsave.pcx");
			Directory.CreateDirectory(DirEscenarios());
			File.WriteAllBytes(ruta, partida.ImagenDeBandas());
			Avisar($"{ruta} guardado");
		}

		/// <summary>FUN_00476a1f (FUN_0043bf8a): «mapload.pcx» da la rejilla nueva (cada celda con el tile de su banda), el generador de mapas la completa (FUN_0043b924) y la vista
		/// se rehace. Sin el archivo, «%s does not exist!».</summary>
		void CargarImagen()
		{
			var ruta = Path.Combine(DirEscenarios(), "mapload.pcx");
			if (!File.Exists(ruta))
			{
				Avisar(mensajes[942].Split('$')[0].Replace("%s", "mapload.pcx"));
				return;
			}

			var q = partida.CargarMapaDeImagen(File.ReadAllBytes(ruta), out _);
			var temporal = Path.Combine(DirEscenarios(), "recarga-editor.map");
			File.WriteAllBytes(temporal, Motor.Infra.GuardarPartida.Escribir(q.ComoEscenario(), false));
			GD.Print($"[editor] imagen {ruta} cargada: {q.Mundo.Ancho}×{q.Mundo.Alto}");
			CargarEscenario?.Invoke(temporal);
		}

		/// <summary>FUN_0043b1d9 («NEW»): la pantalla del generador de mapas sobre una partida nueva; al terminar entrega la partida generada y el editor la recarga (FUN_0043b9f8 deja la
		/// pantalla del editor, FUN_00475d7b).</summary>
		GeneradorEditor generadorAbierto;

		void AbrirGeneradorDeMapas(byte modo = 3)
		{
			if (uiLat.BuscarId(0x10c) != null)
				return;
			var gen = new GeneradorEditor(uiLat, partida, nueva =>
			{
				if (nueva == null)
					return;
				var ruta = Path.Combine(DirEscenarios(), "recarga-editor.map");
				Directory.CreateDirectory(DirEscenarios());
				File.WriteAllBytes(ruta, Motor.Infra.GuardarPartida.Escribir(nueva.ComoEscenario(), false));
				GD.Print($"[editor] mapa generado {nueva.Mundo.Ancho}×{nueva.Mundo.Alto}, {nueva.Edificios.Count} edificios");
				CargarEscenario?.Invoke(ruta);
			}, modo);
			gen.Camara = Camara;
			acc.OpcionesGuardadas = acc.Opciones;   // DAT_004ca292: las opciones de antes, que SalirGenerador (FUN_0043b9f8) recupera
			gen.BotonGenerar = acc.BotonGenerar;     // FUN_0043ba1d con las funciones del generador por FueraEditor
			generadorAbierto = gen;
			vistaLatField.Agregar(new PantallaGenerador(uiLat, gen));
		}

		/// <summary>FUN_0043aa6f: el botón «Remake Camps» (0x114, FUN_0043ba52) que aparece al elegir el tamaño de los campamentos.</summary>
		void AgregarRehacer()
		{
			if (uiLat.BuscarId(0x114) != null)
				return;
			vistaLatField.Agregar(new Button(uiLat, 0x114, 0xdc, 0x186, 200, 0x14, _ =>
			{
				var lineas = partida.RehacerCampamentos(tamanoCampamentos);
				GD.Print($"[editor] campamentos rehechos (tamaño {tamanoCampamentos}); {lineas.Count} líneas");
				if (alRehacerEn == 0)
					alRehacerEn = cuadro + 30;
			}, 0x3db, 0x50, 0, 7, 0, false, uiLat.Negro, uiLat.RojoClaro, uiLat.RojoOscuro, uiLat.Rojo, uiLat.Blanco, uiLat.Verde));
		}

		/// <summary>FUN_004768de, tras guardar: los rangos (DAT_004d6678 |= 0x20): el panel del editor se cambia por el de los rangos (FUN_00476724: «Play with Ranks», «TEST GAME» y
		/// «SUBMIT GAME»).</summary>
		void EntrarRangos()
		{
			uiLat.MarcarId(0x6b);
			uiLat.MarcarId(0xe8);
			uiLat.MarcarId(0x11c);
			hudEd.PantallaV = 0x28;
			barraHud = ArmadoHud.Armar(uiLat, hudEd);   // FUN_00477879 otra vez (con Pantalla & 0x20 arma el panel de los rangos, FUN_00476724)
			GD.Print("[editor] modo de rangos");
		}

		/// <summary>«TEST GAME» (FUN_004766cb, <see cref="Widgets.AccionesEditor"/>.Jugar): se quita el panel de rangos, el campamento local pasa al 0, deja el editor (DAT_004d6678 =
		/// &amp; 0xf7 | 0x10), el campamento 0 lo juega la CPU (Auto Player) y, con «Play with Ranks», se despliega el ejército inicial (FUN_0044f203).</summary>
		void Jugar()
		{
			uiLat.MarcarId(0x2a);
			Editor = false;
			partida.ModoEditor = false;
			g.Editor = false;
			acc.Rangos = false;
			pruebaDelEditor = true;
			rotulo.Visible = false;
			dibujoLat.QueueRedraw();   // la capa de los paneles del editor ya no pinta (DAT_004d6678 & 8 apagado): sin esto queda su último cuadro
			AlSalirDelEditor?.Invoke();
			Presentacion.Widgets.AccionesEditor.Jugar(DatosEd);   // FUN_004766cb: el panel 0xea fuera, el campamento 0, el modo de pantalla observador, el Auto Player del 0 y el HUD
			partida.FijarCpu(0, DatosEd.AutoJugador[0] != 0);
			GD.Print("[editor] TEST GAME: a jugar");
		}

		/// <summary>La ruta del último escenario que guardó el editor (DAT_004d35de, FUN_00475a6a); sobrevive a la recarga de la escena.</summary>
		static string rutaGuardada;

		/// <summary>FUN_00475d9f (el botón 0xf7 tras TEST GAME): da de baja los paneles de la partida, deja el modo editor sin rangos ni prueba
		/// (DAT_004d6678 = &amp; 0xcf | 8), carga el escenario guardado (FUN_00433008 con DAT_004d35de) y arma el HUD del editor (FUN_00477879): la
		/// escena se recarga con ese escenario en el editor.</summary>
		void VolverAlEditor()
		{
			rangosAlRecargar = false;
			GD.Print($"[editor] de vuelta al editor con {rutaGuardada ?? "(sin escenario guardado)"}");
			acc.NuevoEscenario(id => uiLat.MarcarId(id), () => CargarUltimo(rutaGuardada), () => { });   // el HUD del editor lo arma la escena recargada
		}

		/// <summary>Las funciones del exe que AccionesEditor llama y que son del Motor o de este nodo, por su dirección.</summary>
		internal int FueraEditor(uint f, int[] a)
		{
			switch (f)
			{
				case 0x00434ffc: partida.TilearGenerado(); break;
				case 0x004320d1: partida.ReTilear(a[0] != 0, a[1] != 0); break;
				case 0x0043d5f3: partida.RestaurarMapa(); break;
				case 0x0043e4ac: partida.AgregarRecursos(); break;
				case 0x0043e295: partida.AplanarLlanuras(); break;
				case 0x0043e5aa: partida.SembrarRocas(); break;
				case 0x00472a3f: partida.PlantarBosque(); break;
				case 0x0043d8bb: partida.DibujarMuelles(); break;
				case 0x0047d776: uiLat.MarcarId((ushort)a[0]); break;
				case 0x0043b924: generadorAbierto?.Paso(f, a[0]); break;   // la canalización del generador (desde BotonGenerar)
				case 0x0047d80b when a[0] == 0x10c: generadorAbierto?.Salir(); generadorAbierto = null; break;   // quita la pantalla del generador y entrega la partida
				case 0x0043b1d9: AbrirGeneradorDeMapas(); break;   // FUN_00475dff: la pantalla del generador
				case 0x004750d1: CambiarLocal(a[0]); break;
				case 0x004341d6:   // la validación de los 8 campamentos y de que haya al menos 2 bases
					var r = Motor.Generador.ValidacionCampamento.Escenario(partida.Edificios, partida.UnidadesCedidas, m => ultimoError = m, out var bases);
					acc.Campamentos = (byte)bases;
					return r;
				case 0x00432e95:   // FUN_00432e95(«nombre.map», 1) en la carpeta del juego (con DAT_004ca36c = 3, firmado con el jugador)
					Guardado.Escribir(acc.Ruta, true);
					RutaEscenario = rutaGuardada = PartidasGuardadas.Ruta(acc.Ruta);
					break;
				case 0x00402e67: break;   // FUN_00402e67(«nombre.map», «arsenal2.far»): NOTA DEL REMAKE, el mapa queda suelto en la carpeta de partidas
				case 0x00434869: return partida.GenerarCampamentos();
			}

			return 0;
		}


		static string DirEscenarios() => System.Environment.GetEnvironmentVariable("ARSENAL_ESCENARIOS")
			?? Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".arsenal", "escenarios");

		/// <summary>FUN_00432e95 con el segundo argumento en 0 (un escenario): lo escribe con el escritor del exe, sin validar.</summary>
		void GuardarBruto(string ruta)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(ruta));
			var bytes = Motor.Infra.GuardarPartida.Escribir(partida.ComoEscenario(), false);
			File.WriteAllBytes(ruta, bytes);
			GD.Print($"[editor] escenario guardado: {ruta} ({bytes.Length} bytes)");
		}

		/// <summary>«MAKE GAME» (FUN_004768de, <see cref="AccionesEditor.GuardarEscenario"/>): sin nombre de partida avisa 920; aplica el mapa generado, pone el campamento 0 y
		/// valida los ocho campamentos (FUN_004341d6: reglas de cada uno y al menos 2 bases); el primero que falla pasa a ser el local y su mensaje se avisa; si todos pasan guarda el
		/// escenario en <c>$ARSENAL_ESCENARIOS</c>/<c>&lt;nombre&gt;.map</c> (la ruta de FUN_00475a6a) y convierte los campamentos en objetos (FUN_00434869).</summary>
		public string GuardarEscenario()
		{
			RutaEscenario = null;
			acc.Aviso = n => Avisar(n == 920 ? mensajes[920].Split('$')[0] : ultimoError);
			acc.GuardarEscenario();
			if (acc.Rangos)
			{
				EntrarRangos();
				rangosAlRecargar = true;
				alRehacerEn = cuadro + 60;   // los campamentos pasaron a objetos: la vista se rehace con ellos
			}

			return RutaEscenario;
		}

		/// <summary>Carga el último escenario guardado (o la ruta dada) y vuelve al editor.</summary>
		public void CargarUltimo(string ruta = null)
		{
			ruta ??= RutaEscenario ?? rutaGuardada ?? PartidasGuardadas.Ruta(acc.Nombre + ".map");   // DAT_004d35de: el último .map guardado
			GD.Print($"[editor] cargando {ruta}");
			CargarEscenario?.Invoke(ruta);
		}

		/// <summary>El editor rehace su vista desde el estado de la partida: lo escribe en un escenario temporal y lo recarga (la vista de edificios y de terreno nace del escenario).</summary>
		internal void Rehacer()
		{
			var ruta = Path.Combine(DirEscenarios(), "recarga-editor.map");
			GuardarBruto(ruta);
			CargarEscenario?.Invoke(ruta);
		}

		/// <summary>FUN_00476a94 («New Landscape»): el diálogo 0xe8 del generador de terreno: estilo del mapa (clima, FUN_004769e5), probabilidad de cada árbol
		/// (DAT_004c4ef8…), densidad de las rocas (DAT_004bc12c…), depósitos, las playas nuevas (bit 0x40) y los botones del generador (FUN_004769bc).</summary>
		void AbrirNuevoPaisaje()
		{
			if (uiLat.BuscarId(0xe8) != null)
				return;
			var u = uiLat;
			var d = new Panel(u, 0xe8, 0x96, 0x1c7, 0xa0, 0x118, 0x50, u.Granate, u.RojoOscuro, u.RojoClaro, 6);
			vistaLatField.Agregar(d);
			d.Agregar(new BotonCerrar(u, d, 0xf, 0xf));
			d.Agregar(CountBox.Rojo(u, 0xed, 0x32, 0x14, 100, 0xf, partida.Mundo.Clima, 1, 0, 2, 0x2fd, 0x3de, v => { acc.PonerClima((byte)v); }, 0x50, 9));
			(ushort Rotulo, System.Func<int> Valor, System.Action<int> Poner)[] opciones =
			{
				(0x3a7, () => partida.ProbSiembra[0], v => partida.FijarProbSiembra(0, v)),
				(0x3a8, () => partida.ProbSiembra[1], v => partida.FijarProbSiembra(1, v)),
				(0x3a9, () => partida.ProbSiembra[2], v => partida.FijarProbSiembra(2, v)),
				(0x3a3, () => partida.DensidadRocasAgua, v => partida.FijarDensidadRocasAgua(v)),
				(0x3a4, () => partida.DensidadPiedras, v => partida.FijarDensidadPiedras(v)),
				(0x3a5, () => partida.DensidadRocasArena, v => partida.DensidadRocasArena = (byte)v),
				(0x3a6, () => partida.DensidadRecursos, v => partida.DensidadRecursos = (byte)v),
			};
			for (var k = 0; k < opciones.Length; k++)
			{
				var o = opciones[k];
				var kk = k;
				d.Agregar(CountBox.Rojo(u, (ushort)(0xee + k), 100, (short)(0x28 + 0x14 * k), 0x32, 0xf, o.Valor(), 10, 0, 100, o.Rotulo, 0, v => { o.Poner(v); opcionesGen[kk] = (byte)v; }, 0x50, 6));
			}

			d.Agregar(new CheckBtn(u, 0xec, 100, 0xb4, 0xc, 0xc, _ => acc.AlternarBit40(), 0x3aa, 0x52, 0, 6, 0, acc.Bit40, u.Negro, u.RojoClaro, u.RojoOscuro, u.Negro, u.Blanco, u.Verde));
			Button Rojo(ushort id, short y, System.Action<Button> accion, ushort texto) =>
				new(u, id, 10, y, 0x8c, 0x14, accion, texto, 0x50, 0, 7, 0, false, u.Negro, u.RojoClaro, u.RojoOscuro, u.Rojo, u.Blanco, u.Verde);
			d.Agregar(Rojo(0x21, 200, _ => { acc.GenerarMapa(); Rehacer(); }, 0x4e));
			d.Agregar(Rojo(0x22, 0xe1, _ => Presentacion.Widgets.AccionesEditor.PedirCargarImagen(DatosEd), 0x3ac));   // FUN_00476a2b
			d.Agregar(Rojo(0x23, 0xfa, _ => Presentacion.Widgets.AccionesEditor.PedirCargar(DatosEd), 0x3ab));       // FUN_00476a04
		}

		/// <summary>FUN_0043be2d → FUN_0043bc84 («Make Camps»): el diálogo 0x11c con la ventana de eco, el tamaño de los campamentos (DAT_004bbe70, 1–5) y el botón que
		/// corre el generador de campamentos (FUN_0043bbcb, <see cref="Canalizacion.ConCampamentos"/>).</summary>
		void AbrirCampamentos()
		{
			if (uiLat.BuscarId(0x11c) != null)
				return;
			var u = uiLat;
			var d = new Panel(u, 0x11c, 0x96, 0x1c7, 0xb4, 0x118, 0x50, u.Granate, u.RojoOscuro, u.RojoClaro, 6);
			vistaLatField.Agregar(d);
			d.Agregar(new BotonCerrar(u, d, 0xf, 0xf));
			var eco = new VentanaEco(u, 0xf5, 10, 0xf, 0x8c, 200, 0x16, 6, u.Blanco, 9);
			d.Agregar(eco);
			d.Agregar(CountBox.Rojo(u, 0x111, 0x46, 0xe6, 100, 0xf, tamanoCampamentos, 1, 1, 5, 0x3dd, 0x3e0, v => { tamanoCampamentos = (byte)v; AgregarRehacer(); }, 0x50, 6));
			d.Agregar(new Button(u, 0x11d, 10, 0xfa, 0xa0, 0x14, _ =>
			{
				eco.Anadir(null);
				foreach (var l in partida.HacerCampamentos(tamanoCampamentos))
					eco.Anadir(l);
				GD.Print($"[editor] campamentos generados (tamaño {tamanoCampamentos}); eco: {string.Join(" | ", eco.Lineas)}");
				if (alRehacerEn == 0)
					alRehacerEn = cuadro + 90;   // se ven las líneas de progreso y luego la vista se rehace
			}, 0x3d9, 0x50, 0, 7, 0, false, u.Negro, u.RojoClaro, u.RojoOscuro, u.Rojo, u.Blanco, u.Verde));
		}

		/// <summary>¿El ratón está sobre un widget de la interfaz de los paneles (un panel lateral, un diálogo, una pregunta, la barra del HUD o una de sus carpetas abiertas)?
		/// Entonces el clic es del widget y no llega al mapa.</summary>
		bool EnLateral()
		{
			if (!Editor)
				return false;
			int x = (int)(raton.X / escalaLat), y = (int)(raton.Y / escalaLat);
			bool Dentro(Win w) => w.X0 <= x && x <= w.X1 && w.Y0 <= y && y <= w.Y1;
			bool Sobre(Panel p, int nivel)
			{
				foreach (var w in p.Hijos.Valores())
				{
					if (Dentro(w))
						return true;
					if (nivel < 3 && w is Panel hijo && Sobre(hijo, nivel + 1))   // el cajón de una carpeta abierta cuelga de ella y sobresale de su rectángulo
						return true;
				}

				return false;
			}

			return Sobre(vistaLatField, 0);
		}

		/// <summary>El rectángulo de la carpeta del HUD abierta (con su cajón), en píxeles de la interfaz; nada si todas están cerradas.</summary>
		(int X0, int Y0, int X1, int Y1)? CarpetaAbierta()
		{
			(int X0, int Y0, int X1, int Y1)? r = null;
			void Buscar(Panel p, int nivel)
			{
				foreach (var w in p.Hijos.Valores())
				{
					if (w is Folder f && !f.PuedeActivarseSinTraza)
						r = (f.X0 - 1, f.Y0 - 0x20, f.X1 + 0x70, f.Y1);
					else if (nivel < 3 && w is Panel hijo)
						Buscar(hijo, nivel + 1);
				}
			}

			Buscar((Panel)ui.Raiz, 0);
			return r;
		}

		/// <summary>El ratón de los paneles del editor: fuera de la pantalla mientras está sobre una carpeta abierta, que es del HUD.</summary>
		(short, short) RatonLat()
		{
			if (CarpetaAbierta() is { } c && RatonUi.Y > ModosVideo.AltoUi - 0x140 && RatonUi.X < 0x120 && RatonUi.X >= c.X0 && RatonUi.X <= c.X1 && RatonUi.Y >= c.Y0 && RatonUi.Y <= c.Y1)
				return (-1000, -1000);
			return ((short)(raton.X / escalaLat), (short)(raton.Y / escalaLat));
		}

		/// <summary>DAT_004c93f8: 1 mayúsculas, 4 control (0xc: propaga la brocha, ctrl+tecla) y 0x10 alt (0x30: la brocha ancha).</summary>
		internal uint Teclas() => (Input.IsKeyPressed(Key.Shift) ? 1u : 0) | (Input.IsKeyPressed(Key.Ctrl) ? 4u : 0) | (Input.IsKeyPressed(Key.Alt) ? 0x10u : 0) | teclasForzadas;

		void Refrescar(ushort[] antes)
		{
			var m = partida.Mundo;
			var n = 0;
			for (var i = 0; i < antes.Length; i++)
				if (antes[i] != m.Celdas[i])
				{
					CeldaCambiada?.Invoke(i % m.Ancho, i / m.Ancho);
					n++;
				}

			GD.Print($"[editor] {n} celdas cambiaron");
		}

		/// <summary>FUN_00474856 (sube) / FUN_0047489a (baja): la brocha de terreno sobre la celda bajo el ratón con las teclas de brocha.</summary>
		void PintarBrocha(bool sube)
		{
			var c = CeldaBajo();
			if (c == ultimaBrocha)
				return;
			ultimaBrocha = c;
			var antes = partida.Mundo.Celdas.ToArray();
			if (partida.PintarTerreno(sube, Teclas() << 0, c.X, c.Y))
			{
				acc.GeneradoPendiente = true;
				Refrescar(antes);
				GD.Print($"[editor] brocha {(sube ? "sube" : "baja")} en ({c.X},{c.Y}) teclas 0x{Teclas():x}");
			}
		}

		bool EditorOcupa(uint teclas) => g.Colocando || pincel || (teclas & 0x3c) != 0;

		void EditorBoton(InputEventMouseButton b, uint teclas)
		{
			var izq = b.ButtonIndex == MouseButton.Left;
			if (b.Pressed)
			{
				if (!g.Colocando && !pincel && (teclas & 0x3c) != 0)
				{
					pintando = true;
					ultimaBrocha = (-1, -1);
					g.ClicEnVista((int)teclas, izq ? 8 : 0x10, cursor, false, false, false, new Minimapa.Marco(0, 0, 0, 0, 0, 0), (int)raton.X, (int)raton.Y,
						partida.Mundo.Ancho * 24, partida.Mundo.Alto * 24, new Acciones { J = this });
				}

				return;
			}

			pintando = false;
			var botones = izq ? 8 : 0x12;   // DAT_004cae5c: 8 el botón izquierdo soltado; 2 el derecho (0x10 su brocha)
			ui.Raton.Palabra = (ushort)((ui.Raton.Palabra & 0x400) | botones);
			g.SoltarEnMapa((int)teclas, botones, acc.GeneradoPendiente, ref pincel, cp.Local, (uint)partida.Finanzas[cp.Local & 7],
				t => OpenArsenal.Motor.Datos.Edificios.Costo[t], new Suelta { J = this });
			if (!pincel && Medio != null && !g.Colocando)
				Medio = null;
			Actualizar();
		}

		/// <summary>El clic del editor sin edificio en mano ni brocha: selecciona como en la partida.</summary>
		void ClicLibreDelEditor(InputEventMouseButton b)
		{
			var izq = b.ButtonIndex == MouseButton.Left;
			if (!b.Pressed && cursor != 3 && cursor != 0x19 && izq)
				return;
			if (b.Pressed && SobreElMapa)
				Actualizar();
			g.ClicEnVista((int)Teclas(), b.Pressed ? izq ? 9 : 0x12 : izq ? 0x40 : 0x80, cursor, false, EnElBorde, (Juego.ConfiguracionJuego.Actual.Bytes[0x41] & 2) != 0, MarcoMinimapa,
				(int)RatonUi.X, (int)RatonUi.Y, partida.Mundo.Ancho * 24, partida.Mundo.Alto * 24, new Acciones { J = this });
			if (!b.Pressed && SobreElMapa)
				Actualizar();
		}

		sealed class ObjetoEd : IObjetoDelEditor
		{
			public InterfazPartida J;
			public ObjetoPartida W;
			public bool Valido() => W != null;
			public int Tipo() => W.Tipo;
			public int Dueno => W.Dueno;
			public void Vslot2c0(int local)
			{
				if (W.Edificio is { } hq)
					J.partida.CambiarDuenoDelHq(hq, local);
			}

			public void Vslot188(int arg)
			{
				if (W.Edificio is { } e)
					e.IncendiarDelEditor();
			}
		}

		/// <summary>Lo que FUN_0047a06d (<see cref="TeclasEditor"/>) lee y llama.</summary>
		sealed class TeclasEd : IEditorTeclas
		{
			public InterfazPartida J;
			public int Codigo;
			public byte Opciones => (byte)(8 | (J.acc.Rangos ? 0x20 : 0));
			public int Tecla => Codigo;
			public byte Banderas => (byte)J.Teclas();
			public byte Pincel { get => J.baldosa; set => J.baldosa = value; }
			public IObjetoDelEditor Elegido => J.g.Enfocada is ObjetoPartida w ? new ObjetoEd { J = J, W = w } : null;
			public int Local => J.partida.Local;

			public void Llamar(uint f, params int[] a)
			{
				switch (f)
				{
					case 0x00411274: J.partida.EditorIntercambiarJugadores(a[0], a[1]); J.Rehacer(); break;
					case 0x00411215: J.partida.EditorDestruirEdificiosDelLocal(); J.Rehacer(); break;
					case 0x004743e6: J.partida.QuitarSeleccion(J.g.Seleccion.OfType<ObjetoPartida>().Select(w => (object)w.Ocupante).ToList()); break;
					case 0x00475003: J.baldosa = PanelesLaterales.Pincel(J.uiLat, a[0], true); if (J.Medio != null) J.Medio = J.baldosa; break;
					case 0x004751bc: J.ColocarEdificio(a[0]); break;
					case 0x00475177:
						J.FueraEditor(0x00434ffc, a);
						J.FueraEditor(0x004320d1, new[] { 0, J.acc.Bit40 ? 0 : 1 });
						J.FueraEditor(0x0043d5f3, a);
						J.acc.GeneradoPendiente = false;
						J.Rehacer();
						break;
					case 0x0047519f: J.acc.AplicarGenerado(); J.Rehacer(); break;
				}
			}
		}

		/// <summary>El código de tecla del exe (DAT_004bb36c): ASCII en mayúscula para letras y dígitos, + y −, y 0x108 para Supr.</summary>
		static int CodigoDeTecla(Key k) => k switch
		{
			>= Key.A and <= Key.Z => (int)k,
			>= Key.Key0 and <= Key.Key9 => (int)k,
			Key.Plus or Key.KpAdd or Key.Equal => 0x2b,
			Key.Minus or Key.KpSubtract => 0x2d,
			Key.Delete => 0x108,
			_ => -1,
		};

		/// <summary>Teclas del editor: las del exe (<see cref="TeclasEditor"/>: H F U S A R T B O P Q M eligen el edificio, C aplica el mapa o cambia el HQ, Ctrl+0–9 intercambia
		/// campamentos, Ctrl+K destruye los del local, Ctrl+F incendia el elegido, + y − la baldosa, Supr quita la selección); Esc cancela. Con el foco en un campo de texto
		/// las teclas van al campo.</summary>
		void TeclaEditor(Key k)
		{
			if (uiLat.Foco is InputBox)
			{
				uiLat.Teclado?.Pulsar(k == Key.Backspace ? 8 : k == Key.Enter ? 13 : (int)k);
				return;
			}

			if (generadorAbierto != null && k is Key.Space or Key.Enter or Key.KpEnter && uiLat.BuscarId(0x10c) is PantallaGenerador gp)
			{
				gp.GenerarSiTecla(k == Key.Space ? 0x20 : 0x103);   // FUN_0043b6ce
				return;
			}

			if (k == Key.F5)
				GuardarEscenario();
			else if (k == Key.F9)
				CargarUltimo();
			else if (k == Key.Escape)
			{
				if (g.Colocando)
					g.TerminarColocar();
				pincel = false;
				Medio = null;
			}
			else if (CodigoDeTecla(k) is var c and >= 0)
				TeclasEditor.Tecla(new TeclasEd { J = this, Codigo = c });
		}

		/// <summary>Un paso del guion del editor (capturas).</summary>
		void PasoEditor(string paso)
		{
			var p = paso.Split(' ', 2);
			var a = p.Length > 1 ? p[1] : "";
			switch (p[0])
			{
				case "col": ColocarEdificio(int.Parse(a)); break;
				case "pincel": ActivarPincel(byte.Parse(a)); break;
				case "tecla": TeclaEditor(System.Enum.Parse<Key>(a)); break;
				case "hit": { var r2 = a.TrimEnd('!').Split(','); raton = new Vector2(float.Parse(r2[0]), float.Parse(r2[1])); GD.Print($"[editor] hit {a}: {(EnLateral() ? "widget" : "mapa")}"); if (a.EndsWith("!")) foreach (var h in barraHud.Hijos.Valores()) { GD.Print($"[editor]   {h.GetType().Name} {h.X0},{h.Y0}-{h.X1},{h.Y1} est {h.Estado:x}"); if (h is Panel pn) foreach (var h2 in pn.Hijos.Valores()) GD.Print($"[editor]     {h2.GetType().Name} {h2.X0},{h2.Y0}-{h2.X1},{h2.Y1}"); } break; }   // dónde cae un clic
				case "musica": foreach (var w in barraHud.Hijos.Valores()) if (w is MusicFolder carpeta) carpeta.Activar(); break;   // la carpeta MUSIC abierta
				case "salir": hudEd.Accion(0x00475822)(null); break;   // la pregunta de salir
				case "menu": VolverAlMenu?.Invoke(); break;
				case "generador": hudEd.Accion(0x00475dff)(null); break;
				case "generador4": AbrirGeneradorDeMapas(4); break;   // la pantalla en el modo «Generated Game» (DAT_004ca36c = 4)
				case "boton": { var r3 = a.Split(','); uiLat.BuscarId(ushort.Parse(r3[0]))?.Accion(); break; }   // pulsa el widget con ese id (capturas)
				case "rangos": acc.Rangos = true; EntrarRangos(); break;   // la capa de los rangos sin pasar por una validación que el escenario no cumple
				case "jugar": Jugar(); break;
				case "clima": acc.PonerClima(byte.Parse(a)); break;
				case "guardar": GuardarEscenario(); break;
				case "cargar": CargarUltimo(); break;
				case "local": CambiarLocal(int.Parse(a)); break;
				case "teclas": teclasForzadas = uint.Parse(a); break;
				case "raton":
					var r = a.Split(',');
					Simular(new Vector2(float.Parse(r[0]), float.Parse(r[1])), false);
					if (r.Length > 2)
						(pulsarEn, soltarEn, soltarPos) = (cuadro + 2, cuadro + 5, new Vector2(float.Parse(r[0]), float.Parse(r[1])));
					break;
			}
		}
	}
}
