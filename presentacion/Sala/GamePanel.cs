using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Selector de escenario y de partida guardada ("GamePanel", vtable 0x4aac18, constructor FUN_0043f8ad): panel deslizante 0x4b
/// de pantalla completa que entra desde arriba, con la lista de fichas (ScrollPanel 0x49), el fondo (SprWin 0x84, sprite 1), las flechas
/// 0x17 y 0x18 de la lista y el botón de salir 0x27 (SprButton, texto 0xf, sprite 0x3a). <paramref name="guardar"/> = +0xbc; +0xbd y
/// +0xbe (los botones pequeños de cada ficha) salen de él y del modo de la partida (DAT_004ca36c: 0 y 2 sin +0xbd al cargar; 2 da +0xbe).
/// Las fichas: <see cref="Selector"/> con mínimo 10, completado al final, y el panel se activa (FUN_0047b798).</summary>
/// <summary>Lo que el selector abre: FUN_004016a2 (suelto y, si no está, dentro de arsenal2.adf: así abre los «*.agf» que lista del .adf),
/// FUN_00401ae4 (en arsenal2.far) y la ficha de lo último abierto (FUN_0043f661; null si su cabecera no pasa).</summary>
public interface IArchivosSelector
{
	bool AbrirSuelto(string nombre);
	bool AbrirEnFar(string nombre);
	object Entrada();
}

public sealed class GamePanel : SlidePanel
{
	public readonly ScrollPanel Lista;   // +0x60
	public readonly Selector Fichas;

	public GamePanel(Interfaz ui, bool guardar, int modo, System.Action<Button> salir = null)
		: this(ui, guardar, modo, false, false, 0, new System.Collections.Generic.List<string>(), SinArchivos.Uno, salir) { }

	sealed class SinArchivos : IArchivosSelector
	{
		public static readonly SinArchivos Uno = new();
		public bool AbrirSuelto(string nombre) => false;
		public bool AbrirEnFar(string nombre) => false;
		public object Entrada() => null;
	}

	/// <summary>Lo que lista el constructor antes de repartir las fichas: «*.map» del .far en el editor (DAT_004d6678 &amp; 8), «*.gam» del
	/// .far al guardar o en modo 1, «*.agf» del .adf en modo 0 (opción 0x23); en modos 2 y 3 al cargar, nada.</summary>
	public static (string Patron, int Opcion, string Contenedor)? QueListar(bool guardar, int modo, bool editor) =>
		editor ? ("*.map", 0x22, "arsenal2.far") : guardar || modo == 1 ? ("*.gam", 0x22, "arsenal2.far")
		: modo == 0 ? ("*.agf", 0x23, "arsenal2.adf") : null;

	/// <summary>FUN_0043f8ad con archivos. <paramref name="lista"/> es la lista de archivos (DAT_004c7b40) tal como la dejó el listado de
	/// <see cref="QueListar"/>; se consume. En modo 0 (sin editor, al cargar) entra «savegame» al frente, y al cargar con red (DAT_004d3428 &amp;
	/// 1) «netgame». El mínimo de fichas (10) sube a la cuenta de la lista, y al guardar a uno más si no la supera. Con lista no vacía: en el
	/// editor o con «*.gam», una ranura por número 1…mínimo («%u_%02u» con <paramref name="mapaEditor"/> + «.map», o «%02usaved.gam»)
	/// abierta en el .far: si abre, ficha con su entrada (y el nombre sale de la lista), si no, caja vacía; luego cada nombre que quede,
	/// abierto suelto o en el .far, entra con <see cref="Selector.AgregarEntrada"/>. Al final se completa y se activa.</summary>
	public GamePanel(Interfaz ui, bool guardar, int modo, bool editor, bool red, uint mapaEditor, System.Collections.Generic.List<string> lista,
		IArchivosSelector fs, System.Action<Button> salir = null)
		: base(ui, 0x4b, 0, 0x1e0, 0x280, 0x1e0, 0, -0x1e0, 2)
	{
		Lista = new ScrollPanel(ui, 0x49, 0xd, 0x14, 0x266, 0x1b5, 0, 0, false);
		Agregar(Lista);
		Agregar(new SprWin(ui, 0x84, 0, 0, 0x280, 0x1e0, 1));
		Agregar(new ScrollBtn(ui, Lista, 0x17, 0xe5, 0xdb, 0x23, 0x28, 4));
		Agregar(new ScrollBtn(ui, Lista, 0x18, 0x178, 0xdb, 0x23, 0x28, 0x110));
		Agregar(new SprButton(ui, 0x27, 0x21b, 0x1c3, 0x44, 0x10, salir, 0xf, 0, 0x3a, 6, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro,
			ui.Blanco, ui.Verde));
		Fichas = new Selector(ui, Lista)
		{
			Minimo = 10, Guardar = guardar, Boton69 = guardar || (modo != 0 && modo != 2), Boton6a = !guardar && modo == 2,
		};
		string ext = null;
		if (editor)
			ext = ".map";
		else if (guardar || modo == 1)
			ext = ".gam";
		else if (modo == 0)
			lista.Insert(0, "savegame");
		if (!guardar && red)
			lista.Insert(0, "netgame");
		if ((uint)Fichas.Minimo < (uint)lista.Count)
			Fichas.Minimo = (short)lista.Count;
		if (guardar && (uint)lista.Count >= (uint)Fichas.Minimo)
			Fichas.Minimo = (short)(lista.Count + 1);
		if (lista.Count != 0)
		{
			if (ext != null)
				for (short n = 1; n <= Fichas.Minimo; n++)
				{
					var nombre = (editor ? $"{mapaEditor}_{(ushort)n:00}" : $"{(ushort)n:00}saved") + ext;   // FUN_0043f768
					if (!fs.AbrirEnFar(nombre))
						Fichas.AgregarCaja(null);
					else
					{
						Fichas.AgregarCaja(fs.Entrada());
						var i = lista.IndexOf(nombre);   // FUN_00403111 (strcmp) y FUN_0040f723
						if (i >= 0)
							lista.RemoveAt(i);
					}
				}

			while (lista.Count != 0)
			{
				if (fs.AbrirSuelto(lista[0]) || fs.AbrirEnFar(lista[0]))
					Fichas.AgregarEntrada(fs.Entrada());
				lista.RemoveAt(0);
			}
		}

		Fichas.Completar();
		ActivarWin();
	}

	public override string Nombre() { Traza(0x08); return "GamePanelObj"; }

	/// <summary>FUN_004408f8: abre el selector para cargar y lo da de alta en la raíz (FUN_0047d7f4); en modo 2 (partida en red) agrega
	/// también el botón 0xf6 de «jugar con rangos» (300 × 0x14 en x = ancho de pantalla − 300, texto 0x296, estilo 2, fuente 7, hundido
	/// con rangos; su aviso a la red, ~FUN_004408be, es de la 0.4).</summary>
	/// <remarks><paramref name="alVolver"/> = PTR_FUN_004bc19c, lo que sigue al botón de salir (<see cref="Salir"/>).</remarks>
	public static GamePanel AbrirParaCargar(Interfaz ui, Panel raiz, int modo, bool rangos, short anchoPantalla, bool editor = false,
		bool red = false, uint mapaEditor = 0, System.Collections.Generic.List<string> lista = null, IArchivosSelector fs = null,
		System.Action alVolver = null)
	{
		var g = new GamePanel(ui, false, modo, editor, red, mapaEditor, lista ?? new(), fs ?? SinArchivos.Uno, AlSalir(ui, raiz, alVolver));
		raiz.Agregar(g);
		if (modo == 2)
			raiz.Agregar(new BotonRangos(ui, (short)(anchoPantalla - 300), rangos));
		return g;
	}

	/// <summary>FUN_00440a5d: abre el selector para guardar y lo da de alta en la raíz.</summary>
	public static GamePanel AbrirParaGuardar(Interfaz ui, Panel raiz, int modo, bool editor = false, uint mapaEditor = 0,
		System.Collections.Generic.List<string> lista = null, IArchivosSelector fs = null, System.Action alVolver = null)
	{
		var g = new GamePanel(ui, true, modo, editor, false, mapaEditor, lista ?? new(), fs ?? SinArchivos.Uno, AlSalir(ui, raiz, alVolver));
		raiz.Agregar(g);
		return g;
	}

	static System.Action<Button> AlSalir(Interfaz ui, Panel raiz, System.Action alVolver) => alVolver == null ? null : _ => Salir(ui, raiz, alVolver);

	/// <summary>FUN_004407be (el botón de salir 0x27): la transición 0x4b → 0x4b en modo 0 (el panel se va) hacia FUN_004407a0: la raíz da
	/// de baja el botón de rangos 0xf6 y el selector 0x4b (FUN_0047d80b) y el manejador del cuadro pasa a PTR_FUN_004bc19c. FUN_0044083c es el manejador de
	/// cuadro del selector (PTR_FUN_004b7a78): con DAT_004bb36c = 0x102 (el botón de salir) programa esta misma transición; aquí la programa el botón al pulsarse.</summary>
	public static void Salir(Interfaz ui, Panel raiz, System.Action alVolver) => Flujo.Programar(ui, 0x4b, 0x4b, 0, () =>
	{
		raiz.QuitarId(0xf6);
		raiz.QuitarId(0x4b);
		ui.Manejador = alVolver;
	});
}

/// <summary>El botón 0xf6 de «jugar con rangos» (vtable 0x4aaed0): un ButtonObj (300 × 0x14 en (x, 0), texto 0x296, estilo 2, fuente 7,
/// hundido con rangos) con su propio dibujo y la alineación en +0x48 (0xe).</summary>
public sealed class BotonRangos : Button
{
	public byte Alineacion = 0xe;   // +0x48

	public BotonRangos(Interfaz ui, short x, bool rangos)
		: base(ui, 0xf6, x, 0, 300, 0x14, null, 0x296, 2, 0, 7, 0, rangos, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde) { }

	/// <summary>vslot 0x18 (FUN_004409c0): sin fondo; su texto seguido de «: ON» en verde si está hundido o de «: OFF» en rojo
	/// (DAT_004d3fc8), con contorno (FUN_0041dd47) a media altura y, según la alineación &amp; 3, en el centro (3), a la izquierda (1) o a
	/// la derecha.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		var on = (Estado & 0x20) != 0;
		var x = (Alineacion & 3) == 3 ? (X1 + 1 + X0) / 2 : (Alineacion & 3) == 1 ? X0 : X1;
		p.TextoBoton(x, (Y1 + 1 + Y0) / 2, Ui.Texto(Texto) + (on ? ": ON" : ": OFF"), on ? Ui.Verde : Ui.Rojo, Alineacion, Fuente);
	}
}
