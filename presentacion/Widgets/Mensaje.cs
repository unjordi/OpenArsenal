namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Cuadro de mensaje común del exe ("OkPanelObj", vtable 0x4b2160, constructor FUN_004752eb, 100 B): Panel centrado en la
/// pantalla, granate con bordes rojos, que toma el foco y se vuelve modal. Lleva la acción de aceptar (+0x50) y la de cancelar (+0x54),
/// un contador para mostrarse (+0x58), otro para pulsar solo (+0x5c) y el tipo (+0x60), que elige los botones de abajo: 0 «5», 1 «5»
/// y «6», 2 «7» y «8», 3 «0x184» y «6», 4 solo «6», 5 ninguno (los números son textos de la tabla).</summary>
public sealed class OkPanel : Panel
{
	public System.Action Aceptar, Cancelar; // +0x50, +0x54
	public int AlMostrar, TeclaEn;          // +0x58, +0x5c
	public byte Tipo;                       // +0x60

	/// <summary>FUN_004752eb: el cuadro de mensaje común.</summary>
	public OkPanel(Interfaz ui, ushort id, byte tipo, System.Action aceptar, System.Action cancelar, short ancho, short alto)
		: base(ui, id, (short)((ui.AnchoPantalla - ancho) / 2), (short)((ui.AltoPantalla - alto) / 2), ancho, alto, 0x50,
			ui.Granate, ui.RojoOscuro, ui.RojoClaro, 6)
	{
		Tipo = tipo; Aceptar = aceptar; Cancelar = cancelar;
		AlMostrar = 0; TeclaEn = 0;
		short ta = 5, tc = 0;
		switch (tipo)
		{
			case 1: tc = 6; break;
			case 2: ta = 7; tc = 8; break;
			case 3: ta = 0x184; tc = 6; break;
			case 4: ta = 0; tc = 6; break;
			case 5: ui.Modal = this; ui.Foco = this; return;
		}
		int tercio = ancho / 3;
		short mitad = (short)(ancho / 2);
		short y = (short)(alto - 0x20);
		ui.Modal = this; ui.Foco = this;
		if (ta == 0)
		{
			if (tc == 0) return;
			Agregar(Boton(ui, 0x27, (short)(mitad - tercio / 2), y, tercio, PulsarCancelar, (ushort)tc));
		}
		else if (tc == 0)
			Agregar(Boton(ui, 2, (short)(mitad - tercio / 2), y, tercio, PulsarAceptar, (ushort)ta));
		else
		{
			Agregar(Boton(ui, 2, (short)(mitad - tercio / 6 - tercio), y, tercio, PulsarAceptar, (ushort)ta));
			Agregar(Boton(ui, 0x27, (short)(tercio / 6 + mitad), y, tercio, PulsarCancelar, (ushort)tc));
		}
	}

	/// <summary>FUN_0047bc31 con la vtable 0x4aa190 (las mismas vslots del Button): 0x17 de alto, fuente 7, colores negro, rojo claro,
	/// rojo oscuro, rojo, blanco y verde.</summary>
	static Button Boton(Interfaz ui, ushort id, short x, short y, int ancho, System.Action<Button> accion, ushort texto) =>
		new(ui, id, x, y, (short)ancho, 0x17, accion, texto, 0x50, 0, 7, 0, false, ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Rojo, ui.Blanco, ui.Verde);

	/// <summary>FUN_004752b5: el padre del capturado acepta (0x11c).</summary>
	static void PulsarAceptar(Button b) { var c = b.Ui.Capturado; if (c?.Padre != null) c.Padre.Vslot11c(); }
	/// <summary>FUN_004752d0: el padre del capturado cancela (0x120).</summary>
	static void PulsarCancelar(Button b) { var c = b.Ui.Capturado; if (c?.Padre != null) c.Padre.Vslot120(); }

	/// <summary>vslot 0x8 (FUN_004777ec).</summary>
	public override string Nombre() { Traza(0x08); return "OkPanelObj"; }

	/// <summary>vslot 0x154 (FUN_004755bc): se oculta (0x94) y se muestra tras <paramref name="ocultar"/> cambios del parpadeo; tras
	/// <paramref name="teclaEn"/> cambios se pulsa solo.</summary>
	public void Programar(int ocultar, int teclaEn)
	{
		Traza(0x154);
		AlMostrar = ocultar; TeclaEn = teclaEn;
		if (ocultar != 0) Ocultar();
	}

	/// <summary>vslot 0x18 (FUN_00475654): mientras cuenta para mostrarse no dibuja (descuenta en cada cambio del parpadeo y al llegar
	/// a 0 se muestra, 0x98); luego como Panel y un bisel rojo hundido (FUN_0041fb39) 10 px adentro, sin la franja de los botones.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (AlMostrar != 0)
		{
			if (!Ui.TickParpadeo) return;
			if (--AlMostrar != 0) return;
			Mostrar();
		}
		DibujarFondo(p);
		DibujarHijos(p);
		Bisel(p, X0 + 10, Y0 + 10, X1 - 10, Y1 - 0x28, Ui.RojoOscuro, Ui.RojoClaro);
	}

	/// <summary>vslot 0x11c (FUN_004755d9): se marca para cerrar (0x1c con 1) y acepta.</summary>
	public override void Vslot11c() { Traza(0x11c); PonerEstado(1); Aceptar?.Invoke(); }

	/// <summary>vslot 0x120 (FUN_004755ee): salvo el tipo 0, se marca para cerrar y cancela.</summary>
	public override void Vslot120() { Traza(0x120); if (Tipo != 0) { PonerEstado(1); Cancelar?.Invoke(); } }

	/// <summary>vslot 0x128 (FUN_00475609): el contador de pulsar solo deja la tecla 0x103 al llegar a 0; 0x102 cancela, 0x103/0x104
	/// aceptan (la tecla no se consume).</summary>
	public override void Teclado()
	{
		Traza(0x128);
		if (TeclaEn != 0 && Ui.TickParpadeo && --TeclaEn == 0) Ui.Tecla = 0x103;
		if (Ui.Tecla == 0x102) Vslot120();
		else if (0x102 < Ui.Tecla && Ui.Tecla < 0x105) Vslot11c();
	}

	static TextBox Texto(Interfaz ui, byte[] texto) => new(ui, 7, 0x10, 0xd, 0x119, 0x28, texto, 7, ui.Blanco, 7);

	/// <summary>FUN_0047583d: aviso con «5» (id 0xcf); si ya hay uno, solo cambia su acción de aceptar.</summary>
	public static void Aviso(Interfaz ui, byte[] texto, System.Action aceptar)
	{
		if (ui.BuscarId(0xcf) is OkPanel ya) { ya.Aceptar = aceptar; return; }
		var q = new OkPanel(ui, 0xcf, 0, aceptar, null, 0x139, 0x61);
		(ui.Raiz as Panel)?.Agregar(q);
		q.Agregar(Texto(ui, texto));
	}

	/// <summary>FUN_004757a3: pregunta (id 0x5f, tipo 2) con su texto, que acepta o cancela; si ya hay una, no hace nada.</summary>
	public static void Pregunta(Interfaz ui, byte[] texto, System.Action aceptar, System.Action cancelar)
	{
		if (ui.BuscarId(0x5f) != null) return;
		var q = new OkPanel(ui, 0x5f, 2, aceptar, cancelar, 0x139, 0x61);
		(ui.Raiz as Panel)?.Agregar(q);
		q.Agregar(Texto(ui, texto));
	}

	/// <summary>FUN_004758c6: espera con «6» (id 0x101, tipo 4) que cancela; con <paramref name="esperar"/> corre el gestor de entrada,
	/// redibuja las capas y se marca. NOTA DEL REMAKE: el exe lee ese tercer argumento de la pila aunque sus llamadores solo pasan dos
	/// (vale lo que el llamador tenga ahí); aquí es explícito.</summary>
	public static OkPanel Espera(Interfaz ui, byte[] texto, System.Action cancelar, bool esperar)
	{
		var q = new OkPanel(ui, 0x101, 4, null, cancelar, 0x139, 0x61);
		(ui.Raiz as Panel)?.Agregar(q);
		q.Agregar(Texto(ui, texto));
		if (esperar)
		{
			ui.Gestionar();
			ui.Redibujar?.Invoke();
			q.Estado |= 1;
		}
		return q;
	}

	/// <summary>FUN_00475963: mensaje sin modal con su id (si no existe), programado (0x154) y llevado a (x, y): positivo = esa
	/// esquina, negativo = desde el borde derecho o inferior, 0 = centrado (0xac).</summary>
	public static void Mensaje(Interfaz ui, ushort id, byte[] texto, int ocultar, int teclaEn, short x, short y)
	{
		if (ui.BuscarId(id) != null) return;
		var q = new OkPanel(ui, id, 0, null, null, 0x139, 0x61);
		(ui.Raiz as Panel)?.Agregar(q);
		ui.Modal = null;
		q.Programar(ocultar, teclaEn);
		q.Agregar(Texto(ui, texto));
		if (x == 0 && y == 0) return;
		short dx = x > 0 ? (short)(x - q.X0) : x < 0 ? (short)(x - 1 + (ui.AnchoPantalla - q.X1)) : (short)0;
		short dy = y > 0 ? (short)(y - q.Y0) : y < 0 ? (short)(y - 1 + (ui.AltoPantalla - q.Y1)) : (short)0;
		q.Mover(dx, dy);
	}
}
