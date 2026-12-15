using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Motor;
using OpenArsenal.Presentacion.Widgets;
using Interfaz = OpenArsenal.Presentacion.Widgets.Interfaz;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Fin;

/// <summary>El fin de la partida del Motor (Partida.Terminada): el cuaderno con el conteo real de cada campamento → la espera de tecla → la
/// carrera del local (FUN_004655e1 → FUN_00465523 → FUN_004654a5: los documentos citation/blame, promotion/degrade y prison en cartas) →
/// la salida (FUN_0046542b: veteranos con rangos, segundos al perfil y el perfil grabado) → el libro de récords (si dio de alta un puesto)
/// → el destino.</summary>
public partial class FinDePartida : Node2D
{
	readonly Partida partida;
	readonly Func<int, int> colorDe;
	readonly Interfaz ui;
	readonly Panel raiz;
	readonly DatosCuadernoMotor datos;
	readonly List<string> pasos = new();
	readonly EjecutorFlujoFin ejec = new();
	readonly PerfilApf perfil = OpenArsenal.Godot.Juego.PerfilesJuego.EnUso() ?? PerfilApf.Inicial();
	Cuaderno cuaderno;
	HitAnyKey espera;
	LibroDelFin libro;
	readonly RelojInterfaz reloj = new();
	string destino;
	bool destinoAvisado;
	/// <summary>El destino del fin es «¿reiniciar esta partida?» (FlujoFin paso 10); si no, el menú principal (paso 11).</summary>
	public bool Reiniciar { get; private set; }
	public enum Etapa { Cuaderno, EsperaTecla, Documentos, Libro, Pregunta, Destino }
	public Etapa Actual { get; private set; } = Etapa.Cuaderno;
	public bool Terminado => Actual == Etapa.Destino && enDestino > 1;
	double enDestino;

	/// <summary>La cabecera del escenario en juego que decide el avance de campaña: DAT_004ca120 (bit 1 = de campaña, bit 2 = el último), el documento propio
	/// (DAT_004ca121), el siguiente escenario (DAT_004ca13f) y la carpeta de la que sale.</summary>
	public sealed record DatosCampania(byte Bits, string Nombre, string Siguiente, string Carpeta, string Propio = "")
	{
		public static DatosCampania De(OpenArsenal.Motor.Archivos.Escenario e, string ruta)
		{
			string T(int i) { var b = e.Textos[(30 * i)..(30 * i + 30)]; var n = Array.IndexOf(b, (byte)0); return System.Text.Encoding.Latin1.GetString(b, 0, n < 0 ? 30 : n); }
			return new DatosCampania(e.Bytes24[4], T(0), T(1), ruta == null ? "" : System.IO.Path.GetDirectoryName(ruta) ?? "", T(2));
		}
	}

	readonly DatosCampania campania;
	string siguienteDocumento;
	/// <summary>La ruta del siguiente escenario de la campaña, cuando se ganó el actual y se leyó su documento (la partida siguiente la arranca Principal).</summary>
	public string SiguienteEscenario { get; private set; }
	bool DeCampania => campania != null && (campania.Bits & 1) != 0;
	/// <summary>«&lt;0x4ca15d&gt;.asf», el propio nivel de campaña, en la carpeta de la campaña.</summary>
	string AsfPropio => System.IO.Path.Combine(campania.Carpeta, campania.Propio + ".asf");

	public FinDePartida(Partida partida, Func<int, int> colorDe, DatosCampania campania = null, OpenArsenal.Presentacion.Sonido.Mezclador mezclador = null)
	{
		this.campania = campania;
		this.partida = partida;
		this.colorDe = colorDe;
		var lineas = Datos.Mensajes();
		var paleta = PintorGodot.Paleta("menupal");
		var gamepal = PintorGodot.Paleta("gamepal");
		ui = new Interfaz { Fuentes = PintorGodot.Fuentes, Animar = true, Intermitencia = true, Paleta = paleta, AnchoPantalla = 640, AltoPantalla = 480 };
		ui.SembrarColores();
		ui.Teclado = new Teclado(ui);
		ui.Mezclador = mezclador;
		ui.SiguienteBlup = partida.SonidoBlup;   // FUN_004647b0
		ui.Texto = id => id == 0 ? "" : id < lineas.Length ? lineas[id] : $"#{id}";
		ui.ColorJugador = (j, tono) => PintorGodot.ColorCamps(colorDe(j), tono);   // FUN_0046bb72
		ui.Tam4 = i => PintorGodot.Tam4(i);
		raiz = ui.RaizNueva(0, 0, 0, 0);   // FUN_0047daa3
		datos = new DatosCuadernoMotor(partida, perfil);
		ArmarEjecutor();
		Ejecutar("InicioDelFin", partida.InicioDelFin());
	}

	/// <summary>Paso 1 (FUN_00465757 con algún jugador con eventos): el cuaderno (~FUN_0046352f) y desde ya el aviso «pulsa una tecla» que sale a
	/// los 0x32 cuadros y sigue a FUN_00465714 (<see cref="PrimeraTecla"/>). Sin eventos no hay cuaderno: el paso 2 va directo a la salida.</summary>
	void AbrirCuaderno()
	{
		PintorGodot.Banco4 = "menus";
		cuaderno = new Cuaderno(ui, datos);
		raiz.Agregar(cuaderno);
		cuaderno.Estado |= 0x40;   // la ventana entra (FUN_0047c82b la deja en su lugar)
		espera = new HitAnyKey(ui, 10, 0x32, PrimeraTecla, new Campanas(ui));
		raiz.Agregar(espera);
	}

	/// <summary>FUN_00465714: con el conteo ya saltado o terminado (DAT_004d4290) sigue a FUN_004656fd; si no, lo salta y pone otro aviso sin espera.</summary>
	void PrimeraTecla() => Ejecutar($"FUN_00465714(saltado:{cuaderno.Saltado})", Partida.CuadernoTerminado(cuaderno.Saltado));

	/// <summary>Un cuadro del bucle del programa (FUN_004098c2). El conteo avanza una vez por centésima (su temporizador +0x104): el cuadro dibujado da una y aquí
	/// van las demás que pasaron.</summary>
	public override void _Process(double delta)
	{
		reloj.Cuadro(delta, ui);
		ui.Teclado.Tomar();
		ui.Transcurrir(reloj.Centesimas);
		ui.Manejador?.Invoke();
		ui.Gestionar();
		ui.Raton.Leer();
		var desliza = ui.PulsoPaneles;
		ui.PulsoPaneles = false;
		for (var n = 1u; n < reloj.Centesimas; n++)
			cuaderno?.Contar();
		ui.PulsoPaneles = desliza;
		if (DisplayServer.GetName() == "headless")   // sin ventana no hay _Draw, y lo que avanza al dibujarse avanza aquí
			raiz.Dibujar(new OpenArsenal.Godot.Widgets.PintorNulo());
		if (Actual == Etapa.Cuaderno && cuaderno is { Saltado: true, Fase: 0 })
			Actual = Etapa.EsperaTecla;   // el conteo acabó: la tecla siguiente va a FUN_004656fd
		if (Actual == Etapa.Destino)
			enDestino += delta;
		QueueRedraw();
	}

	public override void _Input(InputEvent e)
	{
		if (e is not InputEventMouse)
			return;
		var p = GetLocalMousePosition();
		(ui.Raton.CrudoX, ui.Raton.CrudoY) = ((short)Mathf.Clamp(p.X, 0, 639), (short)Mathf.Clamp(p.Y, 0, 479));
		RatonGodot.Boton(ui.Raton, e);
	}

	public override void _UnhandledKeyInput(InputEvent e)
	{
		if (e is InputEventKey k)
			TeclasGodot.Recibir(ui.Teclado, k, false);
	}

	/// <summary>Las capturas de prueba: Enter, que cierra la espera del cuaderno, la carta o el libro.</summary>
	public void Pulsar() => ui.Teclado.Pulsar(0x0d);

	/// <summary>FUN_004656fd: la transición 0xa7 a la carrera (FUN_004655e1): la carrera del local se cierra (Partida.CerrarCarrera) y sus documentos
	/// se muestran uno tras otro.</summary>
	void SeguirTrasTecla() => Ejecutar("FUN_004656fd", FlujoFin.TrasCuaderno());

	/// <summary>Los pasos del flujo (FlujoFin) con la pantalla o acción de Godot que hace cada uno.</summary>
	void ArmarEjecutor()
	{
		ejec
			.Paso(1, AbrirCuaderno)
			.Paso(2, Salida)      // sigue a la salida (FUN_0046542b)
			.Paso(30, () =>       // el conteo queda saltado (DAT_004d4290 = 1) y pone el aviso «pulsa una tecla» sin espera (FUN_00462d5b(10, 0)), que sigue a FUN_004656fd
			{
				cuaderno.Saltado = true;
				espera = new HitAnyKey(ui, 10, 0, SeguirTrasTecla, new Campanas(ui));
				raiz.Agregar(espera);
			})
			.Paso(32, SeguirTrasTecla)   // el manejador pasa a FUN_004656fd
			.Paso(31, CerrarCarrera)   // transición 0xa7 a la carrera (FUN_004655e1)
			.Paso(3, GuardarVeteranos)
			.Paso(4, GrabarPerfil)
			.Paso(9, AbrirLibro)
			.Paso(8, IrAlDestino)      // el menú (FUN_0040872d)
			.Paso(10, PreguntarReiniciar)
			.Paso(11, () => Destino(false))
			.Paso(5, SalirDelJuego)
			.Paso(6, () => GD.Print("[openarsenal] fin: destino «sala de red» (0.4: sin partida en red)"))
			.Paso(7, IrAlDestino)      // campaña (FUN_004410fc): sus pasos los da FlujoFin.Campania desde IrAlDestino
			.Paso(12, PreguntarReiniciarCampania).Paso(13, PreguntarReiniciarCampania)
			.Paso(14, () => OpenArsenal.Godot.Juego.EscenariosDesbloqueados.Desbloquear(AsfPropio, campania.Propio))   // ~FUN_00402756, NOTA DEL REMAKE: a la carpeta escenarios del jugador, no al .adf
			.Paso(15, () => Destino(false))   // sigue a la sala (FUN_00441e30): el menú
			.Paso(16, () =>            // el siguiente .asf al perfil (DAT_004d408a)
			{
				var ultimo = System.Text.Encoding.Latin1.GetBytes(campania.Siguiente + ".asf");
				Array.Clear(perfil.Ultimo);
				Array.Copy(ultimo, perfil.Ultimo, Math.Min(ultimo.Length, 29));
				siguienteDocumento = campania.Siguiente;
			})
			.Paso(17, () => MostrarCarta(campania.Siguiente, () => Destino(false), true))   // FUN_00464f01(DAT_004ca13f, FUN_0044106f, 0, 1): animado, y luego el menú
			.Paso(18, () => Array.Clear(perfil.Ultimo));   // borra el último escenario del perfil
	}

	void Ejecutar(string origen, IReadOnlyList<int> pasosDelFlujo)
	{
		ejec.Ejecutar(origen, pasosDelFlujo);
		pasos.Add(ejec.Registro[^1]);
	}

	/// <summary>Paso 31: la carrera del local se cierra (Partida.CerrarCarrera) y sus documentos se muestran uno tras otro.</summary>
	void CerrarCarrera()
	{
		carrera = perfil.AEstado();
		rangoAntes = carrera.Rango;
		documentos = partida.CerrarCarrera(carrera, CiudadLocal, DateTime.Now, out var puntos);
		perfil.Bytes6[5] = (byte)Carrera.Titulo(carrera.Reputacion);   // FUN_00465523: DAT_004d40ad = FUN_004625a2(DAT_004d40b4), la ideología del perfil
		(grado, estrellas) = (Carrera.Grado(puntos), Carrera.Estrellas(puntos));
		pasos.Add($"Carrera(puntos {puntos}, grado {grado}) → [{string.Join(",", documentos)}]");
		Actual = Etapa.Documentos;
		PintorGodot.Banco4 = "menus";
		MostrarDocumento(0);
	}

	Carrera.Estado carrera;
	int rangoAntes, grado, estrellas;
	List<string> documentos;

	string CiudadLocal => partida.CiudadDe[partida.Local & 7] ?? "";

	/// <summary>FUN_00464f01(documento, siguiente, 0, 0): la carta con el documento entero (sin animar) y su ✓ hacia el siguiente; el texto es
	/// la plantilla «&lt;documento&gt;.eng» sustituida (FUN_00464449) con el jugador: la fecha (FUN_0045e091), el rango (FUN_0045d8b1 con
	/// DAT_004d40ac: el de antes hasta que FUN_00465523 lo cambia, para promotion/degrade y prison el nuevo), el nombre (DAT_004d4062), la
	/// ciudad del campamento, la nación (texto 0xe0 + DAT_004d40a9) y el texto del grado (tabla 0x4c3e6e); «award» anota el premio en la carrera.
	/// Sin más documentos sigue a la salida (FUN_0046542b).</summary>
	void MostrarDocumento(int i)
	{
		if (i >= documentos.Count)
		{
			perfil.DesdeEstado(carrera);
			Salida();
			return;
		}

		var doc = documentos[i];
		var k = documentos.FindIndex(x => x is "promotion" or "degrade");   // FUN_00465523 cambia DAT_004d40ac antes de abrir ese documento
		var rango = k >= 0 && i >= k ? carrera.Rango : rangoAntes;
		var h = DateTime.Now;
		var datos = new MaquetaDocumento.Datos
		{
			Fecha = Carrera.Fecha((Carrera.Idioma)ui.IdiomaActual, h.Day, ui.Texto((ushort)(0x27e + h.Month - 1)), h.Year),
			Rango = OpenArsenal.Logica.Diplomacia.Asesor.Titulo(t => ui.Texto((ushort)t), rango),
			Nombre = PerfilApf.Texto(perfil.Jugador), Ciudad = CiudadLocal, Nacion = ui.Texto((ushort)(0xe0 + perfil.Bytes6[1])),
			Citacion = ui.Texto((ushort)Carrera.Grados[Math.Clamp(grado, 0, Carrera.Grados.Length - 1)].Texto),
			Cinta = MaquetaDocumento.Cinta(CiudadLocal), Estrellas = estrellas, Grado = grado, NacionIndice = perfil.Bytes6[1], RangoIndice = rango,
			Carrera = carrera,
		};
		var carta = Carta.Abrir(ui, doc, UnaVez(() => { raiz.QuitarId(0xa9); MostrarDocumento(i + 1); }), null, false, ui.GrisOscuro);
		var dir = Datos.DirTextos;
		foreach (var w in carta.Texto.Hijos.Valores())
			if (w is OpenArsenal.Presentacion.Sala.DocumentoWin d)
			{
				d.Datos = datos;
				d.TextoDocumento = OpenArsenal.Motor.Infra.DocumentoAdf.Cargar(doc + "." + Datos.Lengua, dir, n => System.IO.File.Exists(n) ? System.IO.File.ReadAllBytes(n) : null, null, d.Datos);
			}

		GD.Print($"[openarsenal] fin: documento {doc}");
	}

	/// <summary>FUN_0046542b: con rangos (DAT_004c835a &amp; 0x80) los veteranos del local a su perfil (FUN_0046523b); los segundos de juego al
	/// perfil (DAT_004d40c4) y el perfil grabado (FUN_0045cfe8); luego el libro de récords si dio de alta un puesto, si no el destino.</summary>
	void Salida()
	{
		var conRangos = OpenArsenal.Godot.Juego.ConfiguracionJuego.ConRangos;   // DAT_004c835a & 0x80
		Actual = Etapa.Cuaderno;   // hasta que el libro o el destino lo cambien
		Ejecutar($"SalidaDelFin(puesto {datos.Puesto})", partida.SalidaDelFin(perfil, conRangos, false, DeCampania, datos.Puesto));
	}

	/// <summary>Paso 3: con rangos, los veteranos del local a su perfil (FUN_0046523b).</summary>
	void GuardarVeteranos()
	{
		perfil.Veteranos.Clear();
		foreach (var (t, of, def, nombre) in partida.VeteranosDelLocal(perfil.Rango))
			perfil.Veteranos.Add(((byte)t, (byte)of, (byte)def, (ushort)nombre));
	}

	/// <summary>Paso 9: el libro de récords (música 0x93); al cerrarlo sigue el destino.</summary>
	void AbrirLibro()
	{
		PintorGodot.Banco4 = "menus";
		libro = new LibroDelFin(ui, datos, UnaVez(IrAlDestino));
		PantallaLibro.Abrir(ui, libro);
		Actual = Etapa.Libro;
	}

	/// <summary>FUN_0045cfe8: el perfil en uso a su archivo de la carpeta de perfiles del jugador (sin perfil, nada).</summary>
	void GrabarPerfil()
	{
		var archivo = PerfilApf.Texto(perfil.Archivo);
		if (archivo.Length == 0)
			return;
		var dir = System.IO.Path.Combine(OS.GetUserDataDir(), "perfiles");
		System.IO.Directory.CreateDirectory(dir);
		System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, archivo), perfil.Escribir());
		GD.Print($"[openarsenal] fin: perfil {archivo} grabado (rango {perfil.Rango}, ideología {perfil.Bytes6[5]})");
	}

	/// <summary>La acción con la que termina una transición (Flujo.Programar) queda como manejador de cada cuadro; en el exe esa acción es una
	/// pantalla que pone el suyo (FUN_0040872d empieza con PTR_FUN_004b7a78 = FUN_0047b934). Aquí se suelta antes de correr: corre una vez.</summary>
	Action UnaVez(Action a) => () => { ui.Manejador = null; a(); };

	void IrAlDestino()
	{
		var gano = datos.Gano(partida.Local);
		if (DeCampania)
		{
			Ejecutar($"FUN_004410fc(gano:{gano})", FlujoFin.Campania(gano, false, campania.Bits, string.IsNullOrEmpty(campania.Siguiente),
				OpenArsenal.Godot.Juego.EscenariosDesbloqueados.Existe(campania.Propio), System.IO.File.Exists(AsfPropio)));
			if (siguienteDocumento != null && Actual != Etapa.Destino)   // ganó y hay siguiente: su documento y luego su partida (FUN_0044109e)
			{
				var ruta = System.IO.Path.Combine(campania.Carpeta, siguienteDocumento + ".asf");
				siguienteDocumento = null;
				var doc = System.IO.File.Exists(ruta) ? DatosCampania.De(OpenArsenal.Motor.Archivos.Escenario.Leer(ruta), ruta).Nombre : null;
				EmpezarDeCampania(doc, () =>
				{
					SiguienteEscenario = ruta;
					destino = "Destino: siguiente escenario de la campaña";
					Actual = Etapa.Destino;
				});
			}

			return;
		}

		Ejecutar($"MenuDelFin(gano:{gano})", Partida.MenuDelFin(gano, false, true));
	}

	/// <summary>FUN_0044109e con el escenario ya cargado: su propio documento (DAT_004ca121) animado, con empezar (0x441059 → <paramref name="empezar"/>) y
	/// volver al menú (FUN_0044106f; con DAT_004c835a &amp; 0x40, salir del juego FUN_0044107f); sin documento empieza directo.</summary>
	void EmpezarDeCampania(string doc, Action empezar)
	{
		void Empezar()   // FUN_00441059: rangos (DAT_004c835a |= 0x80), el perfil grabado (FUN_0045cfe8) y la partida (FUN_0044f772)
		{
			OpenArsenal.Godot.Juego.ConfiguracionJuego.OpcionesPartida |= 0x80;
			GrabarPerfil();
			empezar();   // FUN_00441065: FUN_0044f772 (empezar la partida), la raíz suelta a sus hijos (vslot 0x148) y el fundido hacia FUN_0040858a (FUN_0044106a es el salto a FUN_004086ec, el mismo cierre)
		}

		if (string.IsNullOrEmpty(doc))
			Empezar();
		else
			MostrarCarta(doc, Empezar, true, partida.SalirAlTerminar ? SalirDelJuego : () => Destino(false));
	}

	void SalirDelJuego()
	{
		GD.Print("[openarsenal] fin: destino «salir del juego» (FUN_0044107f)");
		GetTree().Quit();
	}

	/// <summary>FUN_00464f01: una carta con el documento <paramref name="doc"/> (la plantilla «&lt;doc&gt;.eng»), escrito poco a poco si <paramref name="animar"/>;
	/// su ✓ sigue a <paramref name="despues"/> y su segundo botón, si lo hay, a <paramref name="otra"/>.</summary>
	void MostrarCarta(string doc, Action despues, bool animar = false, Action otra = null)
	{
		Actual = Etapa.Documentos;
		PintorGodot.Banco4 = "menus";
		var carta = Carta.Abrir(ui, doc, UnaVez(() => { raiz.QuitarId(0xa9); despues(); }), otra == null ? null : UnaVez(() => { raiz.QuitarId(0xa9); otra(); }), animar, ui.GrisOscuro);
		foreach (var w in carta.Texto.Hijos.Valores())
			if (w is OpenArsenal.Presentacion.Sala.DocumentoWin d)
				d.TextoDocumento = OpenArsenal.Motor.Infra.DocumentoAdf.Cargar(doc + "." + Datos.Lengua, Datos.DirTextos, n => System.IO.File.Exists(n) ? System.IO.File.ReadAllBytes(n) : null, null, d.Datos);
		GD.Print($"[openarsenal] fin: documento {doc}");
	}

	/// <summary>Pasos 12 y 13: la pregunta de reiniciar (texto 748): sí vuelve a cargar el escenario (FUN_0044109e: su documento y luego la partida),
	/// no va al menú (~FUN_0044106f).</summary>
	void PreguntarReiniciarCampania()
	{
		Actual = Etapa.Pregunta;
		OkPanel.Pregunta(ui, System.Text.Encoding.Latin1.GetBytes(ui.Texto(FlujoFin.TextoReiniciarCampania) + "\0"),
			() => EmpezarDeCampania(campania.Nombre, () => Destino(true)), () => Destino(false));
	}

	/// <summary>Paso 10: «Restart this game?» (texto 998): sí recarga la partida (FUN_00408713), no vuelve al menú (~FUN_00441e30).</summary>
	void PreguntarReiniciar()
	{
		Actual = Etapa.Pregunta;
		OkPanel.Pregunta(ui, System.Text.Encoding.Latin1.GetBytes(ui.Texto(FlujoFin.TextoReiniciar) + "\0"), () => Destino(true), () => Destino(false));
	}

	void Destino(bool reiniciar)
	{
		Reiniciar = reiniciar;
		destino = reiniciar ? "Destino: reiniciar la partida («Restart this game?» → sí)" : "Destino: menú principal";
		Actual = Etapa.Destino;
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(-4000, -4000, 8000, 8000), Colors.Black);   // tapa la partida que quedó debajo
		if (Actual == Etapa.Destino)   // el cambio de escena (Principal) llega en los cuadros siguientes: mientras, negro
		{
			if (!destinoAvisado)
			{
				destinoAvisado = true;
				GD.Print($"[openarsenal] fin: {destino} · pasos {string.Join(" | ", pasos)}");
			}

			return;
		}

		PintorGodot.Banco4 = "menus";
		raiz.Dibujar(new PintorGodot(this, ui));
	}

	public IReadOnlyList<string> Pasos => pasos;

	sealed class Campanas : IPantallaCampanas
	{
		readonly Interfaz ui;
		public Campanas(Interfaz ui) => this.ui = ui;
		public int Estado => ui.Tecla;
		public uint Banderas => ui.Teclado.Banderas;
		public IEnumerable<OpenArsenal.Motor.Infra.Campana> Campanas_ => Array.Empty<OpenArsenal.Motor.Infra.Campana>();
		IEnumerable<OpenArsenal.Motor.Infra.Campana> IPantallaCampanas.Campanas => Campanas_;
		public Action Funcion(uint f) => () => { };
	}

	sealed class LibroDelFin : ILibroRecords
	{
		readonly DatosCuadernoMotor d;
		readonly Action alCerrar;
		readonly Interfaz ui;
		public LibroDelFin(Interfaz ui, DatosCuadernoMotor d, Action alCerrar) { this.ui = ui; this.d = d; this.alCerrar = alCerrar; }
		public LibroRecords Libro => d.Libro;
		public int Puesto => d.Puesto;
		public Action Despues => alCerrar;
		public int Estado => ui.Tecla;
		public uint Banderas => ui.Teclado.Banderas;
		public IEnumerable<OpenArsenal.Motor.Infra.Campana> Campanas => Array.Empty<OpenArsenal.Motor.Infra.Campana>();
		public Action Funcion(uint f) => () => { };
		/// <summary>La tecla del aviso «pulsa una tecla» (FUN_00465fda): la transición de 0x93 a 0x93 con el modo 4 marca los hijos de la raíz (el libro y el aviso se destruyen al dibujar) y sigue con el destino; así la carta del siguiente escenario no sale sobre el libro.</summary>
		public void Cerrar() => Flujo.Programar(ui, 0x93, 0x93, 4, alCerrar);   // alCerrar suelta el manejador (UnaVez): corre una sola vez
	}
}

/// <summary>Lo que el cuaderno lee de la partida del Motor (Partida.RegistroDeFin) y lo que le pide: el conteo (Partida.Conteo) y el alta en
/// el libro de récords (FUN_00465a84).</summary>
public sealed class DatosCuadernoMotor : IDatosCuaderno
{
	readonly Partida p;
	readonly PerfilApf perfil;
	public readonly LibroRecords Libro = OpenArsenal.Motor.Infra.ArchivoRecords.Cargar(RecordsJugador.Ruta);   // el archivo «records» del jugador (user://records)
	public int Puesto = -1;   // DAT_004c3b40

	public DatosCuadernoMotor(Partida p, PerfilApf perfil) { this.p = p; this.perfil = perfil; }

	Partida.RegistroFin R(int j) => p.RegistroDeFin(j);
	public int Local => p.Local;
	public ushort Banderas35a => (ushort)((p.Fin ? 0x20 : 0) | (p.PartidaReanudada ? 0x200 : 0));   // DAT_004c835a: 0x20 la partida acabó, 0x200 (0x4c835b & 2) reanudada
	public bool Presente(int j) => R(j).Presente;
	public byte Nacion(int j) => (byte)R(j).Nacion;
	public byte Comandante(int j) => j == Local ? perfil.Bytes6[0] : (byte)R(j).Comandante;
	public string Nombre(int j) => j == Local ? PerfilApf.Texto(perfil.Jugador) : R(j).Nombre;
	public byte Rango(int j) => (byte)R(j).Rango;
	public byte Ideologia(int j) => (byte)R(j).Ideologia;
	public byte Nivel(int j) => (byte)R(j).Nivel;
	public int Territorio(int j) => R(j).Territorio;
	public int Total(int j) => R(j).Total;
	public int Maximo => Enumerable.Range(0, 8).Where(Presente).Select(Total).DefaultIfEmpty(0).Max();
	public bool Derrotado(int j) => R(j).Derrotado;
	public bool Gano(int j) => R(j).Gano && !R(j).Derrotado;
	public bool CuentaComoGanador(int j) => p.CuentaComoGanador(j);
	/// <summary>El comandante y el nombre del perfil para el local: aquí los dan Comandante(j) y Nombre(j) con j == Local.</summary>
	public void PerfilAlLocal() { }
	public void Resumen(int j) => p.ResumenDelFin(j);
	public ConteoFin Conteo(int j) => p.Conteo(j, () => p.BonoDelFin(j));

	/// <summary>FUN_00465a84: el alta del máximo en el libro (nombre, rango, ideología, ciudad, grado y estrellas del puntaje, puntaje).</summary>
	public void AltaLibro(int j)
	{
		var r = R(j);
		Puesto = Libro.Alta(LibroRecords.Crear(Nombre(j), r.Rango, r.Ideologia, r.Ciudad, Carrera.Grado(r.Total), Carrera.Estrellas(r.Total), r.Total));
		OpenArsenal.Motor.Infra.ArchivoRecords.Guardar(RecordsJugador.Ruta, Libro);   // FUN_0046591d
		var bono = p.BonoDelFin(j);
		GD.Print($"[openarsenal] fin: récord de {Nombre(j)}, {r.Total} puntos ({r.Total - bono} + {bono} por el territorio), puesto {Puesto}");
	}
}

/// <summary>Dónde vive el archivo «records» del jugador: su carpeta de datos de usuario (user://).</summary>
public static class RecordsJugador
{
	public static string Ruta => System.IO.Path.Combine(OS.GetUserDataDir(), "records");
}
