using System;
using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;

namespace OpenArsenal.Godot.Juego;

/// <summary>Custom Game → Solo Game (FUN_0044f8b8) en Godot: la sala (<see cref="VideoRack"/>) con el jugador local dado de alta desde su perfil
/// (FUN_0044c16e en el monitor 0), la lógica del exe en <see cref="SoloGame"/>, el mapa elegido por el minimapa (el selector FUN_004408f8; al volver
/// FUN_0044ec55 y FUN_0044c792: el escenario cargado, la vista previa y la posición del HQ de cada campamento, FUN_0044c6d5) y START, que arranca la
/// partida con <see cref="Partida.EmpezarSoloGame"/> (FUN_0044f3be). EXIT vuelve al menú (FUN_0044df38).</summary>
sealed class SoloGameJuego
{
	const uint Naranja = 0xff9818;   // DAT_004d367c = FUN_0045a74d(0xff, 0x98, 0x18)
	readonly FlujoJuego f;
	readonly Interfaz ui;
	readonly Panel raiz;
	VideoRack rack;
	SoloGame s;
	string archivo;
	Escenario esc;
	Texture2D vista;

	public SoloGameJuego(FlujoJuego flujo, Interfaz ui, Panel raiz) { f = flujo; this.ui = ui; this.raiz = raiz; }

	static byte[] Cfg => ConfiguracionJuego.Actual.Bytes;
	static bool Rangos => ConfiguracionJuego.ConRangos;   // DAT_004c835a & 0x80

	public void Abrir()
	{
		rack = new VideoRack(ui, true, Rangos, Naranja, n => f.Azar.Siguiente(n)) { ConNombres = () => s.HayMapa };
		raiz.Agregar(rack);
		rack.Activar();
		s = new SoloGame(rack) { Presente = i => esc != null && i < esc.Jugadores.Count && Registro(i)?.Presente != 0, CpuDelCampamento = Cpu };
		for (var i = 0; i < 8; i++)
		{
			var m = rack.Monitores[i];
			var n = i;
			m.IdLocal = () => SoloGame.IdLocal;
			m.Rangos = () => Rangos;
			m.Color367c = Naranja;
			m.Animar = () => ui.Animar;
			(m.B5d, m.B5e) = (() => ui.Intermitencia, () => ui.Intermitencia5e);
			m.Comandante = () => (byte)(0x28 + (Registro(n)?.Comandante ?? 0));
			m.Presente = () => Registro(n)?.Presente ?? 0;
			m.NombreJugador = () => Registro(n)?.Ciudad ?? "";
			m.AplicarComandante = (j, c) => { if (Registro(j) is { } r) r.Comandante = c; };   // FUN_0045ce30 sobre el registro del campamento
			m.AvisarRed = () => { if (s.Rack.Monitores[n].Elegir() is { Id: 0 }) { var cpu = Cpu(n); cpu.Id = 0; s.AltaPorComando(cpu, n); } };   // FUN_0044bf05: la CPU de nuevo con el comandante
		}

		foreach (var w in Todos(rack))
		{
			if (w is BotonColor bc)
			{
				bc.MonitorLocal = () => rack.Monitores[s.MonitorLocal];
				bc.AlPulsar = b => CambiarColor((byte)b.Texto);
			}
			else if (w is BotonTexto { Id: 0x9f } br)
				br.AlPulsar = b => ConfiguracionJuego.Rangos((b.Estado & 0x20) != 0);   // FUN_0044d5f1 → FUN_00409648
			else if (w is BotonTexto { Id: 0x10f } bg)
				bg.AlPulsar = _ => AbrirGenerador();   // FUN_0044ed7f: el generador de escenarios
		}

		rack.Minimapa.Anfitrion = () => true;
		rack.Minimapa.HayMapa = () => s.HayMapa;
		rack.Minimapa.Presente = i => s.Presente(i);
		rack.Minimapa.Nombre_ = i => Registro(i)?.Ciudad ?? "";
		rack.Minimapa.Elegido = i => rack.Monitores[i].Elegir();
		rack.Minimapa.ElegirMapa = AbrirSelector;
		rack.Empezar = Empezar;
		rack.Salir = Salir;
		s.Alta(Local(), 0);   // FUN_0044f8b8: el jugador local (FUN_0044c16e) en el monitor 0
		s.RevisarStart();
		ui.Manejador = Cuadro;
		GD.Print($"[openarsenal] solo game · local en el monitor {s.MonitorLocal} · color {s.Jugadores[0].Color}");
		if (BanderasPruebas.Tiene("menu_generador"))   // pruebas: el botón 0x10f, «Generar y buscar» y cerrar la partida generada
			AbrirGenerador();
	}

	/// <summary>FUN_0044ebef, cada cuadro de la sala: sin foco de teclado, Escape es EXIT. Enter (la charla) y Ctrl + Enter son de la red, y la recarga del mapa la
	/// hace <see cref="ElegirMapa"/>.</summary>
	void Cuadro()
	{
		if (ui.Foco == null && ui.Tecla == 0x102)
			Salir();
	}

	static System.Collections.Generic.IEnumerable<Win> Todos(Panel p)
	{
		foreach (var w in p.Hijos.Valores())
		{
			yield return w;
			if (w is Panel h)
				foreach (var x in Todos(h))
					yield return x;
		}
	}

	OpenArsenal.Motor.Archivos.Jugador Registro(int i) => esc?.Jugadores.FirstOrDefault(j => j.Indice == i);

	/// <summary>FUN_0044c16e con el perfil (FUN_0044f8b8): id 1, color DAT_004d40a8, nación DAT_004d40a9, comandante DAT_004d40aa, base DAT_004d40ab, la
	/// personalidad (FUN_0045d8a0 de los contadores 0x4d40b8…ba), rango DAT_004d40ac, ideología DAT_004d40ad, umbral de reparación DAT_004d3649 y nombre.</summary>
	UsuarioSala Local()
	{
		var p = f.Perfil;
		var b6 = p.Bytes6;
		var o = p.Opciones();   // FUN_004304cf: color, nación, comandante, rango e ideología del perfil a la configuración
		var (leal, caut, altr) = OpenArsenal.Logica.Diplomacia.Personalidad.Registros(p.Generosidad, p.Valentia, p.Lealtad);
		return new UsuarioSala
		{
			Id = SoloGame.IdLocal, Nombre = OpenArsenal.Logica.Puntuacion.PerfilApf.Texto(p.Jugador), Version = VersionJuego.Completa, Color = o.Color, Cara = o.Nacion,
			Marco = o.Comandante, BaseNombres = b6[3], Prioridad = o.Rango, Nivel = o.Ideologia, Altruismo = (byte)altr, Cautela = (byte)caut, Lealtad = (byte)leal,
			Umbral = Cfg[0x89],
		};
	}

	/// <summary>FUN_0044bf05 → FUN_0044d2fd(0xf): la CPU del campamento n con su registro: color +2, nación +3, comandante +4, base +5, altruismo +0x3e,
	/// cautela +0x3d, lealtad +0x3c, rango +0x49, ideología +0x4a, umbral +0x3f y nombre +0x15.</summary>
	UsuarioSala Cpu(int n)
	{
		var r = Registro(n);
		if (r == null)
			return null;
		return new UsuarioSala
		{
			Id = 0, Nombre = r.Nombre ?? "", Color = r.Color, Cara = r.Nacion, Marco = r.Comandante, BaseNombres = r.BaseNombres,
			Altruismo = r.B3c[2], Cautela = r.B3c[1], Lealtad = r.B3c[0], Prioridad = r.B48[1], Nivel = r.B48[2], Umbral = r.B3c[3],
		};
	}

	/// <summary>FUN_0044d2ce: el color del botón pasa al perfil (DAT_004d40a8), el local se da de alta otra vez con él en su monitor (comando 0xf,
	/// FUN_0044d3ed) y el perfil se guarda (FUN_0045cfe8).</summary>
	void CambiarColor(byte color)
	{
		f.Perfil.Bytes6[0] = color;
		var l = Local();
		s.AltaPorComando(l, s.MonitorLocal);
		f.GuardarPerfil();
	}

	/// <summary>FUN_0044ed7f (el botón 0x10f): el modo de partida 4 («Generated Game», DAT_004ca36c), PTR_FUN_004bc19c = FUN_0044ecc9 y la salida con
	/// fundido (FUN_0044144f) hacia el generador (FUN_0043b1d9: su pantalla 0x10c en la raíz, encima de la sala, y el ratón encendido) sobre el escenario
	/// cargado (sin él, el primero de los mapas).</summary>
	void AbrirGenerador()
	{
		if (ui.BuscarId(0x10c) != null)
			return;
		f.ModoPartida = 4;
		GD.Print("[openarsenal] solo game: hacia el generador");
		OpenArsenal.Presentacion.Widgets.Flujo.SalirConFundido(ui, f, () =>
		{
			ui.Fundido = null;
			ui.Manejador = null;
			var base_ = esc ?? Escenario.Leer(Directory.GetFiles(OpenArsenal.Godot.Datos.V2("mapas"), "*.agf").OrderBy(r => r, StringComparer.Ordinal).First());
			var gen = new OpenArsenal.Godot.Vista.GeneradorEditor(ui, new Partida(base_), DelGenerador, 4);
			var pantalla = new PantallaGenerador(ui, gen);
			raiz.Agregar(pantalla);
			ui.Manejador = () =>
			{
				if (ui.Tecla is 0x20 or 0x103)
					GD.Print($"[openarsenal] generador: la tecla {ui.Tecla:x} genera el terreno (FUN_0043b6ce)");
				pantalla.GenerarSiTecla(ui.Tecla);
			};   // PTR_FUN_004b7a78 = FUN_0043b6ce (FUN_0043b1d9)
			ui.Raton.Encender();   // FUN_00446959
			GD.Print("[openarsenal] solo game: generador");
			if (BanderasPruebas.Tiene("menu_generador"))
			{
				pantalla.GenerarYBuscar();
				pantalla.CerrarPartida();
			}
		}, null);
	}

	/// <summary>FUN_0044ecc9 (al cerrar el generador, FUN_0043b9f8): la partida generada se escribe como «savegame» (FUN_00432e95 con 1, empaquetada al
	/// cerrar) y es el mapa de la sala (DAT_004d33b8 = «savegame», FUN_0044d852); la rocola pasa a la siguiente (FUN_0046adac). Sin partida generada la
	/// sala queda como estaba.</summary>
	void DelGenerador(Partida nueva)
	{
		ui.Manejador = Cuadro;   // FUN_0043b9f8: PTR_FUN_004b7a78 = PTR_FUN_004bc19c, y FUN_0044ecc9 regresa a la sala
		if (nueva == null)
			return;
		PartidasGuardadas.Escribir("savegame", OpenArsenal.Motor.Infra.GuardarPartida.Escribir(nueva.ComoEscenario(), true));
		ElegirMapa(PartidasGuardadas.Ruta("savegame"));
		f.Rocola?.Siguiente();
		GD.Print($"[openarsenal] solo game: partida generada {nueva.Mundo.Ancho}×{nueva.Mundo.Alto} · {nueva.Edificios.Count} edificios · «{System.Text.Encoding.Latin1.GetString(nueva.Descripcion).Split('\0')[0]}»");
	}

	/// <summary>~FUN_0044edab: el selector de escenarios (FUN_004408f8) encima de la sala; su ficha elige el mapa.</summary>
	void AbrirSelector() => new SelectorJuego(f).Abrir(ui, raiz, 0, false, ElegirMapa);

	/// <summary>Al volver del selector (FUN_0044ec55 y FUN_0044c792): el escenario cargado; el minimapa con su vista previa a media resolución y el centro
	/// del HQ de cada campamento (FUN_0044c6d5: +0x48 + campamento original · 2); luego el comando 0xd de la sala (FUN_0044bf8d, FUN_0044cf18).</summary>
	void ElegirMapa(string ruta)
	{
		archivo = ruta;
		esc = Escenario.Leer(PartidasGuardadas.Bytes(ruta));
		var mundo = new Mundo(esc);
		vista = SelectorJuego.VistaPrevia(ruta);
		var mm = rack.Minimapa;
		(mm.HayVista, mm.AnchoVista, mm.AltoVista) = (vista != null, (short)(esc.Ancho / 2), (short)(esc.Alto / 2));
		mm.Vista = new FondoTextura(f.Lienzo, vista);
		foreach (var e in esc.Edificios.Where(e => e.Tipo == 10 && e.DuenoOriginal < 8))
		{
			var c = new OpenArsenal.Motor.Unidades.Edificio(10, e.X, e.Y) { Variante = e.Extra ?? 0 }.Centro(mundo);
			(mm.Posiciones[e.DuenoOriginal * 2], mm.Posiciones[e.DuenoOriginal * 2 + 1]) = ((byte)(c & 0xff), (byte)(c >> 8));
		}

		s.MapaElegido();
		GD.Print($"[openarsenal] solo game: mapa {Path.GetFileName(ruta)} · presentes {string.Join("", Enumerable.Range(0, 8).Select(i => s.Presente(i) ? 1 : 0))}");
	}

	/// <summary>START (FUN_0044e074 → comando 0x1b → FUN_0044e065): los jugadores de la sala a la partida (FUN_0044f3be).</summary>
	void Empezar()
	{
		if (archivo == null)
			return;
		var jugadores = s.Jugadores.Select(u => new JugadorDeSoloGame
		{
			Campamento = u.Monitor, Elegido = (u.Banderas & 1) != 0, Id = u.Id, Color = u.Color, Nacion = u.Cara, Comandante = u.Marco,
			BaseNombres = u.BaseNombres, Altruismo = u.Altruismo, Cautela = u.Cautela, Lealtad = u.Lealtad, Rango = u.Prioridad, Ideologia = u.Nivel,
			Umbral = u.Umbral, Nombre = u.Nombre,
		}).ToList();
		f.JugarSoloGame(archivo, jugadores, s.MonitorLocal);
	}

	/// <summary>EXIT (FUN_0044df4f → comando 0x1c → FUN_0044df60 → FUN_0044df38): la sala sale y vuelve el menú principal.</summary>
	void Salir() => OpenArsenal.Presentacion.Widgets.Flujo.Programar(ui, 0x99, 0x99, 4, () =>   // FUN_0044df38: la transición del exe; FUN_0044df23 sigue con el menú
	{
		raiz.QuitarId(0x99);
		f.Pantalla(0x00441e30)();
	});

	sealed class FondoTextura : IFondoMenu
	{
		readonly CanvasItem lienzo; readonly Texture2D imagen;
		public FondoTextura(CanvasItem l, Texture2D i) { lienzo = l; imagen = i; }
		public void Imagen(int x, int y, int ancho, int alto) { if (imagen != null) lienzo.DrawTextureRect(imagen, new Rect2(x, y, ancho, alto), false); }
		public void Fundido(int ancho, int alto, int nivel) { }   // el minimapa de la sala solo dibuja la imagen (FUN_0042096a); el fundido es del menú principal
	}
}
