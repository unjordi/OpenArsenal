namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Las acciones sin pantalla del editor: el modo (DAT_004d6678, DAT_004d6688, DAT_004ca36c) y la tabla de colores.</summary>
public static class EditorEstado
{
	/// <summary>FUN_0047696f: DAT_004d6688 = 0, DAT_004ca36c = 3 y DAT_004d6678 = (DAT_004d6678 &amp; 0xcf) | 8 (editor, sin los modos 0x30).</summary>
	public static void EntrarAlEditor(ref byte modoPantalla, ref byte nombrePartida, ref byte modoPartida)
	{
		nombrePartida = 0;
		modoPartida = 3;
		modoPantalla = (byte)(modoPantalla & 0xcf | 8);
	}

	/// <summary>FUN_0043be48: escribe el color RGB en la entrada <paramref name="indice"/> de la tabla de 3 bytes por entrada.</summary>
	public static void PonerColor(byte[] tabla, int baseTabla, byte indice, byte r, byte g, byte b)
	{
		int p = baseTabla + indice * 3;
		tabla[p] = r; tabla[p + 1] = g; tabla[p + 2] = b;
	}

	/// <summary>FUN_0047aecd: centra la vista en la celda ((DAT_004ca1b8 / 2) − DAT_004ca48e, (DAT_004c9834 / 2) − DAT_004ca48c) (~FUN_0047aeaf).</summary>
	public static void CentrarEnElMapa(Camara c, int ancho, int alto, short desvioX, short desvioY)
	{
		short x = (short)((short)(ancho / 2) - desvioX);
		short y = (short)((short)(alto / 2) - desvioY);
		c.Centrar((short)(x * 0x18), (short)(y * 0x18));
	}
}

/// <summary>Las brochas de terreno del editor (FUN_00474856 sube, FUN_0047489a baja): según las teclas modificadoras (DAT_004c93f8) eligen la
/// propagación de bandas de <c>Logica.Terreno.Alisado</c> de la celda bajo el ratón.</summary>
public static class BrochaTerreno
{
	/// <summary>Con 0xc (control) la propagación de una celda; sin control y con 0x30 (alt) la ancha; sin ninguno no hace nada. Devuelve si pintó
	/// (DAT_004d6686 = 1).</summary>
	public static bool Pintar(uint banderas, short x, short y, System.Action<int, int> una, System.Action<int, int> ancha)
	{
		if ((banderas & 0xc) != 0) una(x, y);
		else if ((banderas & 0x30) != 0) ancha(x, y);
		else return false;
		return true;
	}
}

/// <summary>Lo que las acciones de los botones del editor leen o cambian fuera de la interfaz.</summary>
public interface IAccionesEditor
{
	/// <summary>DAT_004d6678 (modos de pantalla), DAT_004c4d6c, DAT_004c835a (opciones) y el byte de Auto Player del campamento local (DAT_004c84b9 + 0x54·local).</summary>
	byte ModoPantalla { get; set; }
	byte Marca4c4d6c { set; }
	ushort OpcionesPartida { get; }
	/// <summary>DAT_004c84b9 + 0x54·campamento: el byte de Auto Player de cada campamento (8) y DAT_004c835c, el local.</summary>
	byte[] AutoJugador { get; }
	byte Local { get; }
	/// <summary>DAT_004d40ac: el rango del perfil.</summary>
	byte Perfil40ac { get; }
	/// <summary>DAT_004d6688, DAT_004ca36c (modo de partida), DAT_004ca292 (el modo de pantalla de antes), PTR_FUN_004b7a78 (manejador del cuadro) y PTR_FUN_004bc19c.</summary>
	byte NombrePartida { get; set; }
	byte ModoPartida { get; set; }
	byte ModoPrevio { set; }
	uint Manejador { set; }
	uint Puntero4bc19c { set; }
	/// <summary>¿FUN_0046f6b4: la paleta actual es la del menú? (la pantalla no necesita cambiarla).</summary>
	bool PaletaDelMenu { get; }
	Raton Raton { get; }
	string Texto(ushort id);
	/// <summary>Una función del exe fuera de esta capa (direcciones de 8 dígitos: menciones), con sus argumentos.</summary>
	void Paso(uint funcion, params object[] argumentos);
}

/// <summary>Las acciones de los botones del editor que solo abren una pregunta o llaman a otras funciones.</summary>
public static class AccionesEditor
{
	/// <summary>FUN_0043be2d, FUN_00476a04 y FUN_00476a2b: una pregunta (FUN_004757a3) con su texto que, al aceptar, llama a la función dada.</summary>
	public static void PreguntarYLlamar(IAccionesEditor d, ushort texto, uint alAceptar) => d.Paso(0x004757a3, d.Texto(texto), alAceptar, 0);
	public static void BorrarMapa(IAccionesEditor d) => PreguntarYLlamar(d, 0x3fd, 0x0043bc84);
	public static void PedirCargar(IAccionesEditor d) => PreguntarYLlamar(d, 0x3ad, 0x004769f8);
	public static void PedirCargarImagen(IAccionesEditor d) => PreguntarYLlamar(d, 0x3ad, 0x00476a1f);

	/// <summary>FUN_00476a1f: carga la imagen «mapload.pcx» (FUN_0043bf8a).</summary>
	public static void CargarImagen(IAccionesEditor d) => d.Paso(0x0043bf8a, "mapload.pcx");

	/// <summary>FUN_00475bc3: con el rango del perfil menor que 9, un aviso (texto 0x39c con el nombre del rango 9, FUN_0045d8b1 y FUN_00471eea);
	/// si no, una pregunta (texto 0x3a2) que sigue a ~FUN_00475ba2 (conectar con el servidor de rangos: red 0.4).</summary>
	public static void JugarConRangos(IAccionesEditor d)
	{
		if (d.Perfil40ac < 9)
			d.Paso(0x0047583d, d.Texto(0x39c).Replace("%s", d.Texto((ushort)(0x140 + 9))), 0);
		else
			d.Paso(0x004757a3, d.Texto(0x3a2), 0x00475ba2, 0);
	}

	/// <summary>FUN_00476114: alterna el byte de Auto Player del local; puesto, marca DAT_004c4d6c y revela el mapa (FUN_00431008); si no, FUN_0044dab4 y
	/// FUN_0043108e (la niebla vuelve).</summary>
	public static void AlternarAutoJugador(IAccionesEditor d)
	{
		d.AutoJugador[d.Local] ^= 1;
		if (d.AutoJugador[d.Local] != 0) { d.Marca4c4d6c = 1; d.Paso(0x00431008); return; }
		d.Paso(0x0044dab4);
		d.Paso(0x0043108e);
	}

	/// <summary>FUN_004766cb: pasa del editor a jugar la partida: marca el panel 0xea, elige el campamento 0 (~FUN_004750d1), cambia el modo de
	/// pantalla (&amp; 0xf7 | 0x10), marca DAT_004c4d6c, pone el Auto Player del 0, rearma los nombres (FUN_0044f0e2), con Play with Ranks reparte el
	/// ejército (FUN_0044f203) y arma la pantalla (FUN_00476470, FUN_00476140, FUN_004764bf, FUN_00477879).</summary>
	public static void Jugar(IAccionesEditor d)
	{
		d.Paso(0x0047d80b, 0xea);
		d.Paso(0x004750d1, 0);
		d.ModoPantalla = (byte)(d.ModoPantalla & 0xf7 | 0x10);
		d.Marca4c4d6c = 1;
		d.AutoJugador[0] = 1;
		d.Paso(0x0044f0e2);
		if ((d.OpcionesPartida & 0x80) != 0) d.Paso(0x0044f203);
		d.Paso(0x00476470);
		d.Paso(0x00476140);
		d.Paso(0x004764bf);
		d.Paso(0x00477879);
	}

	/// <summary>FUN_00441c7e: abre el acuerdo del editor («editor agreement», FUN_00464f01), que al aceptar sigue a ~FUN_00441c5d.</summary>
	public static void AbrirAcuerdo(IAccionesEditor d) => d.Paso(0x00464f01, "editor agreement", 0x00441c5d, 0x00441e30, 1);

	/// <summary>FUN_00441c5d: entra al modo del editor (FUN_0047696f), deja PTR_FUN_004bc19c en ~FUN_00408709 y sale con fundido hacia ~FUN_0043b1d9.</summary>
	public static void AceptarAcuerdo(IAccionesEditor d)
	{
		byte m = d.ModoPantalla, n = d.NombrePartida, p = d.ModoPartida;
		EditorEstado.EntrarAlEditor(ref m, ref n, ref p);
		d.ModoPantalla = m; d.NombrePartida = n; d.ModoPartida = p;
		d.Puntero4bc19c = 0x00408709;
		d.Paso(0x0044144f, 0x0043b1d9, 0x0047b934);
	}

	/// <summary>FUN_0043b1d9: pasa a la pantalla del editor: con otra paleta, carga «menupal.pcx» (~FUN_0045ab72), si no deja el manejador en ~FUN_0043b6ce;
	/// guarda el modo de pantalla, entra al editor (| 8), vacía el nombre de la partida, arma el panel del generador (~FUN_0043b242), lo agrega a la raíz
	/// (~FUN_0047d7f4) y enciende el ratón.</summary>
	public static void ArrancarEditor(IAccionesEditor d)
	{
		if (d.PaletaDelMenu) d.Paso(0x0045ab72, "menupal.pcx", 0x0043b6ce, 0x0043b6ce);
		else d.Manejador = 0x0043b6ce;
		d.ModoPrevio = d.ModoPantalla;
		d.ModoPantalla |= 8;
		d.NombrePartida = 0;
		d.Paso(0x0043b242);
		d.Paso(0x0047d7f4);
		d.Raton.Encender();
	}
}

/// <summary>Lo que elegir el campamento del editor lee de las tablas del exe.</summary>
public interface IEleccionCampamento
{
	/// <summary>DAT_004c835c: el campamento que edita el editor.</summary>
	byte Local { get; set; }
	/// <summary>DAT_004c83b8 + 0x20·campamento: el nombre de su ciudad (el campo la edita en su sitio).</summary>
	byte[] Ciudad(int campamento);
	/// <summary>DAT_004c8501 + 0x54·campamento (el byte +0x49 del campamento).</summary>
	byte Byte49(int campamento);
	/// <summary>DAT_004c83d4 + 0x20·campamento: la celda de su base (x, y); (0xff, 0xff) = ninguna.</summary>
	(byte X, byte Y) Posicion(int campamento);
}

/// <summary>Elegir el campamento que edita el editor (el contador 0xeb y los paneles laterales).</summary>
public static class EleccionCampamento
{
	/// <summary>FUN_004750d1: lo elige como local; el campo de la ciudad (0x14) edita su nombre, el contador 0x6a toma su byte +0x49, los paneles de
	/// recursos pasan a leerlo (<see cref="Enlazar"/>), la vista va a su base si la tiene y el contador 0xeb toma el número, salvo que él mismo sea
	/// el widget que tiene capturado el ratón.</summary>
	public static void Elegir(Interfaz ui, IEleccionCampamento d, byte campamento)
	{
		d.Local = campamento;
		if (ui.BuscarId(0x14) is InputBox ib) ib.Buffer = d.Ciudad(campamento);
		if (ui.BuscarId(0x6a) is CountBox c) c.Valor = d.Byte49(campamento);
		Enlazar(ui, campamento);
		var (x, y) = d.Posicion(campamento);
		if (x != 0xff || y != 0xff) ui.CentrarVista?.Invoke(x, y);
		if (ui.Capturado == null || ui.Capturado.Id != 0xeb)
			if (ui.BuscarId(0xeb) is CountBox e) e.Valor = campamento;
	}

	/// <summary>FUN_0047502b: los tres paneles de recursos (0xcb finanzas, 0xcc combustible, 0xcd metal) leen los registros de ese campamento.</summary>
	public static void Enlazar(Interfaz ui, byte campamento)
	{
		foreach (ushort id in new ushort[] { 0xcb, 0xcc, 0xcd })
			if (ui.BuscarId(id) is SupplyPanel s) s.Campamento = campamento;
	}
}

/// <summary>Lo que la celda de colocación del editor lee de la vista y del prototipo en mano.</summary>
public interface IColocacionEditor
{
	Raton Raton { get; }
	/// <summary>DAT_004d6708, DAT_004d6704, DAT_004d66c8 y DAT_004d66c4: el rectángulo de la vista (inclusivo).</summary>
	(short X0, short Y0, short X1, short Y1) Vista { get; }
	/// <summary>~FUN_00458d4a: crea la huella (PutBuildShape) en la lista de dibujo.</summary>
	void CrearHuella();
	/// <summary>FUN_0047abd4: la celda bajo el ratón.</summary>
	(short X, short Y) CeldaRaton();
	/// <summary>Vslot 0x2c4 del prototipo en mano (DAT_004d357c): ¿se puede colocar en esa celda?</summary>
	bool PuedeColocar(short x, short y);
	/// <summary>Vslot 0xa8 del prototipo: su tipo.</summary>
	byte TipoPrototipo { get; }
}

public static class ColocacionEditor
{
	/// <summary>FUN_00458cc6: con el ratón dentro de la vista crea la huella y toma la celda bajo el ratón; si se puede colocar ahí y está el botón 8
	/// del ratón, devuelve el tipo del prototipo; en cualquier otro caso 0xff (las celdas de salida solo se escriben dentro de la vista).</summary>
	public static byte Celda(IColocacionEditor d, ref short x, ref short y)
	{
		var v = d.Vista;
		if (!d.Raton.Dentro(v.X0, v.Y0, v.X1, v.Y1)) return 0xff;
		d.CrearHuella();
		(x, y) = d.CeldaRaton();
		if (d.PuedeColocar(x, y) && (d.Raton.Palabra & 8) != 0) return d.TipoPrototipo;
		return 0xff;
	}
}
