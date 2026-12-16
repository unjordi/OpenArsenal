using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Juego;

/// <summary>El juego como el exe: la escena principal. Sin argumentos arranca la máquina de pantallas (intro → menú principal → perfiles → selector
/// de escenario → partida → fin → destino) sobre una sola Interfaz de 640 × 480 escalada a la ventana; con argumentos (--partida, --jugar, …) pasa
/// a <c>Principal</c>, el visor de partidas de siempre. Lo que no tiene pantalla en Godot va al log como error. Los ganchos de prueba (capturas, ratón por guion, salto a una pantalla) son las claves de <see cref="BanderasPruebas"/>.</summary>
public partial class Juego : Node2D
{
	public override void _Notification(int what)
	{
		if ((what == NotificationApplicationFocusIn || what == NotificationWMWindowFocusIn) && Ui?.Teclado != null)
			BloqueosTeclado.Aplicar(Ui.Teclado);   // WM_ACTIVATEAPP: FUN_0042bfcf
	}

	public readonly Interfaz Ui = new() { AnchoPantalla = 640, AltoPantalla = 480, Animar = true, RatonConSigno = true, ColorJugador = (j, t) => PintorGodot.ColorCamps(j, t) };   // FUN_0046bb72(j, tono): la rampa del campamento j (j > 7 → 8) + el tono, medida en Minimapa.Rampas; la usa el generador (VistaTerreno.Campamento)
	public Panel Raiz;
	OpenArsenal.Godot.Vista.FiltroProfundidad filtroProfundidad;
	public FlujoJuego Maquina;   // la máquina de pantallas
	/// <summary>El mezclador del exe en el menú: su <c>Sono</c> (DAT_004d463d) decide si la pantalla de perfiles arma la rocola.</summary>
	public readonly OpenArsenal.Godot.Sonido.Altavoz Altavoz = new();
	string[] lineas;
	int cuadro, cuadrosHasta;
	uint ir; int irCuadro = 200;   // pruebas: «ir» = dirección del exe en hex, salta a esa pantalla en el cuadro «ir_cuadro»
	string captura;
	readonly List<(string Ruta, int Cuadro)> capturas = new();
	readonly List<int> teclas = new();
	readonly List<(short X, short Y, bool Clic)> guion = new();
	readonly OpenArsenal.Motor.Marcapasos reloj = new();
	/// <summary>NOTA DEL REMAKE (decisión del proyecto): las esperas de los menús corren al doble que en el exe.</summary>
	uint CentesimasDelCuadro => reloj.Centesimas * 2;
	readonly PulsoFijo pulsoPaneles = new(PulsoFijo.Paneles);
	/// <summary>DAT_004d4b60: el pulso del reloj.</summary>
	public bool PulsoReloj => reloj.PulsoParpadeo;
	/// <summary>Se vuelve de una partida (su fin): el arranque salta la intro.</summary>
	public static bool Volviendo;
	readonly OpenArsenal.Logica.Interfaz.BolsaSonidos blups = new();   // DAT_004d4280
	readonly OpenArsenal.Logica.RandCrt azarBlup = new((uint)Time.GetTicksMsec());

	public override void _Ready()
	{
		if (Instalacion.ImportarDelInstalador.Atender(GetTree()))
			return;
		if (BanderasPruebas.Tiene("partida") || BanderasPruebas.Tiene("principal"))
		{
			CallDeferred(nameof(IrAPrincipal));
			return;
		}

		PantallaCarga.Soltar();   // de vuelta al menú: nada sostenido
		EscalarVentana();
		if (!Instalacion.PrimerArranque.Asegurar(this, null))   // el jugador abre la app sin argumentos: sin datos pide su copia original
			return;
		Instalacion.Actualizador.Buscar();
		PartidasGuardadas.AlArrancar();   // FUN_00403803, sin integrar al .far ni el tope de 50
		PintorGodot.ArchivoFuentes ??= Path.Combine(Datos.V2(), "graficos", "fuentes", "arsfonts.pcx");
		lineas = Datos.Mensajes();
		Ui.IdiomaActual = ConfiguracionJuego.Actual.Bytes[0x40];
		Ui.ElegirIdioma = CambiarIdioma;
		Ui.Fuentes = PintorGodot.Fuentes;
		Ui.Paleta = PintorGodot.Paleta("menupal");
		Ui.SembrarColores();
		Ui.Texto = id => id == 0 ? "" : id < lineas.Length ? lineas[id] : $"#{id}";
		Ui.CuadroRaton = PintorGodot.CuadroRaton;   // FUN_00446c87: el cursor del exe (los bancos mouse y mouse01, que importa el importador, y sus búfers de fondo, que Godot no necesita)
		Ui.Tam4 = i => PintorGodot.Tam4(i);
		Ui.Teclado = new Teclado(Ui);
		BloqueosTeclado.Aplicar(Ui.Teclado);   // FUN_0042bacf al arrancar
		Ui.Iniciar();   // FUN_0047daea (de FUN_00409333): la raíz sin estilo y las esperas en 0
		Raiz = (Panel)Ui.Raiz;
		Ui.Raton.ConSigno = true;
		Vista.ModosVideo.Raton(GetWindow());
		captura = BanderasPruebas.Texto("captura_menu");
		cuadrosHasta = BanderasPruebas.Entero("cuadros", 120);
		foreach (var c in (BanderasPruebas.Texto("capturas") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))   // ruta@cuadro;ruta@cuadro
			capturas.Add((c[..c.LastIndexOf('@')], int.Parse(c[(c.LastIndexOf('@') + 1)..])));
		foreach (var t in (BanderasPruebas.Texto("teclas") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))   // cuadros en que se pulsa una tecla
			teclas.Add(int.Parse(t));
		foreach (var paso in (BanderasPruebas.Texto("raton") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
		{
			var p = paso.Split(',');
			guion.Add((short.Parse(p[0]), short.Parse(p[1]), p.Length > 2 && p[2] == "clic"));
		}

		if (BanderasPruebas.Texto("ir") is { } irs) ir = Convert.ToUInt32(irs, 16);
		irCuadro = BanderasPruebas.Entero("ir_cuadro", irCuadro);
		try { Altavoz.ArmarBancos(Datos.V2()); }
		catch (Exception ex) { GD.PrintErr($"[openarsenal] menú sin sonido: {ex.Message}"); }
		Ui.Mezclador = Altavoz.Mezclador;
		Ui.SiguienteBlup = () => blups.Siguiente(azarBlup);   // FUN_004647b0: los documentos que se escriben solos
		if (byte.TryParse(BanderasPruebas.Texto("lengua"), out var lenguaPrueba))   // pruebas: el botón de esa lengua
			CambiarIdioma(lenguaPrueba);
		AddChild(Altavoz);
		reloj.Arrancar((uint)Time.GetTicksMsec());
		Maquina = new FlujoJuego(this) { CentesimasDelCuadro = () => CentesimasDelCuadro };
		Maquina.Arrancar();
	}

	void IrAPrincipal() => GetTree().ChangeSceneToFile("res://Principal.tscn");

	bool sigueLaVentana;

	/// <summary>Los menús son de 640 × 480: la ventana los escala (Viewport: se dibujan a 640 × 480 y la ventana los amplía con el filtro más cercano) con el
	/// aspecto 4:3 conservado y bandas negras; el ratón llega ya en esas coordenadas. La ventana mide la resolución del juego (la de arsenal2.cfg, la misma que
	/// usa la partida; Full HD por omisión), así no cambia de tamaño entre los menús y la partida (la clave de prueba «ventana» = «ancho,alto» la fuerza).
	/// <see cref="_ExitTree"/> deja la ventana como la partida la espera.</summary>
	void EscalarVentana()   // FUN_00421d34 (el modo de arsenal2.cfg o, si no cabe, el mayor que quepa; la profundidad no se prueba) · FUN_00421daa (iniciar el vídeo) · FUN_0047b32f crea la ventana del juego (clase «A R S E N A L Extended Power», 800 × 600); aquí es la de Godot (project.godot) con el modo de arsenal2.cfg
	{
		var w = GetWindow();
		RenderingServer.SetDefaultClearColor(Colors.Black);
		if ((BanderasPruebas.Texto("ventana") ?? "").Split(',') is { Length: 2 } t && int.TryParse(t[0], out var tw) && int.TryParse(t[1], out var th))
			w.Size = new Vector2I(tw, th);
		else
		{
			var cfg = ConfiguracionJuego.Actual;
			Vista.ModosVideo.ModoDeVentanaInicial(w);
			if (!Vista.ModosVideo.Fijar(w, cfg.AnchoPantalla, cfg.AltoPantalla) && System.Linq.Enumerable.LastOrDefault(Vista.ModosVideo.Lista) is { } mayor)
				Vista.ModosVideo.Fijar(w, mayor.Ancho, mayor.Alto);
		}

		AjustarPantalla();
		w.SizeChanged += AjustarPantalla;
		sigueLaVentana = true;
		Vista.ModosVideo.RegistrarVentana("menú", w);
	}

	/// <summary>La pantalla lógica de los menús = los 640 × 480 del exe escalados para caber en la ventana (franjas negras en el eje largo): los widgets siguen en
	/// las coordenadas del exe y se dibujan centrados (<see cref="Pantalla"/>.Origen), salvo los cilindros del menú principal, pegados al borde izquierdo
	/// (<see cref="AnclarCilindros"/>).</summary>
	void AjustarPantalla()
	{
		var w = GetWindow();
		Pantalla = PantallaMenus.De(w.Size.X, w.Size.Y);
		// el recorte del pintor (DAT_004c919c…, 0…639 × 0…479 en el exe) cubre toda la pantalla lógica: sin esto lo que cae fuera del panel del exe, como los
		// cilindros pegados al borde izquierdo, no se dibuja
		Ui.Recorte = new Interfaz.Rect { X0 = (short)-Pantalla.OrigenX, Y0 = (short)-Pantalla.OrigenY, X1 = (short)(Pantalla.Ancho - Pantalla.OrigenX - 1), Y1 = (short)(Pantalla.Alto - Pantalla.OrigenY - 1) };
		w.ContentScaleSize = new Vector2I(Pantalla.Ancho, Pantalla.Alto);
		w.ContentScaleMode = Window.ContentScaleModeEnum.Viewport;
		w.ContentScaleAspect = Window.ContentScaleAspectEnum.Expand;
		w.ContentScaleStretch = Window.ContentScaleStretchEnum.Fractional;
		GD.Print($"[juego] pantalla lógica de los menús {Pantalla.Ancho}x{Pantalla.Alto} (escala {Pantalla.Escala.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)}) · origen del exe {Pantalla.OrigenX},{Pantalla.OrigenY} · ventana {w.Size.X}x{w.Size.Y}");
	}

	public PantallaMenus Pantalla = PantallaMenus.De(640, 480);

	readonly System.Runtime.CompilerServices.ConditionalWeakTable<SlidePanel, object> anclados = new();

	/// <summary>Los cilindros del menú principal (el periscopio: TopCylinder 0x80, que lleva dentro al BtmCylinder 0x81) van pegados al borde izquierdo de la ventana: se mueven
	/// −OrigenX en las coordenadas del exe (con sus destinos de deslizamiento, SlidePanel.Mover), una vez por cilindro y otra si la ventana cambia.
	/// NOTA DEL REMAKE: el exe los pinta en su pantalla de 640 × 480.</summary>
	void AnclarCilindros()
	{
		if (Raiz != null)
			PantallaMenus.AbrirRaiz(Raiz);
		foreach (var id in new ushort[] { 0x80 })   // el de abajo (0x81) es hijo del de arriba: se mueve con él
			if (Ui.BuscarId(id) is TopCylinder c)   // el id 0x80 también lo usan los paneles de otras pantallas (la sala de Solo Game): solo el periscopio
			{
				var hecho = anclados.TryGetValue(c, out var o) ? (int)o : 0;
				var dx = -Pantalla.OrigenX - hecho;
				if (dx == 0)
					continue;
				c.Mover((short)dx, 0);
				anclados.AddOrUpdate(c, -Pantalla.OrigenX);
				GD.Print($"[juego] cilindro 0x{id:x} pegado al borde izquierdo (x del exe {-Pantalla.OrigenX})");
			}
	}

	/// <summary>Sin la escala del menú: la partida (Principal) dibuja a la resolución de su ventana.</summary>
	public override void _ExitTree()
	{
		var w = GetWindow();
		if (sigueLaVentana)   // la partida directa sale sin escalar
			w.SizeChanged -= AjustarPantalla;
		w.ContentScaleMode = Window.ContentScaleModeEnum.Disabled;
		w.ContentScaleSize = Vector2I.Zero;
	}

	Vector2 Logica(Vector2 p) => p;   // el ratón llega en la pantalla lógica; PonerRaton lo pasa a las coordenadas del exe

	public override void _Input(InputEvent e)
	{
		if (Maquina == null)
			return;
		switch (e)
		{
			case InputEventMouseMotion m:
				PonerRaton(Logica(m.Position));
				break;
			case InputEventMouseButton b:
				PonerRaton(Logica(b.Position));
				RatonGodot.Boton(Ui.Raton, b);
				break;
			case InputEventKey k:
				TeclasGodot.Recibir(Ui.Teclado, k, true);
				break;
		}
	}

	void PonerRaton(Vector2 p) => (Ui.Raton.CrudoX, Ui.Raton.CrudoY) = Pantalla.AlExe(p.X, p.Y);

	/// <summary>Pruebas: la clave «raton» son coordenadas del exe (0…639 × 0…479).</summary>
	void PonerRatonExe(short x, short y) => (Ui.Raton.CrudoX, Ui.Raton.CrudoY) = (x, y);

	/// <summary>FUN_004425ac (el botón de una lengua del menú): si están sus archivos (FUN_004593be), la voz 0x151 y, cuando calla
	/// (FUN_0046b2ee), la lengua pasa a la configuración (DAT_004d3600) y se graba (FUN_004599ac), se recargan los textos (FUN_0044378a) y los
	/// bancos de sonido con las voces de esa lengua (FUN_0046b76f) y suena la voz 0x152.</summary>
	void CambiarIdioma(byte lengua)
	{
		var len = OpenArsenal.Motor.Infra.Idioma.Sufijo(lengua);
		if (!File.Exists(Path.Combine(Datos.V2(), "datos", "textos", len, "messages." + len)))
			return;
		Altavoz.Mezclador.Voz(0x151);
		idiomaPendiente = lengua;
		GD.Print($"[openarsenal] lengua: cambia a {len}");
	}

	int idiomaPendiente = -1;

	void AplicarIdioma()
	{
		if (idiomaPendiente < 0 || Altavoz.Mezclador.VozSonando != 0)
			return;
		ConfiguracionJuego.Actual.Bytes[0x40] = (byte)idiomaPendiente;
		ConfiguracionJuego.Grabar();
		Ui.IdiomaActual = (byte)idiomaPendiente;
		idiomaPendiente = -1;
		lineas = Datos.Mensajes();
		try { Altavoz.ArmarBancos(Datos.V2()); } catch (System.Exception e) { GD.PrintErr($"[openarsenal] lengua: bancos de sonido: {e.Message}"); }
		Altavoz.Mezclador.Voz(0x152);
		GD.Print($"[openarsenal] lengua: {Datos.Lengua}");
	}

	/// <summary>FUN_004098fd (el bucle del programa): cada cuadro corre el manejador de la pantalla vigente (PTR_FUN_004b7a78 = <c>Ui.Manejador</c>, tras el
	/// reloj, la interfaz y el ratón de FUN_004098c2) hasta que la máquina de pantallas sale (DAT_004c8358); el arranque (FUN_00409333) lo da la máquina
	/// (FlujoJuego) y el cierre (FUN_00409580) la salida de Godot; FUN_0047a688 (copiar la pantalla trasera a la visible cada cuadro) es el ciclo de dibujo de Godot
	/// (<c>QueueRedraw</c>).</summary>
	public override void _Process(double delta)
	{
		if (Maquina == null)
			return;
		AnclarCilindros();
		AplicarIdioma();
		{
			cuadro++;
			reloj.Paso((uint)Time.GetTicksMsec());
			Ui.Animar = reloj.PulsoRapido;
			Ui.PulsoPaneles = pulsoPaneles.Paso(delta);
			Ui.TickParpadeo = reloj.Alterna60;
			Ui.Fuentes.RelojArcoiris = reloj.PulsoParpadeo;
			Ui.Fuentes.Parpadeo = Ui.Intermitencia5e = reloj.Fase5e;
			Ui.Intermitencia = reloj.Fase5d;
			if (cuadro % 15 == 0 && cuadro / 15 - 1 < guion.Count)
			{
				var (x, y, clic) = guion[cuadro / 15 - 1];
				PonerRatonExe(x, y);
				Ui.Raton.CrudoBotones = (ushort)(clic ? 1 : 0);
			}

			if (ir != 0 && cuadro == irCuadro)
				OpenArsenal.Presentacion.Widgets.Flujo.IrA(Ui, Maquina.Pantalla(ir));
			Ui.Teclado.Tomar();   // FUN_0042ba4f
			if (teclas.Contains(cuadro))
			{
				Ui.Tecla = 0x101;
			}

			Ui.Transcurrir(CentesimasDelCuadro);
			Ui.Manejador?.Invoke();
			Ui.Gestionar();
			Ui.Raton.Leer();
			Maquina.CadaCuadro();
		}

		QueueRedraw();
		if (filtroProfundidad == null)
			AddChild(filtroProfundidad = new OpenArsenal.Godot.Vista.FiltroProfundidad(90));
		filtroProfundidad.Actualizar("menupal");   // FUN_0045a638(menupal): la paleta del menú
		if (capturas.Count > 0 && capturas[0].Cuadro <= cuadro)
		{
			var (ruta, _) = capturas[0];
			capturas.RemoveAt(0);
			GetViewport().GetTexture().GetImage().SavePng(ruta);
			GD.Print($"[juego] captura {ruta} · cuadro {cuadro} · pantalla {Maquina.NombrePantalla}");
			if (capturas.Count == 0)
				GetTree().Quit();
		}

		if (captura != null && cuadro >= cuadrosHasta)
		{
			GetViewport().GetTexture().GetImage().SavePng(captura);
			GD.Print($"[juego] sonidos de la interfaz {string.Join(" ", System.Linq.Enumerable.Select(Ui.Sonidos, q => $"{q.Id}@{q.X}"))} · el mezclador tomó {Altavoz.Mezclador.Asignados} · rocola {Maquina.Cancion ?? "-"}");
			GD.Print($"[juego] captura {captura} · cuadro {cuadro} · pantalla {Maquina.NombrePantalla}");
			GetTree().Quit();
		}
	}

	/// <summary>La tecla del cuadro (Ui.Tecla) vive hasta después del dibujo: el campo del nombre (InputCursor) la toma al dibujarse.</summary>
	public override void _Draw()
	{
		try { Dibujar(); }
		finally { Ui.Tecla = 0x100; }
	}

	void Dibujar()
	{
		if (Maquina == null)
			return;
		DrawRect(new Rect2(0, 0, Pantalla.Ancho, Pantalla.Alto), Colors.Black);
		DrawSetTransform(new Vector2(Pantalla.OrigenX, Pantalla.OrigenY));
		var p = new PintorGodot(this, Ui);
		PintorGodot.Banco4 = Maquina.Banco4;
		Raiz.Dibujar(p);
		Maquina.DibujarEncima(this, p);
		if (Ui.Fundido is { } fu)   // el fundido en curso oscurece la pantalla (la mezcla PTR_FUN_004baae0 del dibujo); lo suelta la pantalla siguiente
			DrawRect(new Rect2(-Pantalla.OrigenX, -Pantalla.OrigenY, Pantalla.Ancho, Pantalla.Alto), new Color(0, 0, 0, 1f - fu.Nivel / 64f));
		PintorGodot.Banco4 = "menus";
		Ui.Raton.Dibujar(p, Ui);
	}
}
