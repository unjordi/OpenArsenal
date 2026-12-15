namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que el panel principal del generador de mapas lee de las opciones y cómo llama a sus acciones.</summary>
public interface IDatosGenerador
{
	/// <summary>DAT_004ca290 y DAT_004ca291: las dos casillas (0 y 1).</summary>
	byte Casilla290 { get; set; }
	byte Casilla291 { get; set; }
	/// <summary>DAT_004ca36c (4 = el modo con el contador 0x111), DAT_004ca11d y DAT_004bbe70.</summary>
	byte Modo { get; }
	byte Valor11d { get; set; }
	byte Valor4bbe70 { get; set; }
	/// <summary>DAT_004ca1b8 × DAT_004c9834 (ancho y alto del mapa) y DAT_004ca110.</summary>
	int AnchoMapa { get; }
	int AltoMapa { get; }
	int D110 { get; }
	/// <summary>Una función del generador o de la pantalla que está fuera de la interfaz (direcciones de 8 dígitos: menciones), con sus argumentos.</summary>
	void Paso(uint funcion, params object[] argumentos);
	/// <summary>DAT_004ca1e4, DAT_004ca1e8, DAT_004ca1ee, DAT_004bbed1, DAT_004bbed4, DAT_004bbe68, DAT_004bbed3 y DAT_004ca1e0.</summary>
	int E4 { get; }
	int E8 { get; }
	ushort Ee { get; }
	byte D1 { get; }
	byte D4 { get; }
	byte B68 { get; }
	byte D3 { get; }
	int E0 { get; }
	/// <summary>~FUN_0043ac63: las opciones al azar (<c>AzarDeOpciones</c>).</summary>
	void OpcionesAlAzar();
	IDatosVistaTerreno Terreno { get; }
	/// <summary>La función del exe en esa dirección (direcciones de 8 dígitos: menciones).</summary>
	System.Action<Button> Accion(uint funcion);
	System.Action<int> AlCambiar(uint funcion);
}

/// <summary>Lo que la ventana de opciones del editor lee de los globales y cómo llama a sus acciones.</summary>
public interface IDatosOpcionesEditor
{
	/// <summary>DAT_004ca11d.</summary>
	byte Valor11d { get; }
	/// <summary>DAT_004c4ef8 + especie (0–2): probabilidad de que una planta siembre otra.</summary>
	byte ProbSiembra(int especie);
	/// <summary>DAT_004bc12c + i (0–3): las densidades de rocas y piedras.</summary>
	byte Densidad(int i);
	/// <summary>DAT_004d6678 &gt;&gt; 6 &amp; 1.</summary>
	bool Bit6 { get; }
	System.Action<Button> Accion(uint funcion);
	System.Action<int> AlCambiar(uint funcion);
}

/// <summary>El panel principal del generador de mapas ("PanelObj" de vtable 0x4aa54c, FUN_0043b242; base FUN_0043b670): 640×480 centrado, con las
/// dos casillas de la derecha, los contadores de las opciones, la vista previa en 3D (id 0x6d) y la ventana de eco (id 0xf5).</summary>
public sealed class PantallaGenerador : Panel
{
	readonly IDatosGenerador d;

	/// <summary>FUN_0043b242: pide las opciones al azar (FUN_0043ac63) y arma los widgets en su orden.</summary>
	public PantallaGenerador(Interfaz ui, IDatosGenerador datos)
		: base(ui, 0x10c, (short)((ui.AnchoPantalla - 0x280) / 2), (short)((ui.AltoPantalla - 0x1e0) / 2), 0x280, 0x1e0, 0x50, ui.Granate, ui.RojoOscuro, ui.RojoClaro, 6)
	{
		d = datos;
		d.OpcionesAlAzar();
		Agregar(Casilla(0x113, 0x14, 0x3ea, 0x0043b1bf, d.Casilla291));
		Agregar(Casilla(0x112, 0x10e, 0x3e9, 0x0043ab52, d.Casilla290));
		var c7 = Contador(0xc7, 0x12c, 0x50, d.E4, 0x20, 0x60, 0x100, 0x3a, 0, 0x0043aa1d);
		Agregar(c7);
		if (d.Casilla290 != 0) c7.Estado |= 0x10;
		var c8 = Contador(0xc8, 0x14a, 0x50, d.E8, 0x20, 0x60, 0x100, 0x3b, 0, 0x0043aa28);
		Agregar(c8);
		if (d.Casilla290 != 0) c8.Estado |= 0x10;
		Agregar(Contador(0xed, 0x168, 100, d.Valor11d, 1, 0, 2, 0x2fd, 0x3de, 0x0043ab31));
		ArmarContadores();
		if (d.Modo == 4)
			Agregar(Contador(0x111, 0x186, 100, d.Valor4bbe70, 1, 1, 5, 0x3dd, 0x3e0, 0x0043aa6f));
		Agregar(new VistaTerreno(ui, d.Terreno));
		Agregar(new VentanaEco(ui, 0xf5, 0x14, 0x14, 400, 400, 0x19, 6, ui.Blanco, 9));
	}

	CheckBtn Casilla(ushort id, short y, ushort texto, uint accion, byte hundida) =>
		new(Ui, id, 0x26c, y, 0xc, 0xc, d.Accion(accion), texto, 0x52, 0, 6, 0, hundida != 0, Ui.Negro, Ui.RojoClaro, Ui.RojoOscuro, Ui.Negro, Ui.Blanco, Ui.Rojo);

	CountBox Contador(ushort id, short y, short ancho, int valor, int paso, int minimo, int maximo, ushort rotulo, ushort baseTextos, uint accion) =>
		CountBox.Rojo(Ui, id, 0x212, y, ancho, 0x14, valor, paso, minimo, maximo, rotulo, baseTextos, d.AlCambiar(accion), 0x50, 6);

	Button Rojo(ushort id, short x, short y, uint accion, ushort texto) =>
		new(Ui, id, x, y, 200, 0x14, d.Accion(accion), texto, 0x50, 0, 7, 0, false, Ui.Negro, Ui.RojoClaro, Ui.RojoOscuro, Ui.Rojo, Ui.Blanco, Ui.Verde);

	/// <summary>FUN_0043adb3: marca los diez widgets de los contadores y botones del panel y, si la casilla 0x113 está puesta, los arma de nuevo
	/// (contadores 0xe1, 0x6e, 0xe2, 0xe4, 0xe5, 0xe3 y el botón 0x116); luego el botón 0x110: «Generar» (FUN_0043bb4a, con el modo 4 y sin la casilla)
	/// o el del otro modo (FUN_0043b72b).</summary>
	public void ArmarContadores()
	{
		foreach (ushort id in new ushort[] { 0xe1, 0x6e, 0xe2, 0xe4, 0xe5, 0xe3, 0x110, 0x114, 0x116, 0xdc })
			Ui.MarcarId(id);
		if (d.Casilla291 != 0)
		{
			Agregar(Contador(0xe1, 0x32, 0x50, d.Ee, 1, 0x32, 0x3c, 0x3c, 0, 0x0043aa33));
			Agregar(Contador(0x6e, 0x50, 0x50, d.D1, 1, 5, 0xf, 0x3d, 0, 0x0043aa3d));
			Agregar(Contador(0xe2, 0x6e, 0x50, d.D4, 1, 1, 4, 0x2fc, 0, 0x0043aa65));
			Agregar(Contador(0xe4, 0x8c, 0x50, d.B68, 1, 3, 5, 0x42, 0, 0x0043aa51));
			Agregar(Contador(0xe5, 0xaa, 0x50, d.D3, 4, 4, 0x10, 0x41, 0, 0x0043aa47));
			Agregar(Contador(0xe3, 200, 0x50, d.E0, 1, 0, 99999, 0x43, 0, 0x0043aa5b));
			Agregar(Rojo(0x116, 0x1ae, 0x1b8, 0x0043ac63, 0x39f));
		}
		if (d.Casilla291 == 0 && d.Modo == 4)
			Agregar(Rojo(0x110, 0xdc, 0x1b8, 0x0043bb4a, 999));
		else
			Agregar(Rojo(0x110, 0xdc, 0x1b8, 0x0043b72b, 0x3a0));
	}

	/// <summary>FUN_0043ab52: alterna la casilla 0x112 y oculta (estado 0x10) o muestra los contadores 0xc7 y 0xc8.</summary>
	public void AlternarCasilla290()
	{
		d.Casilla290 ^= 1;
		Ajustar(0xc7);
		Ajustar(0xc8);
	}

	void Ajustar(ushort id)
	{
		var w = Ui.BuscarId(id);
		if (w == null) return;
		if (d.Casilla290 == 0) w.Estado &= 0xffef; else w.Estado |= 0x10;
	}

	/// <summary>FUN_0043b1bf: alterna la casilla 0x113 y rearma los contadores (FUN_0043adb3 sobre el panel 0x10c).</summary>
	public void AlternarCasilla291()
	{
		d.Casilla291 ^= 1;
		if (Ui.BuscarId(0x10c) is PantallaGenerador p) p.ArmarContadores();
	}

	// ---- los pasos de los botones ----

	void RatonApagado() => d.Paso(0x0044696f);
	void RatonEncendido() => d.Paso(0x00446959);

	/// <summary>FUN_004348b5: una línea (o vaciar, con null) en la ventana de eco 0xf5.</summary>
	void Eco(string texto)
	{
		d.Paso(0x004348b5, texto, 0xf5);
		if (Ui.BuscarId(0xf5) is VentanaEco e) e.Anadir(texto);
	}

	/// <summary>FUN_0043b6ce (el manejador del cuadro mientras está la pantalla: PTR_FUN_004b7a78 desde FUN_0043b1d9): con la tecla del cuadro (DAT_004bb36c) en
	/// 0x20 (espacio) o 0x103 (Enter) genera el terreno (FUN_0043b72b); con otra, nada.</summary>
	public void GenerarSiTecla(int tecla)
	{
		if (tecla == 0x20 || tecla == 0x103)
			GenerarTerreno();
	}

	/// <summary>FUN_0043b72b: genera el terreno: vacía el eco, marca los botones 0x114 y 0x115, pide las opciones al azar (sin la casilla 0x113), el
	/// relieve (FUN_0043b6e7, FUN_0043aba1), los caminantes (la parte de ellos con el tipo 2 y el resto con el 1, de una cantidad que sale del ancho,
	/// el alto y las opciones) y su avance (FUN_00434c48); y arma el botón 0x115 (modo 3) o el 0x114 (con la casilla).</summary>
	public void GenerarTerreno()   // FUN_0043b6ce lo dispara con DAT_004bb36c = 0x20 o 0x103; aquí, el botón 0x110
	{
		RatonApagado();
		Ui.MarcarId(0x115);
		Ui.MarcarId(0x114);
		Eco(null);
		if (d.Casilla291 == 0) d.OpcionesAlAzar();
		d.Paso(0x0043b6e7, d.E0, d.E4, d.E8, (int)d.Ee, (int)d.D4);
		d.Paso(0x00488b7b, d.D110);
		d.Paso(0x0043aba1);
		int total = d.D3 * d.AltoMapa * d.AnchoMapa / 1000;
		int hechos = 0;
		int primeros = d.Ee * total / 100;
		while (hechos < primeros) { d.Paso(0x00434bd1, 0, 2); hechos++; }
		if (hechos < total)
			for (int resto = total - hechos; resto != 0; resto--) d.Paso(0x00434bd1, 0, 1);
		d.Paso(0x00434c48, 0, -1);
		if (Ui.BuscarId(0x10c) is Panel p)
		{
			if (d.Modo == 3) p.Agregar(Rojo(0x115, 10, 0x1b8, 0x0043ba1d, 0x3a1));
			else if (d.Casilla291 != 0) p.Agregar(Rojo(0x114, 0xdc, 0x186, 0x0043ba7e, 0x3d9));
		}
		RatonEncendido();
	}

	/// <summary>FUN_0043ba7e: busca los campamentos (FUN_0043b924, FUN_004393f4), el botón 0x114 pasa a «0x3db» con FUN_0043ba52 y se arma el 0x115.</summary>
	public void BuscarCampamentos()
	{
		RatonApagado();
		Eco(null);
		d.Paso(0x0043b924, 1);
		d.Paso(0x004393f4);
		if (Ui.BuscarId(0x114) is Button b) { b.AlPulsar = d.Accion(0x0043ba52); b.Texto = 0x3db; }
		if (Ui.BuscarId(0x10c) is Panel p) p.Agregar(Rojo(0x115, 10, 0x1b8, 0x0043bb54, 0x395));
		RatonEncendido();
	}

	/// <summary>FUN_0043bb4a: genera el terreno y busca los campamentos.</summary>
	public void GenerarYBuscar()
	{
		GenerarTerreno();
		BuscarCampamentos();
	}

	/// <summary>FUN_0043bb54: cierra la partida generada: nombre «Generated Game», autor vacío, optimiza los campamentos, la hace (FUN_004347d6,
	/// FUN_00434567, FUN_0041ee4f) y sale con fundido hacia FUN_0043b9f8.</summary>
	public void CerrarPartida()
	{
		d.Paso(0x00487b90, 0x4ca15d, "Generated Game");
		d.Paso(0x00487b90, 0x4ca17b, AutorOfuscado);
		RatonApagado();
		Eco("optimize camps");
		d.Paso(0x0043a722);
		Eco("make game");
		d.Paso(0x004347d6);
		d.Paso(0x00434567);
		d.Paso(0x0041ee4f);
		Eco(TextoFinal);
		RatonEncendido();
		d.Paso(0x0045abe2, 0x0043b9f8, 0x0047b934);
	}

	const string TextoFinal = "done"; // DAT_004bc060
	/// <summary>DAT_004bb9e4: el autor de las partidas generadas, ofuscado (cada byte + 'c').</summary>
	static readonly string AutorOfuscado = System.Text.Encoding.Latin1.GetString(new byte[] { 183, 196, 198, 215, 204, 198, 196, 207, 131, 182, 210, 201, 215 });

	/// <summary>FUN_0043ab31: cambia DAT_004ca11d, repinta la vista 3D con los colores de la región y reasigna los nombres de las ciudades (FUN_004114b4).</summary>
	public void CambiarRegion(byte valor)
	{
		d.Valor11d = valor;
		if (Ui.BuscarId(0x6d) is VistaTerreno t) t.Tema(valor);
		d.Paso(0x004114b4);
	}

	/// <summary>FUN_0043aa6f: cambia DAT_004bbe70 y, si falta el botón 0x114 pero está el 0x115, arma el 0x114 (FUN_0043ba52).</summary>
	public void CambiarOpcion4(byte valor)
	{
		d.Valor4bbe70 = valor;
		if (Ui.BuscarId(0x114) == null && Ui.BuscarId(0x115) != null && Ui.BuscarId(0x10c) is Panel p)
			p.Agregar(Rojo(0x114, 0xdc, 0x186, 0x0043ba52, 0x3db));
	}

	/// <summary>FUN_0043bc84: marca el widget 0x5f y, si no hay ya una ventana 0x11c, la agrega a la raíz: un panel (0x96, 0x1c7, 0xb4 × 0x118) con el botón X, la ventana de eco
	/// (0xf5), el contador 0x111 y el botón 0x11d que llama a FUN_0043bbcb.</summary>
	public static void AbrirVentanaTerreno(Interfaz ui, IDatosGenerador d)
	{
		ui.MarcarId(0x5f);
		if (ui.BuscarId(0x11c) != null)
			return;
		var v = new Panel(ui, 0x11c, 0x96, 0x1c7, 0xb4, 0x118, 0x50, ui.Granate, ui.RojoOscuro, ui.RojoClaro, 6);
		(ui.Raiz as Panel).Agregar(v);
		v.Agregar(new BotonCerrar(ui, v, 0xf, 0xf));
		v.Agregar(new VentanaEco(ui, 0xf5, 10, 0xf, 0x8c, 200, 0x16, 6, ui.Blanco, 9));
		v.Agregar(CountBox.Rojo(ui, 0x111, 0x46, 0xe6, 100, 0xf, d.Valor4bbe70, 1, 1, 5, 0x3dd, 0x3e0, d.AlCambiar(0x0043aa6f), 0x50, 6));
		v.Agregar(new Button(ui, 0x11d, 10, 0xfa, 0xa0, 0x14, d.Accion(0x0043bbcb), 0x3d9, 0x50, 0, 7, 0, false, ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Rojo, ui.Blanco, ui.Verde));
	}

	/// <summary>FUN_00476a94: si no hay ya una ventana 0xe8, la agrega a la raíz: un panel (0x96, 0x1c7, 0xa0 × 0x118) con el botón X, ocho contadores (región 0xed y las
	/// probabilidades y densidades 0xee…0xf4), la casilla 0xec y tres botones 0x21 (FUN_004769bc, FUN_00476a2b y FUN_00476a04).</summary>
	public static void AbrirVentanaOpciones(Interfaz ui, IDatosOpcionesEditor d)
	{
		if (ui.BuscarId(0xe8) != null)
			return;
		var v = new Panel(ui, 0xe8, 0x96, 0x1c7, 0xa0, 0x118, 0x50, ui.Granate, ui.RojoOscuro, ui.RojoClaro, 6);
		(ui.Raiz as Panel).Agregar(v);
		v.Agregar(new BotonCerrar(ui, v, 0xf, 0xf));
		v.Agregar(CountBox.Rojo(ui, 0xed, 0x32, 0x14, 100, 0xf, d.Valor11d, 1, 0, 2, 0x2fd, 0x3de, d.AlCambiar(0x004769e5), 0x50, 9));
		(ushort Id, short Y, int Valor, ushort Rotulo, uint Funcion)[] filas =
		{
			(0xee, 0x28, d.ProbSiembra(0), 0x3a7, 0x00476a46), (0xef, 0x3c, d.ProbSiembra(1), 0x3a8, 0x00476a50), (0xf0, 0x50, d.ProbSiembra(2), 0x3a9, 0x00476a5a),
			(0xf1, 100, d.Densidad(0), 0x3a3, 0x00476a64), (0xf2, 0x78, d.Densidad(1), 0x3a4, 0x00476a6e), (0xf3, 0x8c, d.Densidad(2), 0x3a5, 0x00476a78),
			(0xf4, 0xa0, d.Densidad(3), 0x3a6, 0x00476a82),
		};
		foreach (var f in filas)
			v.Agregar(CountBox.Rojo(ui, f.Id, 100, f.Y, 0x32, 0xf, f.Valor, 10, 0, 100, f.Rotulo, 0, d.AlCambiar(f.Funcion), 0x50, 6));
		v.Agregar(new CheckBtn(ui, 0xec, 100, 0xb4, 0xc, 0xc, d.Accion(0x00476a8c), 0x3aa, 0x52, 0, 6, 0, d.Bit6, ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Negro, ui.Blanco, ui.Verde));
		foreach (var (y, funcion, texto) in new (short, uint, ushort)[] { (200, 0x004769bc, 0x4e), (0xe1, 0x00476a2b, 0x3ac), (0xfa, 0x00476a04, 0x3ab) })
			v.Agregar(new Button(ui, 0x21, 10, y, 0x8c, 0x14, d.Accion(funcion), texto, 0x50, 0, 7, 0, false, ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Rojo, ui.Blanco, ui.Verde));
	}
}
