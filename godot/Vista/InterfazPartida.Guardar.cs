using System.Linq;
using Godot;
using OpenArsenal.Godot.Juego;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Button = OpenArsenal.Presentacion.Widgets.Button;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Guardar la partida desde la carpeta del juego del HUD («Guardar» FUN_00475d26 y «Guardar como» FUN_00475cf9,
	/// presentacion/Widgets/Guardar.cs): la partida sale con fundido hacia la pantalla del selector para guardar (FUN_00475c99 →
	/// FUN_00442a4e + FUN_00440a5d), y elegir una ficha o salir vuelve a la partida (FUN_004086ec).</summary>
	public partial class InterfazPartida
	{
		GuardarGodot guardar;
		internal GuardarGodot Guardado => guardar ??= new GuardarGodot { J = this };
		ColorRect oscuro;
		/// <summary>Mientras la pantalla de guardar tapa la partida, la partida no corre (el exe cambia el manejador del cuadro).</summary>
		public bool FueraDeLaPartida { get; private set; }
		/// <summary>Pruebas (clave «guardar»): guarda en la primera ficha, vuelve a la partida y sale con la lista de partidas (sueltas y del .far).</summary>
		internal static readonly bool Prueba = Juego.BanderasPruebas.Tiene("guardar");

		/// <summary>Cada cuadro: la lista de temporizadores baja la espera del fundido (DAT_004d398c), corre el manejador de la pantalla
		/// (PTR_FUN_004b7a78) y oscurece la pantalla con el nivel del fundido (la mezcla PTR_FUN_004baae0 del dibujo).</summary>
		void CuadroDelManejador()
		{
			if (cuadro == 60 && Prueba)   // pruebas: «Guardar como» con la descripción ya escrita (el cuadro de texto se acepta solo)
				Presentacion.Widgets.Guardar.AlNombrar(ui, Guardado, Guardado);
			var nivel = Manejador(ui);
			if (uiLat != null)
				nivel = System.Math.Max(nivel, Manejador(uiLat));   // en el editor la carpeta del juego vive en la interfaz de los paneles
			if (nivel <= 0f && oscuro == null)
				return;
			if (oscuro == null)
			{
				var capa = new CanvasLayer { Layer = 94 };
				capa.AddChild(oscuro = new ColorRect { Color = new Color(0, 0, 0, 0), MouseFilter = Control.MouseFilterEnum.Ignore });
				GetParent().AddChild(capa);
			}

			oscuro.Size = GetViewport().GetVisibleRect().Size;
			oscuro.Color = new Color(0, 0, 0, FueraDeLaPartida ? 1f : nivel);
		}

		/// <summary>Una interfaz: la lista de temporizadores baja la espera de su fundido, corre su manejador y da lo que oscurece (0 sin fundido).</summary>
		float Manejador(Interfaz u)
		{
			if (u.Fundido is { EnLista: true } f)
				f.Espera = System.Math.Max(0, f.Espera - (int)relojUi.Centesimas);
			u.Manejador?.Invoke();
			return u.Fundido is { } fu ? 1f - fu.Nivel / 64f : 0f;
		}

		/// <summary>FUN_00475c99: FUN_00442a4e con el selector para guardar (PTR_FUN_004bc1a0 = FUN_00440a5d) en una pantalla de 640 × 480
		/// escalada a la ventana con 4:3 (como el cuaderno del fin), sobre negro y bajo el cursor; la partida deja de correr y de recibir el ratón.</summary>
		void AbrirPantallaGuardar() => AbrirPantallaGuardar(null);

		/// <summary>Con <paramref name="cargar"/>, la misma pantalla con el selector para cargar del editor (FUN_00475d51: FUN_00442a4e con
		/// FUN_004408f8, al elegir FUN_004084a0 y al volver FUN_004086ec): la ficha elegida se carga en el editor.</summary>
		void AbrirPantallaGuardar(System.Action<string> cargar)
		{
			ui.Manejador = null;
			if (uiLat != null)
				uiLat.Manejador = null;
			FueraDeLaPartida = true;
			SoloCursor = true;
			var v = GetViewport().GetVisibleRect().Size;
			var k = Mathf.Min(v.X / 640f, v.Y / 480f);
			var capa = new CanvasLayer { Layer = 96, Transform = new Transform2D(0, new Vector2(k, k), 0, new Vector2((v.X - 640 * k) / 2, (v.Y - 480 * k) / 2)) };
			capa.AddChild(new PantallaGuardar(Guardado, () =>
			{
				capa.QueueFree();
				VolverDeGuardar();
			}, cargar));
			GetParent().AddChild(capa);
			GD.Print($"[openarsenal] {(cargar == null ? "guardar" : "cargar en el editor")}: selector");
		}

		/// <summary>FUN_004086ec → FUN_0040858a: de vuelta en la partida, con el banco de la partida, el ratón encendido y sin fundido.</summary>
		void VolverDeGuardar()
		{
			PintorGodot.Banco4 = "sprites";
			FueraDeLaPartida = false;
			SoloCursor = false;
			foreach (var u in new[] { ui, uiLat })
				if (u != null)
				{
					u.Fundido = null;
					u.Manejador = null;
					u.Raton.Encender();
				}
			if (oscuro != null)
				oscuro.Color = new Color(0, 0, 0, 0);
			// FUN_0040858a: la pantalla de partida se arma de nuevo (FUN_004797c7 destruye lo que hubiera en la raíz, como el cuadro del nombre que
			// dejó «Guardar como», y rehace la vista, el reloj, los recursos y el HUD); en el editor la rehace su propia recarga
			if (!Editor)
			{
				AlCambiarModo?.Invoke(CentroCamara?.Invoke() ?? Vector2.Zero);   // FUN_004797c7
				Bienvenida();   // FUN_00479f01
				if (Rocola != null)
				{
					ui.Mezclador?.ReiniciarRocola(Rocola.Volumen);   // thunk_FUN_0046b6b1
					Rocola.Siguiente();   // FUN_0046adac (fuera del editor)
				}
			}
			GD.Print($"[openarsenal] guardar: de vuelta en la partida (nombre «{PartidasGuardadas.Nombre}»)");
			if (Prueba)
			{
				GD.Print($"[openarsenal] guardar: partidas = {string.Join(" ", PartidasGuardadas.Lista("*.gam"))}");
				GetTree().Quit();
			}
		}

		/// <summary>Lo que guardar toca fuera de la interfaz, sobre la partida del Motor y el disco del jugador.</summary>
		internal sealed class GuardarGodot : IGuardarPartida, ISalidaConFundido
		{
			public InterfazPartida J;
			Motor.Partida P => J.partida;
			readonly System.Collections.Generic.Dictionary<uint, uint> punteros = new();
			OpenArsenal.Presentacion.Sonido.Mezclador sinSonido;

			public string Nombre => J.Editor ? J.acc.Nombre : PartidasGuardadas.Nombre;   // DAT_004d6688 (en el editor lo lleva AccionesEditor)
			public byte Modo => (byte)(J.Editor ? 8 | (J.acc.Rangos ? 0x20 : 0) : 0);      // DAT_004d6678: editor 8, rangos 0x20
			public byte JugadoresRed => 1;                   // DAT_004d342a: la partida de un jugador
			public bool Bloqueado() => false;                // FUN_00475c10: el bloqueo por versión no aplica
			public void PedirGuardadoRed() { }               // con un jugador no se llega aquí (la red es de la 0.4)

			/// <summary>FUN_00432e95(ruta, editor): desde la partida (0) la cabecera lleva el bit 8 (la partida reanudada al cargarla); desde el
			/// editor (1) lo quita y, en el modo de partida 3 que pone el editor (FUN_0047696f), firma con el nombre del jugador (DAT_004d4062).</summary>
			public void Escribir(string ruta, bool editor)
			{
				var autor = editor && Principal.ModoPartida == 3 ? OpenArsenal.Logica.Puntuacion.PerfilApf.Texto((Principal.PerfilJuego ?? OpenArsenal.Logica.Puntuacion.PerfilApf.Inicial()).Jugador) : null;
				PartidasGuardadas.Escribir(ruta, GuardarPartida.Escribir(P.ComoEscenario(), editor, autor));
				GD.Print($"[openarsenal] guardar: {ruta} escrita (tick {P.Ticks})");
			}

			public void IntegrarAlFar(string ruta, string far) { }   // NOTA DEL REMAKE: FUN_00402e67 no se reproduce; la partida queda suelta en la carpeta de partidas
			public void PonerNombre(string nombre) { if (J.Editor) J.acc.Nombre = nombre; else PartidasGuardadas.Nombre = nombre; }
			public uint MapaEditor => 0;   // DAT_004c8364 = DAT_004c9420: el número de licencia del registro «licence» del .adf (FUN_004301bb); NOTA DEL REMAKE: sin licencia, 0
			/// <summary>FUN_004086ec: la raíz de la pantalla de guardar suelta a sus hijos y sale con fundido hacia la partida (FUN_0040858a).</summary>
			public void Reiniciar() => AlReiniciar?.Invoke();
			public System.Action AlReiniciar;
			public byte[] Descripcion => P.Descripcion;
			public Set256 Permitidos { get; } = Set256.Interfaz().Nombre;   // DAT_004c8ec8: letras, dígitos y acentuados

			public System.Action Pantalla(uint funcion) => funcion switch
			{
				0x00475c99 => J.AbrirPantallaGuardar,   // la pantalla del selector para guardar (FUN_00442a4e + PTR_FUN_004bc1a0)
				0x00475d51 => () => J.AbrirPantallaGuardar(ruta => J.CargarUltimo(ruta)),   // «LOAD» del editor: el selector para cargar; FUN_004084a0 carga la elegida
				0x0041f223 => () => { },                // cada cuadro del fundido: la partida sigue corriendo en Principal
				_ => () => GD.PrintErr($"[openarsenal] guardar: FUN_{funcion:x8} sin pantalla"),
			};

			public void PonerPuntero(uint puntero, uint funcion) => punteros[puntero] = funcion;

			// ISalidaConFundido
			public OpenArsenal.Presentacion.Sonido.Mezclador Mezclador => J.ui.Mezclador ?? (sinSonido ??= new());
			public bool Pulso => true;   // DAT_004d4b60: NOTA DEL REMAKE, sin el pulso del reloj de la interfaz se sigue al callar el sonido
			public void DetenerRocola() => J.Rocola?.Detener();
		}
	}

	/// <summary>La pantalla de guardar (FUN_00442a4e): la interfaz de 640 × 480 con menupal, el fondo del menú (FUN_004427d3) y el selector
	/// para guardar (FUN_00440a5d) con las partidas de arsenal2.far del jugador. La ficha pulsada guarda (FUN_0043f87e) y el botón de salir
	/// vuelve (FUN_004407be → PTR_FUN_004bc19c = FUN_004086ec).</summary>
	public partial class PantallaGuardar : Node2D
	{
		readonly Interfaz ui;
		readonly Panel raiz;
		readonly InterfazPartida.GuardarGodot d;
		readonly System.Action alSalir;
		readonly MenuPrincipal menu;
		OpenArsenal.Presentacion.Vista.Fundido salida;
		readonly RelojInterfaz reloj = new();
		bool cerrada;
		int cuadros;

		internal PantallaGuardar(InterfazPartida.GuardarGodot datos, System.Action salir, System.Action<string> cargar = null)
		{
			d = datos;
			alSalir = salir;
			var lineas = Datos.Mensajes();
			ui = new Interfaz { Fuentes = PintorGodot.Fuentes, Animar = true, Intermitencia = true, Paleta = PintorGodot.Paleta("menupal"), AnchoPantalla = 640, AltoPantalla = 480 };
			ui.SembrarColores();
			ui.Teclado = new Teclado(ui);
			ui.Texto = id => id == 0 ? "" : id < lineas.Length ? lineas[id] : $"#{id}";
			ui.Tam4 = i => PintorGodot.Tam4(i);
			ui.Mezclador = datos.Mezclador;
			raiz = new Panel(ui, 1, 0, 0, 640, 480, 0, 0, 0, 0, 6);
			ui.Raiz = raiz;
			// FUN_004427d3: el panel del menú con un fond*.jpg al azar (FUN_00442771, rand() del CRT)
			var fondos = System.IO.Directory.GetFiles(System.IO.Path.Combine(Datos.V2(), "graficos", "fondos"), "fond*.jpg").OrderBy(f => f, System.StringComparer.Ordinal).ToList();
			var tex = fondos.Count == 0 ? null : ImageTexture.CreateFromImage(Image.LoadFromFile(fondos[System.Random.Shared.Next(fondos.Count)]));
			menu = new MenuPrincipal(ui, (short)(tex?.GetWidth() ?? 640), (short)(tex?.GetHeight() ?? 480), "v" + VersionJuego.Completa) { Fondo = new Fondo(this, tex) };
			raiz.Agregar(menu);
			d.AlReiniciar = Reiniciar;
			System.Action<object> borrar = e => PartidasGuardadas.Borrar(PartidasGuardadas.NombreDe(((OpenArsenal.Motor.Infra.EntradaPartida)e).Archivo));
			if (cargar != null)
			{
				// FUN_004408f8 en el editor: los «*.map» de arsenal2.far (GamePanel.QueListar); la ficha (FUN_004407d2) deja su nombre como el de la partida
				var gc = GamePanel.AbrirParaCargar(ui, raiz, 1, false, 640, true, false, d.MapaEditor, PartidasGuardadas.Lista("*.map"), new PartidasGuardadas.ArchivosSelector(), Reiniciar);
				foreach (var w in gc.Lista.Hijos.Valores())
					if (w is FichaPartida ficha && ficha.Entrada is OpenArsenal.Motor.Infra.EntradaPartida ent)
						foreach (var h in ficha.Hijos.Valores())
							if (h is Button b && b.Id == 0x4a)
								b.AlPulsar = _ => { d.PonerNombre(System.IO.Path.GetFileNameWithoutExtension(PartidasGuardadas.NombreDe(ent.Archivo))); cargar(ent.Archivo); };
							else if (h is Button bb && bb.Id == 0xfa)
								bb.AlPulsar = x => gc.Fichas.PreguntarBorrar(x, borrar);
				ui.Manejador = EscapeSale;
				return;
			}

			// FUN_00440a5d: el selector para guardar sobre lo que lista del .far (GamePanel.QueListar: «*.map» en el editor, si no «*.gam»)
			var g = GamePanel.AbrirParaGuardar(ui, raiz, 1, d.Modo == 8, d.MapaEditor, PartidasGuardadas.Lista(d.Modo == 8 ? "*.map" : "*.gam"), new PartidasGuardadas.ArchivosSelector(), Reiniciar);
			foreach (var w in g.Lista.Hijos.Valores())
				if (w is FichaPartida ficha)
					foreach (var h in ficha.Hijos.Valores())
						if (h is Button b && b.Id == 0x4a)
							b.AlPulsar = x => g.Fichas.AlPulsarFicha(x, borrar, d);
						else if (h is Button bb && bb.Id == 0xfa)
							bb.AlPulsar = x => g.Fichas.PreguntarBorrar(x, borrar);
			ui.Manejador = EscapeSale;
		}

		/// <summary>FUN_0044083c: Escape sale del selector, como su botón.</summary>
		void EscapeSale()
		{
			if (ui.Tecla == 0x102)
				GamePanel.Salir(ui, raiz, Reiniciar);
		}

		/// <summary>FUN_004086ec (también FUN_0044106a y FUN_00408727, que saltan a ella): la raíz suelta a sus hijos (vslot 0x148) y sale con fundido (FUN_0044144f) hacia la partida.</summary>
		void Reiniciar()
		{
			if (salida != null)
				return;
			raiz.DesactivarHijos();
			salida = Flujo.SalirConFundido(ui, d, () => { if (!cerrada) { cerrada = true; alSalir(); } }, null);
		}

		public override void _Process(double delta)
		{
			{
				reloj.Cuadro(delta, ui);
				ui.Teclado.Tomar();
				var cs = (int)reloj.Centesimas;
				if (menu.TemporizadorActivo)   // la lista de temporizadores (FUN_004715e3): el fundido del menú y el de la salida
					menu.Temporizador = System.Math.Max(0, menu.Temporizador - cs);
				if (salida is { EnLista: true })
					salida.Espera = System.Math.Max(0, salida.Espera - cs);
				ui.Transcurrir((uint)cs);
				if (InterfazPartida.Prueba && ++cuadros == 40)   // pruebas: pulsa el botón grande de la primera ficha vacía (una ocupada pregunta si se sobrescribe)
					foreach (var w in ((GamePanel)ui.BuscarId(0x4b)).Lista.Hijos.Valores())
						if (w is FichaPartida { Entrada: null } f)
						{
							foreach (var h in f.Hijos.Valores())
								if (h is Button b && b.Id == 0x4a)
									b.AlPulsar(b);
							break;
						}
				ui.Manejador?.Invoke();
				ui.Gestionar();
				ui.Raton.Leer();
				if (DisplayServer.GetName() == "headless")   // sin ventana no hay _Draw, y lo que avanza al dibujarse avanza aquí
					raiz.Dibujar(new OpenArsenal.Godot.Widgets.PintorNulo());
			}

			QueueRedraw();
		}

		public override void _Input(InputEvent e)
		{
			if (e is InputEventKey k)
				TeclasGodot.Recibir(ui.Teclado, k, false);
			if (e is not InputEventMouse)
				return;
			var p = GetLocalMousePosition();
			(ui.Raton.CrudoX, ui.Raton.CrudoY) = ((short)Mathf.Clamp(p.X, 0, 639), (short)Mathf.Clamp(p.Y, 0, 479));
			RatonGodot.Boton(ui.Raton, e);
		}

		public override void _Draw()
		{
			DrawRect(new Rect2(-4000, -4000, 8000, 8000), Colors.Black);   // tapa la partida que quedó debajo
			var banco = PintorGodot.Banco4;   // el banco 4 es global: la partida que queda debajo dibuja con el suyo
			PintorGodot.Banco4 = "menus";
			dibujando = true;
			raiz.Dibujar(new PintorGodot(this, ui));
			dibujando = false;
			PintorGodot.Banco4 = banco;
			if (salida != null)
				DrawRect(new Rect2(0, 0, 640, 480), new Color(0, 0, 0, 1f - salida.Nivel / 64f));
		}

		bool dibujando;   // el fondo solo pinta en _Draw (la pasada lógica del cuadro también lo recorre)

		sealed class Fondo : IFondoMenu
		{
			readonly PantallaGuardar lienzo; readonly Texture2D imagen;
			public Fondo(PantallaGuardar l, Texture2D i) { lienzo = l; imagen = i; }
			public void Imagen(int x, int y, int ancho, int alto) { if (imagen != null && lienzo.dibujando) lienzo.DrawTextureRect(imagen, new Rect2(x, y, ancho, alto), false); }
			public void Fundido(int ancho, int alto, int nivel) { if (lienzo.dibujando) lienzo.DrawRect(new Rect2(0, 0, ancho, alto), new Color(0, 0, 0, nivel / 256f)); }
		}
	}
}
