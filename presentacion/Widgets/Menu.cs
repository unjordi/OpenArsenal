using OpenArsenal.Logica.Puntuacion;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>La transición entre pantallas pendiente (DAT_004ca362 id vigente, DAT_004ca360 id destino, DAT_004ca364 modo: 1 abrir en vez
/// de cerrar, 2 marcar al llegar a reposo, 4 marcar la raíz al terminar; PTR_FUN_004bc1a0 lo siguiente).</summary>
public sealed class Transicion
{
	public ushort Actual, Destino;
	public byte Modo;
	public System.Action Siguiente;
	/// <summary>La escalonada (FUN_0043f52c): DAT_004ca3a0 en la lista de temporizadores (baja con <see cref="Interfaz.Transcurrir"/>) y su
	/// recarga DAT_004ca3a4.</summary>
	public bool Temporizada;
	public uint Espera, Cada;
}

/// <summary>Lo que la salida con fundido toca fuera de la interfaz.</summary>
public interface ISalidaConFundido
{
	Sonido.Mezclador Mezclador { get; }
	/// <summary>DAT_004d4b60: el pulso del reloj.</summary>
	bool Pulso { get; }
	/// <summary>~FUN_0046adf1: detiene la rocola.</summary>
	void DetenerRocola();
}

/// <summary>Lo que las acciones del menú principal leen o cambian fuera de la interfaz.</summary>
public interface IFlujoMenu
{
	PerfilApf Perfil { get; }
	/// <summary>~FUN_00475c10 y ~FUN_00475c46: la versión no permite esa entrada (avisan ellas mismas).</summary>
	bool Bloqueado();
	bool Bloqueado2();
	/// <summary>DAT_004c835a (opciones de la partida) y DAT_004ca36c (modo de partida elegido).</summary>
	ushort OpcionesPartida { get; set; }
	byte ModoPartida { set; }
	/// <summary>La pantalla que arma la función del exe en esa dirección (direcciones de 8 dígitos: menciones).</summary>
	System.Action Pantalla(uint funcion);
	/// <summary>PTR_FUN_004bc198 / PTR_FUN_004bc19c = la función en esa dirección.</summary>
	void PonerPuntero(uint puntero, uint funcion);
	/// <summary>FUN_0047698c: DAT_004d6678 &amp;= 0xc7 (fuera del editor y sus modos) y DAT_004d6688 = 0.</summary>
	void SalirDelEditor() { }
}

/// <summary>El paso de una pantalla a otra (FUN_0043f615, FUN_0043f575, FUN_0043f648) y las acciones de los botones del menú principal.</summary>
public static class Flujo
{
	/// <summary>FUN_0043f615: programa la transición y deja su paso (FUN_0043f575) como manejador de cada cuadro (PTR_FUN_004b7a78).</summary>
	public static void Programar(Interfaz ui, ushort desde, ushort hasta, byte modo, System.Action siguiente)
	{
		ui.Transicion = new Transicion { Actual = desde, Destino = hasta, Modo = modo, Siguiente = siguiente };
		ui.Manejador = () => Paso(ui);
	}

	/// <summary>FUN_0043f52c: programa la transición escalonada: cada <paramref name="cada"/> tics (el temporizador DAT_004ca3a0, dado de alta
	/// con ese valor) el widget del id vigente se activa o se lleva a reposo sin esperarlo (FUN_0043f495).</summary>
	public static void Escalonar(Interfaz ui, ushort desde, ushort hasta, byte modo, uint cada, System.Action siguiente)
	{
		ui.Transicion = new Transicion { Actual = desde, Destino = hasta, Modo = modo, Siguiente = siguiente, Temporizada = true, Espera = cada, Cada = cada };
		ui.Manejador = () => PasoEscalonado(ui);
	}

	/// <summary>FUN_0043f495: con el temporizador en 0 lo recarga, activa (0x68, modo 1) o lleva a reposo (0x6c) el widget del id vigente y
	/// avanza el id hacia el destino; al alcanzarlo, con el modo 4 marca los hijos de la raíz, da de baja el temporizador (FUN_0047177c) y
	/// el manejador pasa a lo siguiente.</summary>
	public static void PasoEscalonado(Interfaz ui)
	{
		var t = ui.Transicion;
		if (t.Espera != 0) return;
		t.Espera = t.Cada;
		var w = ui.BuscarId(t.Actual);
		if (w != null)
		{
			if ((t.Modo & 1) == 0) w.Desactivar();
			else w.Activar();
		}
		if ((short)t.Destino < (short)t.Actual) { t.Actual--; return; }
		if ((short)t.Actual < (short)t.Destino) { t.Actual++; return; }
		if ((t.Modo & 4) != 0) (ui.Raiz as Panel)?.MarcarHijos();
		t.Temporizada = false;
		ui.Manejador = t.Siguiente;
	}

	/// <summary>FUN_0043f648: cerrar de 0x83 a 0x80 marcando la raíz y seguir con la pantalla dada.</summary>
	public static void IrA(Interfaz ui, System.Action siguiente) => Programar(ui, 0x83, 0x80, 4, siguiente);

	/// <summary>FUN_00441e30: volver al menú principal: la raíz marca a sus hijos (vslot 0x140, FUN_0047d834), sale del editor
	/// (FUN_0047698c), el reinicio global (~FUN_004084ca), el cilindro de arriba nuevo (FUN_00441e78) en la raíz y la transición 0x80 → 0x82
	/// con el modo 1 hacia ~FUN_004414b6.</summary>
	public static void VolverAlMenu(Interfaz ui, IFlujoMenu d, IMenuCilindros menu)
	{
		(ui.Raiz as Panel)?.MarcarHijos();
		d.SalirDelEditor();
		d.Pantalla(0x004084ca)();
		(ui.Raiz as Panel)?.Agregar(new TopCylinder(ui, menu));
		Programar(ui, 0x80, 0x82, 1, d.Pantalla(0x004414b6));
	}

	/// <summary>FUN_0044144f: apaga el ratón (FUN_0044696f), desvanece el sonido (FUN_0046b6cc) y funde la pantalla en color verdadero
	/// (FUN_0045abe2 → FUN_0045aa7a con aclarar = 1) con <paramref name="cadaCuadro"/>; al terminar queda esperando (FUN_0044142d) un pulso
	/// del reloj con el sonido ya callado: entonces detiene la rocola y el manejador pasa a <paramref name="siguiente"/>.</summary>
	public static Vista.Fundido SalirConFundido(Interfaz ui, ISalidaConFundido d, System.Action siguiente, System.Action cadaCuadro)
	{
		ui.Raton.Apagar();
		d.Mezclador.DesvanecerTodo();
		System.Action espera = null;
		espera = () =>
		{
			if (d.Pulso && !d.Mezclador.Sono)
			{
				d.DetenerRocola();
				ui.Manejador = siguiente;
			}
		};
		return Vista.Fundido.IniciarEnColorVerdadero(ui, espera, cadaCuadro);
	}

	/// <summary>FUN_00441473: salir del juego: la raíz desactiva a sus hijos (vslot 0x148) y sale con fundido hacia el cierre del programa
	/// (~FUN_00408489) dibujando cada cuadro con ~FUN_0047b934.</summary>
	public static Vista.Fundido SalirDelJuego(Interfaz ui, IFlujoMenu d, ISalidaConFundido s)
	{
		(ui.Raiz as Panel)?.DesactivarHijos();
		return SalirConFundido(ui, s, d.Pantalla(0x00408489), d.Pantalla(0x0047b934));
	}

	/// <summary>FUN_0043f575: el widget del id vigente se lleva a reposo (0x6c) o se activa (0x68) y se espera a que llegue (sin moverse,
	/// 0x80/0x40); en reposo con el modo 2 se marca (0x1c(1)). Luego el id avanza hacia el destino; al alcanzarlo, con el modo 4 se marcan
	/// los hijos de la raíz (0x140) y el manejador pasa a lo siguiente.</summary>
	public static void Paso(Interfaz ui)
	{
		var t = ui.Transicion;
		var w = ui.BuscarId(t.Actual);
		if (w != null)
		{
			if ((t.Modo & 1) == 0)
			{
				if ((w.Estado & 0x80) != 0) return;
				if (!w.PuedeActivarse()) { w.Desactivar(); return; }
				if ((t.Modo & 2) != 0) w.PonerEstado(1);
			}
			else
			{
				if ((w.Estado & 0x40) != 0) return;
				if (!w.PuedeDesactivarse()) { w.Activar(); return; }
			}
		}
		if ((short)t.Destino < (short)t.Actual) { t.Actual--; return; }
		if ((short)t.Destino <= (short)t.Actual)
		{
			if ((t.Modo & 4) != 0) (ui.Raiz as Panel)?.MarcarHijos();
			ui.Manejador = t.Siguiente;
			return;
		}
		t.Actual++;
	}

	/// <summary>FUN_00441e0d: la página p del cilindro de abajo (0x81): cierra sus palancas (0x6c) y pone la página.</summary>
	public static void Pagina(Interfaz ui, byte p)
	{
		if (ui.BuscarId(0x81) is BtmCylinder b) { b.Palancas.Desactivar(); b.Pagina = p; }
	}

	/// <summary>FUN_00441cb2: el modo de partida p, los punteros 0x4bc198/0x4bc19c y la pantalla ~FUN_004408f8.</summary>
	static void Partida(Interfaz ui, IFlujoMenu d, byte p)
	{
		d.ModoPartida = p;
		d.PonerPuntero(0x004bc198, 0x004084a0);
		d.PonerPuntero(0x004bc19c, 0x00441e30);
		IrA(ui, d.Pantalla(0x004408f8));
	}

	/// <summary>FUN_00441493: los créditos: la carta del documento «credits» animada (FUN_00464f01) cuyo botón 2 sigue a ~FUN_00441473 (rearma
	/// la raíz y pasa a ~FUN_00408489), sin botón 0x27.</summary>
	public static Carta Creditos(Interfaz ui, IFlujoMenu d) => Carta.Abrir(ui, "credits", d.Pantalla(0x00441473), null, true, ui.GrisOscuro);

	/// <summary>La acción del botón del menú cuya función del exe está en esa dirección (FUN_00441bd8 … FUN_00441d59), o null.</summary>
	// medido igual al exe (docs/diferenciales.tsv): FUN_00441cad
	public static System.Action Accion(Interfaz ui, IFlujoMenu d, uint f) => f switch
	{
		0x441bd8 => () => { d.PonerPuntero(0x004bc19c, 0x00441e30); IrA(ui, d.Pantalla(0x00465ff2)); },   // FUN_00441bd8
		0x441bee => () => IrA(ui, d.Pantalla(0x0041c5a2)),   // FUN_00441bee
		0x441bfa => () => IrA(ui, d.Pantalla(0x00440bbc)),   // FUN_00441bfa
		0x441c06 => () => IrA(ui, d.Pantalla(0x0044109e)),   // FUN_00441c06
		0x441c12 => () => IrA(ui, d.Pantalla(0x004603c2)),   // FUN_00441c12
		0x441c1e => () => IrA(ui, d.Pantalla(0x0044f8b8)),   // FUN_00441c1e
		0x441c98 => () => { if (!d.Bloqueado()) IrA(ui, d.Pantalla(0x00441c7e)); },   // FUN_00441c98
		0x441c2a => () => { if (!d.Bloqueado()) IrA(ui, d.Pantalla(0x0045068c)); },   // FUN_00441c2a
		0x441c3f => () => { if (!d.Bloqueado() && !d.Bloqueado2()) IrA(ui, d.Pantalla(0x00450a38)); },   // FUN_00441c3f
		0x4414aa => () => IrA(ui, d.Pantalla(0x00441493)),   // FUN_004414aa
		0x441e30 => () => VolverAlMenu(ui, d, d as IMenuCilindros),   // FUN_00441e30
		0x441cdb => () => { d.OpcionesPartida |= 0x80; Partida(ui, d, 0); },   // FUN_00441cdb
		0x441ceb => () => { if (!d.Bloqueado()) Partida(ui, d, 1); },   // FUN_00441ceb
		0x441cfd => () => { if (!d.Bloqueado() && !d.Bloqueado2()) Partida(ui, d, 2); },   // FUN_00441cfd
		0x441d18 => () => Pagina(ui, 1),   // FUN_00441d18
		0x441d21 => () => Pagina(ui, 2),   // FUN_00441d21
		0x441d2a => () => { ui.DesactivarId(0x83); Pagina(ui, 1); },   // FUN_00441d2a
		0x441d3e => () => Pagina(ui, 4),   // FUN_00441d3e
		0x441d47 => () => Pagina(ui, 5),   // FUN_00441d47
		0x441d50 => () => Pagina(ui, 6),   // FUN_00441d50
		0x441d59 => () => Ficha(ui, d),   // FUN_00441d59
		_ => null,
	};

	/// <summary>FUN_00441d59: si falta, la ficha de la carrera 0x83 (0x28a, 0x50, sale −0x10e, armada) con un SprButton 6 invisible de
	/// 0x104×0xd2 que lleva a la pantalla ~FUN_004603c2, dada de alta en la raíz; y la página 3.</summary>
	static void Ficha(Interfaz ui, IFlujoMenu d)
	{
		if (ui.BuscarId(0x83) == null)
		{
			var f = new PapersObj(ui, d.Perfil, 0x83, 0x28a, 0x50, -0x10e, 0, true);
			var a = Accion(ui, d, 0x441c12);
			f.Agregar(new SprButton(ui, 6, 0, 0, 0x104, 0xd2, b => a(), 0, 0, 0, 6, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde));
			(ui.Raiz as Panel)?.Agregar(f);
		}
		Pagina(ui, 3);
	}
}
