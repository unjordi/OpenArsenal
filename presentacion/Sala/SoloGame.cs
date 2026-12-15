using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Custom Game → Solo Game (FUN_0044f8b8): la pantalla de preparación que el exe comparte con la partida en red, corriendo en local
/// (FUN_0044f712: el local es el anfitrión, id 1 = DAT_004d342c = DAT_004d3430). Lleva la lista de jugadores (DAT_004d3340), los colores libres
/// (DAT_004d3318) y los botones de IA y de START del <see cref="VideoRack"/>. Los comandos 0xc y 0xf que el exe manda a su propia cola se atienden
/// aquí en el momento (FUN_0044d65f, FUN_0044d414).</summary>
public sealed class SoloGame
{
	public const uint IdLocal = 1;

	public readonly VideoRack Rack;
	/// <summary>DAT_004d3340: los jugadores en el orden de la lista del exe.</summary>
	public readonly List<UsuarioSala> Jugadores = new();
	/// <summary>DAT_004d3348, el cursor de la lista: −1 = el centinela del inicio, Jugadores.Count = el del fin (así nace, FUN_0040f6d2), si no el índice.</summary>
	int cursor;
	/// <summary>DAT_004d3318: el color i está libre.</summary>
	public readonly bool[] ColorLibre = new bool[8];
	/// <summary>DAT_004d3428 &amp; 8 (FUN_0044b326): hay mapa elegido.</summary>
	public bool HayMapa;
	/// <summary>DAT_004d3429: el monitor (campamento) del jugador local.</summary>
	public int MonitorLocal;
	/// <summary>Registro +0 del campamento i del mapa cargado: presente.</summary>
	public System.Func<int, bool> Presente = _ => false;
	/// <summary>La CPU del campamento i del mapa (FUN_0044bf05 → FUN_0044d2fd(0xf)): color +2, nación +3, comandante +4, base +5, altruismo +0x3e,
	/// cautela +0x3d, lealtad +0x3c, rango +0x49, ideología +0x4a, umbral +0x3f y nombre +0x15.</summary>
	public System.Func<int, UsuarioSala> CpuDelCampamento = _ => null;

	public SoloGame(VideoRack rack)
	{
		Rack = rack;
		cursor = 0;
		for (var i = 0; i < 8; i++)
			ColorLibre[i] = true;
		foreach (var b in BotonesIa())
			b.AlPulsar = x => PulsarIa(x.Texto);
	}

	IEnumerable<BotonIa> BotonesIa() => Rack.Hijos.Valores().OfType<Panel>().FirstOrDefault(p => p.Id == 0x9d) is { } p ? p.Hijos.Valores().OfType<BotonIa>() : Enumerable.Empty<BotonIa>();
	BotonIa BotonIa(int n) => BotonesIa().FirstOrDefault(b => b.Texto == n);
	Win BotonStart() => Rack.Palanca.Hijos.Valores().FirstOrDefault(w => w.Id == 0x26);

	/// <summary>FUN_0044c16e (lo que hace con la sala) y FUN_004438e5: el color pedido si está libre (si no, el primero libre o 0); el monitor pedido
	/// (&lt; 8) o, con mapa, el primero de campamento presente sin nadie (FUN_0044bce6); si no, el primero sin nadie; si no, el primero que tenga sitio
	/// antes de una CPU (FUN_0044bcfe). Entra al monitor (FUN_0044bd67); el del local fija <see cref="MonitorLocal"/>; el botón de IA de su monitor
	/// (FUN_0044c047) y los colores (FUN_0044c10d). Entra a la lista tras el cursor (FUN_004438e5).</summary>
	public UsuarioSala Alta(UsuarioSala u, int monitor)
	{
		var color = u.Color < 8 ? u.Color : 0;
		if (!ColorLibre[color])
			color = System.Array.IndexOf(ColorLibre, true) is var k && k >= 0 ? k : 0;
		if (monitor >= 8)
		{
			monitor = -1;
			if (HayMapa)
				monitor = Enumerable.Range(0, 8).FirstOrDefault(i => Presente(i) && Vacio(Rack.Monitores[i]), -1);
			if (monitor < 0)
				monitor = Enumerable.Range(0, 8).FirstOrDefault(i => Vacio(Rack.Monitores[i]), -1);
			if (monitor < 0)
				monitor = Enumerable.Range(0, 8).FirstOrDefault(i => !ConCpuOLleno(Rack.Monitores[i]), 0);
		}

		u.Monitor = (byte)monitor;
		u.Color = (byte)color;
		EntrarAlMonitor(Rack.Monitores[monitor], u);
		if (u.Id == IdLocal)
			MonitorLocal = monitor;
		BotonIaDe(monitor, u.Id);
		Colores();
		Insertar(u);
		return u;
	}

	/// <summary>FUN_004438e5: con el cursor en el fin, pasa al último; el nuevo entra tras el cursor y el cursor queda en él.</summary>
	void Insertar(UsuarioSala u)
	{
		if (cursor == Jugadores.Count)
			cursor = Jugadores.Count - 1;
		Jugadores.Insert(cursor + 1, u);
		cursor++;
	}

	/// <summary>FUN_0041c277: con la lista vacía nada; el cursor en el inicio pasa al primero y en el fin al último; sale ese nodo (el cursor queda en el
	/// siguiente) y su jugador se destruye (FUN_0044c416, <see cref="Destruir"/>).</summary>
	void QuitarActual()
	{
		if (Jugadores.Count == 0)
			return;
		if (cursor == -1)
			cursor = 0;
		else if (cursor == Jugadores.Count)
			cursor = Jugadores.Count - 1;
		var u = Jugadores[cursor];
		Jugadores.RemoveAt(cursor);
		Destruir(u);
	}

	/// <summary>FUN_0040f696: con la lista vacía no mueve el cursor; si no, lo deja en ese jugador o, si no está, en el fin.</summary>
	bool Buscar(UsuarioSala u)
	{
		if (Jugadores.Count == 0)
			return false;
		cursor = u == null ? -2 : Jugadores.IndexOf(u);
		if (cursor < 0)
			cursor = Jugadores.Count;
		return cursor < Jugadores.Count;
	}

	/// <summary>FUN_0044d27e: el cursor en el jugador con ese id o, si no hay, en el fin.</summary>
	bool BuscarId(uint id)
	{
		cursor = Jugadores.FindIndex(x => x.Id == id);
		if (cursor < 0)
			cursor = Jugadores.Count;
		return cursor < Jugadores.Count;
	}

	/// <summary>FUN_0044bce6: el monitor no tiene usuarios.</summary>
	static bool Vacio(Monitor m) => m.Usuarios.All(x => x == null);

	/// <summary>FUN_0044bcfe: de sus ranuras en orden, llega a una CPU (o las cuatro están ocupadas por humanos) antes de una vacía.</summary>
	static bool ConCpuOLleno(Monitor m)
	{
		foreach (var x in m.Usuarios)
		{
			if (x == null)
				return false;
			if (x.Id == 0)
				return true;
		}

		return true;
	}

	/// <summary>FUN_0044bd67: la primera ranura libre; a una CPU (el local es el anfitrión) le pone sus flechas de comandante (DecBtn 0xf en (4, 0x73) e
	/// IncBtn 0xe en (0x7c, 0x73), 0xd × 0xd, sprite 0x850); si no, con el monitor de CPU o lleno, o si es el local, el monitor oculta sus hijos
	/// (0x94). Luego elige (FUN_0044bd34).</summary>
	void EntrarAlMonitor(Monitor m, UsuarioSala u)
	{
		var i = System.Array.IndexOf(m.Usuarios, null);
		if (i < 0)
			return;
		m.Usuarios[i] = u;
		var ui = m.Ui;
		if (u.Id == 0)
		{
			m.Agregar(new BotonMenos(ui, 4, 0x73, 0xd, 0xd, 0x850, ui.RojoOscuro, ui.RojoClaro, ui.RojoOscuro, ui.Gris, ui.Blanco, ui.Verde));
			m.Agregar(new BotonMas(ui, 0x7c, 0x73, 0xd, 0xd, 0x850, ui.RojoOscuro, ui.RojoClaro, ui.RojoOscuro, ui.Gris, ui.Blanco, ui.Verde));
		}
		else if (ConCpuOLleno(m) || u.Id == IdLocal)
			m.Ocultar();
		m.Elegir();
	}

	/// <summary>FUN_0044c047(monitor, id): con su campamento presente, el botón de IA de ese monitor se oculta (0x94) si el id es de un humano o se
	/// muestra (0x98) si es 0.</summary>
	void BotonIaDe(int monitor, uint id)
	{
		if (!Presente(monitor) || BotonIa(monitor) is not { } b)
			return;
		if (id != 0)
			b.Ocultar();
		else
			b.Mostrar();
	}

	/// <summary>FUN_0044c10d: todos los colores libres y, por cada monitor con usuario elegido (FUN_0044bd34), su color ocupado.</summary>
	public void Colores()
	{
		for (var i = 0; i < 8; i++)
			ColorLibre[i] = true;
		foreach (var m in Rack.Monitores)
			if (m.Elegir() is { } e)
				ColorLibre[e.Color & 7] = false;
	}

	/// <summary>El destructor del jugador (FUN_0044c416) al sacarlo de la lista (FUN_0041c277): sale de su monitor (FUN_0044be94: sin la marca de
	/// elegido, ranura vacía, el monitor muestra sus hijos (0x98) y marca sus hijos para borrarlos (0x140); si queda el local, vuelve a ocultarlos);
	/// si el monitor queda sin elegido, su botón de IA como sin humano (FUN_0044c047(monitor, 0)); los colores.</summary>
	void Destruir(UsuarioSala u)
	{
		var m = Rack.Monitores[u.Monitor & 7];
		u.Banderas &= 0xfe;
		var i = System.Array.IndexOf(m.Usuarios, u);
		if (i >= 0)
			m.Usuarios[i] = null;
		m.Mostrar();
		m.MarcarHijos();
		if (m.Usuarios.Any(x => x != null && x.Id == IdLocal))
			m.Ocultar();
		if (m.Elegir() == null)
			BotonIaDe(u.Monitor, 0);
		Colores();
	}

	/// <summary>FUN_0044d61d, el botón de IA n: comando 0xc (FUN_0044d65f: la CPU elegida del monitor n sale de la lista; FUN_0044cf18) y, si el botón
	/// quedó hundido, comando 0xf con la CPU del campamento n (FUN_0044bf05 → FUN_0044d414: sale la elegida de ese monitor si está en la lista y entra
	/// la nueva en el monitor n; FUN_0044cf18).</summary>
	public void PulsarIa(int n)
	{
		QuitarCpu(n);
		if (BotonIa(n) is not { } b || (b.Estado & 0x20) == 0 || CpuDelCampamento(n) is not { } nueva)
			return;
		nueva.Id = 0;
		AltaPorComando(nueva, n);
	}

	/// <summary>FUN_0044d65f, el comando 0xc: si el elegido del monitor n es una CPU y está en la lista, sale; luego START (FUN_0044cf18).</summary>
	public void QuitarCpu(int n)
	{
		if (Rack.Monitores[n].Elegir() is { Id: 0 } cpu && Buscar(cpu))
			QuitarActual();
		RevisarStart();
	}

	/// <summary>FUN_0044d414, el comando 0xf de alta: con id 0 sale de la lista el elegido del monitor pedido (si está), y si no el jugador con ese id
	/// (FUN_0044d27e); luego el alta (FUN_0044c16e, FUN_004438e5) y START (FUN_0044cf18).</summary>
	public void AltaPorComando(UsuarioSala u, int monitor)
	{
		var hay = u.Id == 0 ? Buscar(Rack.Monitores[monitor].Elegir()) : BuscarId(u.Id);
		if (hay)
			QuitarActual();
		Alta(u, monitor);
		RevisarStart();
	}

	/// <summary>Al quedar el mapa elegido (FUN_0044c792 → el comando 0xd de la sala, FUN_0044e316 → FUN_0044bf8d): las CPU salen de la lista; cada botón de
	/// IA se levanta (0x64) y se oculta, y se muestra si su campamento está presente y su monitor sin nadie. Luego START (FUN_0044cf18).</summary>
	public void MapaElegido()
	{
		HayMapa = true;
		cursor = 0;   // del inicio: cada CPU sale (el cursor queda en el siguiente) y los demás se pasan; acaba en el fin
		while (cursor < Jugadores.Count)
			if (Jugadores[cursor].Id == 0)
				QuitarActual();
			else
				cursor++;
		for (var i = 0; i < 8; i++)
			if (BotonIa(i) is { } b)
			{
				b.Levantar();
				b.Ocultar();
				if (Presente(i) && Vacio(Rack.Monitores[i]))
					b.Mostrar();
			}

		RevisarStart();
	}

	/// <summary>FUN_0044cf18 (el local es el anfitrión): START se oculta y se muestra solo con mapa, el campamento del local presente, más de un jugador y,
	/// recorriendo la lista con su cursor, más de uno en campamento presente sin las banderas 0x3c (el recorrido acaba, con el cursor en él, si el local
	/// está en un campamento ausente o con esas banderas; si no, el cursor queda en el fin).</summary>
	public void RevisarStart()
	{
		if (BotonStart() is not { } s)
			return;
		s.Ocultar();
		if (!HayMapa || !Presente(MonitorLocal) || Jugadores.Count <= 1)
			return;
		var listos = 0;
		for (cursor = 0; cursor < Jugadores.Count; cursor++)
		{
			var u = Jugadores[cursor];
			if (!Presente(u.Monitor) || (u.Banderas & 0x3c) != 0)
			{
				if (u.Id == IdLocal)
					return;
			}
			else
				listos++;
		}

		if (listos > 1)
			s.Mostrar();
	}
}
