namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que la ventana de diplomacia lee o hace fuera de la interfaz.</summary>
public interface IDiplomaciaPanel
{
	/// <summary>DAT_004c835c: el campamento local.</summary>
	byte Local { get; }
	/// <summary>DAT_004d667c: la vista donde se dan de alta los paneles.</summary>
	Panel Vista { get; }
	/// <summary>Byte del registro del campamento j (0x4c84b8 + j·0x54 + o): +2 nación, +3/+4 retratos.</summary>
	byte Campamento(int j, int o);
	/// <summary>Recurso del campamento local en su registro (+0x2c finanzas, +0x30 metal, +0x34 combustible).</summary>
	uint Recurso(int o);
	/// <summary>Nombre del campamento j (+0x15) y de su jefe (0x4c83b8 + j·0x20).</summary>
	string Nombre(int j);
	string Jefe(int j);
	/// <summary>0x4c84f8 + local·0x54 + j: el local tiene contacto con j.</summary>
	bool Contacto(int j);
	/// <summary>FUN_00410f89: el campamento j quedó fuera (registro +0x4c, bit 2).</summary>
	bool Fuera(int j);
	/// <summary>~FUN_00411a22(local, j) y ~FUN_00411ad9(local, j) (Logica.Diplomacia.Panel).</summary>
	bool Enemigo(int j);
	int Disponible(int j);
	/// <summary>FUN_0046bb72(j, tono): color del campamento j.</summary>
	uint ColorCampamento(int j, int tono);
	/// <summary>~FUN_00413ac3 / ~FUN_00413b6c (Logica.Diplomacia.Asesor): el texto del asesor sobre j.</summary>
	string Consejo(uint funcion, int j);
	/// <summary>~FUN_0041609d('\0', local, a, 0xff, texto, el texto 0x193, 0): manda el mensaje al acabar la cuenta.</summary>
	void Enviar(byte a, ushort texto);
	/// <summary>La acción del exe en esa dirección (direcciones de 8 dígitos: menciones).</summary>
	System.Action Funcion(uint funcion);
}

/// <summary>Panel de un mensaje de diplomacia ("MailPanelObj", vtable 0x496a9c): SlidePanel 0x86 de 0xeb×0x12a en (ancho de
/// pantalla, 0x32) que entra 0xeb, fondo 0xa2, dado de alta en la vista (detrás de otro 0x86 si lo hay, salvo el asesor 0x254), con sus
/// campamentos (+0x60, +0x61, +0x62), su título (+0x64), su cuenta (+0x68 = 0x2ee) y su texto partido (+0x6a, desde +0x66).</summary>
public class MailPanel : SlidePanel
{
	public byte A, B, C;           // +0x60, +0x61, +0x62
	public ushort Titulo;          // +0x64
	public short YTexto;           // +0x66
	public short Cuenta = 0x2ee;   // +0x68
	public string Cuerpo = "";     // +0x6a
	protected readonly IDiplomaciaPanel Datos;

	SprButton Boton(ushort id, short x, uint funcion, ushort texto)
	{
		var f = funcion == 0x00411bcd ? (System.Action)Cerrar : Datos.Funcion(funcion);
		return new SprButton(Ui, id, x, 0xfd, 0x5a, 0x16, _ => f(), texto, 0, 0x16a2, 4, 0, false,
			Ui.Negro, Ui.Gris, Ui.Blanco, Ui.Negro, Ui.Blanco, Ui.Verde);
	}

	/// <summary>FUN_00411bcd: el padre del widget que tomó el botón se cierra (0x6c).</summary>
	void Cerrar() => Ui.Capturado?.Padre?.Desactivar();

	// FUN_00411d13: constructor de MailPanel
	public MailPanel(Interfaz ui, IDiplomaciaPanel d, byte tipo, byte a, byte b, byte c, ushort titulo, string cuerpo)
		: base(ui, 0x86, ui.AnchoPantalla, 0x32, 0xeb, 0x12a, -0xeb, 0, 0xa2)
	{
		Datos = d;
		if (titulo == 0x254 || d.Vista.Buscar(0x86) == null) d.Vista.Agregar(this);
		else d.Vista.AgregarAntes(this);
		Titulo = titulo; A = a; B = b; C = c;
		Cuenta = 0x2ee;
		switch (tipo)
		{
			case 2:
				AgregarDirecto(Boton(0xb2, 0x1c, 0x00411c4f, 0x185));
				AgregarDirecto(Boton(0xb3, 0x7a, 0x00411cbb, 0x186));
				if (titulo is 0x17e or 0x17f or 0x181) AgregarDirecto(new BotonConsejo(ui, d, true));
				break;
			case 3:
				int o = titulo switch { 0x21d => 0x2c, 0x21e => 0x34, 0x21f => 0x30, _ => 0 };
				AgregarDirecto(new Regalo(ui, d, 0x16, 0xbe, 2, o));
				AgregarDirecto(new Regalo(ui, d, 0x57, 0xbe, 5, o));
				AgregarDirecto(new Regalo(ui, d, 0x98, 0xbe, 10, o));
				AgregarDirecto(new Regalo(ui, d, 0x16, 0xdc, 0x14, o));
				AgregarDirecto(new Regalo(ui, d, 0x57, 0xdc, 0x32, o));
				AgregarDirecto(new Regalo(ui, d, 0x98, 0xdc, 100, o));
				AgregarDirecto(Boton(0xb1, 0x1c, 0x00411c4f, 0x184));
				AgregarDirecto(Boton(0xb3, 0x7a, 0x00411cbb, 0x186));
				break;
			case 4:
				AgregarDirecto(Boton(0xb1, 0x1c, 0x00411bda, 0x184));
				AgregarDirecto(Boton(3, 0x7a, 0x00411bcd, 6));
				if (titulo == 0x17d) AgregarDirecto(new BotonConsejo(ui, d, false));
				break;
			default:
				AgregarDirecto(Boton(2, 0x4a, 0x00411bcd, 5));
				break;
		}
		PonerCuerpo(cuerpo);
		ActualizarBotones();
		ActivarWin();
	}

	/// <summary>vslot 0x8 (FUN_00412254).</summary>
	public override string Nombre() { Traza(0x08); return "MailPanelObj"; }

	/// <summary>vslot 0x160 (FUN_00412618).</summary>
	public void PonerTexto(string texto) { Traza(0x160); PonerCuerpo(texto); }

	/// <summary>FUN_00412618: el texto va encima del hijo más alto (salvo el 0xb0), 5 px antes, o de y + 0xfc; se parte en 0xb6 de ancho y
	/// lo que quede de alto menos 0x34 (fuente 0xd, hasta 500) y empieza su alto más arriba.</summary>
	protected void PonerCuerpo(string texto)
	{
		YTexto = (short)(Y0 + 0xfc);
		Hijos.Cursor = Hijos.Inicio.Sig;
		for (; Hijos.Cursor != Hijos.Fin; Hijos.Cursor = Hijos.Cursor.Sig)
		{
			var h = Hijos.Cursor.Valor;
			if (h.Id != 0xb0 && h.Y0 < YTexto) YTexto = (short)(h.Y0 - 5);
		}
		short w = 0xb6, alto = (short)(YTexto - Y0 - 0x34);
		if (Ui.Fuentes != null)
		{
			var buf = new byte[501];
			Ui.Fuentes.Cortar(System.Text.Encoding.Latin1.GetBytes(texto + "\0"), buf, ref w, ref alto, 0xd, 500);
			Cuerpo = System.Text.Encoding.Latin1.GetString(buf, 0, System.Array.IndexOf(buf, (byte)0));
		}
		else Cuerpo = texto;
		YTexto = (short)(YTexto - alto);
	}

	/// <summary>vslot 0x15c (FUN_00412528).</summary>
	public void ActualizarBotones15c() { Traza(0x15c); ActualizarBotones(); }
	public override void Vslot15c(int arg) => ActualizarBotones15c();

	/// <summary>FUN_00412528: oculta el botón 0xb1 y lo muestra (con el 0xb0) cuando el mensaje está completo: campamento elegido (+0x61
	/// ≤ 7), con 0x181 también el segundo (+0x62), con 0x182 algo que ofrecer (~FUN_00411ad9, y su cuenta en el texto), nunca con
	/// 0x21c, y con 0x21d–0x21f a otro campamento, una cantidad elegida.</summary>
	protected void ActualizarBotones()
	{
		if (!Buscar(0xb1, out var b1)) return;
		b1.Ocultar();
		if (B > 7) return;
		switch (Titulo)
		{
			case 0x181:
				if (C > 7) return;
				break;
			case 0x182:
				int n = (short)Datos.Disponible(B);
				PonerTexto($"{n} {Ui.Texto(0x1d7)}");
				if (n == 0) return;
				break;
			case 0x21c:
				return;
			default:
				if (Titulo >= 0x21d && Titulo <= 0x21f && A != Datos.Local && C == 0xff) return;
				break;
		}
		b1.Mostrar();
		if (Buscar(0xb0, out var b0)) b0.Mostrar();
	}

	/// <summary>vslot 0x154 (FUN_004126a2): se desliza y, con animación, descuenta la cuenta; al acabarla, con el botón 0xb3 manda el
	/// mensaje (~FUN_0041609d) y se cierra.</summary>
	public override void Deslizar()
	{
		Traza(0x154);
		DeslizarSlide();
		if (!Ui.Animar || Cuenta < 0) return;
		if (Cuenta-- != 0) return;
		if (Buscar(0xb3) != null) Datos.Enviar(A, Titulo);
		Desactivar();
	}

	/// <summary>vslot 0x18 (FUN_0041270c): se desliza (0x154), los retratos del campamento +0x60 (cara +3 en su color, fondo +4), su
	/// fondo, el título con sombra, el texto con contorno y la cuenta (si es de 10 o menos en pasos de 25) en rojo; luego como Panel.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Deslizar();
		short x = (short)(X0 + 0x77), y = (short)(Y0 + 0xa3);
		p.SpritePaquete(1, Datos.Campamento(A, 3), x, y, A);
		p.SpritePaquete(1, 8 + Datos.Campamento(A, 4), x, y, 6);
		p.Sprite(SpriteFondo, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
		p.TextoSombra((short)(X0 + 0x75), (short)(Y0 + 0x12), Ui.Texto(Titulo), Ui.Blanco, 0xf, 6, Ui.Negro);
		p.TextoBoton((short)(X0 + 0x1c), YTexto, Cuerpo, Ui.Blanco, 5, 0xd);
		if (Cuenta >= 0 && (ushort)Cuenta / 0x19 <= 10)
			p.TextoBoton((short)(X0 + 0x1c), (short)(Y0 + 0x12), $"{(ushort)Cuenta / 0x19}", Ui.Rojo, 0xd, 6);
		DibujarFondo(p);
		DibujarHijos(p);
	}

	/// <summary>vslots 0x78 y 0x7c (FUN_00441f7e): el sonido 4 en su centro.</summary>
	public override void AlActivar() { Traza(0x78); Ui.Sonar(4, (short)CentroX()); }
	public override void AlDesactivar() { Traza(0x7c); Ui.Sonar(4, (short)CentroX()); }
	/// <summary>vslot 0x84 (FUN_00460c6f): al llegar al reposo se marca para cerrar.</summary>
	public override void AlLlegarReposo() { Traza(0x84); Estado |= 1; }
}

/// <summary>Compositor de una acción de diplomacia ("DealPanelObj", vtable 0x496f9c, FUN_0041285b): el panel de tipo 4 del local con id
/// 0x87 (cierra el anterior) y una bandera por cada campamento con contacto que pase el filtro del botón; 0x181 añade la fila de enemigos
/// a atacar y 0x21c los tres recursos para regalar.</summary>
public sealed class DealPanel : MailPanel
{
	public DealPanel(Interfaz ui, IDiplomaciaPanel d, ushort titulo, string cuerpo, System.Func<byte, byte, bool> filtro)
		: base(ui, d, 4, d.Local, 0xff, 0xff, titulo, cuerpo)
	{
		ui.DesactivarId(0x87);
		Id = 0x87;
		short x = 0x1e, y = 0xcd;
		ushort sprite = titulo switch { 0x17d => 0x169c, 0x17e or 0x17f => 0x169a, 0x180 => 0x169e, _ => 0x1698 };
		if (titulo is 0x181 or 0x21c) y = 0x96;
		for (byte j = 0; j < 8; j++)
			if (j != d.Local && d.Contacto(j) && filtro(d.Local, j)) AgregarDirecto(new FlagColorBtn(ui, d, j, ref x, y, sprite, false));
		if (titulo == 0x181)
		{
			x = 0x1e;
			for (byte j = 0; j < 8; j++)
				if (j != d.Local && d.Contacto(j) && d.Enemigo(j)) AgregarDirecto(new FlagColorBtn(ui, d, j, ref x, 0xcd, 0x169c, true));
		}
		else if (titulo == 0x21c)
		{
			AgregarDirecto(new RecursoBtn(ui, 0x1e, 0xd2, 0x16a6, 0x21d));
			AgregarDirecto(new RecursoBtn(ui, 0x5f, 0xd2, 0x16a8, 0x21e));
			AgregarDirecto(new RecursoBtn(ui, 0xa0, 0xd2, 0x16aa, 0x21f));
		}
		PonerCuerpo(cuerpo);
	}

	/// <summary>vslot 0x8 (FUN_00412a8a).</summary>
	public override string Nombre() { Traza(0x08); return "DealPanelObj"; }
}

/// <summary>Bandera de un campamento ("FlagColorBtnObj"): Win 0x9b de 0x1c×0x1a en (x, y), estilo 0x400, con su campamento
/// (+0x40) y su sprite (+0x42); la x avanza 0x1c. La de la fila de enemigos (vtable 0x496e68) elige el segundo campamento (+0x62).</summary>
public sealed class FlagColorBtn : Win
{
	public readonly byte Campamento; // +0x40
	public ushort Sprite;            // +0x42
	readonly bool segunda;
	/// <summary>La de la fila de enemigos (vtable 0x496e68).</summary>
	public bool Segunda => segunda;
	readonly IDiplomaciaPanel datos;

	// FUN_00412a90: constructor de FlagColorBtn
	public FlagColorBtn(Interfaz ui, IDiplomaciaPanel d, byte j, ref short x, short y, ushort sprite, bool segunda)
		: base(ui, 0x9b, x, y, 0x1c, 0x1a, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Campamento = j; Sprite = sprite; datos = d; this.segunda = segunda;
		x += 0x1c;
	}

	/// <summary>vslot 0x8 (FUN_00412af5).</summary>
	public override string Nombre() { Traza(0x08); return "FlagColorBtnObj"; }

	MailPanel Panel => Padre as MailPanel;

	/// <summary>FUN_00412afb: fuera de juego se oculta y toma el sprite 0x16a0; si no, se muestra; el sprite (el siguiente bajo el ratón)
	/// en su centro con el color del campamento; elegido como +0x61, «texto 0x19a + nombre» con contorno bajo el panel.</summary>
	void DibujarBandera(IPintor p)
	{
		if (datos.Fuera(Campamento)) { Ocultar(); Sprite = 0x16a0; }
		else Estado &= 0xffef;
		ushort s = (ushort)(Sprite + ((Estado & 4) != 0 ? 1 : 0));
		p.Sprite(s, (X1 + 1 + X0) / 2, (Y0 + 1 + Y1) / 2, Campamento);
		if (Panel.B == Campamento) Rotulo(p, 0x19a);
	}

	/// <summary>«texto nombre» con contorno bajo el panel en el color del campamento: 0x19a la primera fila, 0x19c la de enemigos.</summary>
	void Rotulo(IPintor p, ushort texto) =>
		p.TextoBoton((short)(Panel.X0 + 0x1c), (short)(Y1 + 3), $"{Ui.Texto(texto)} {datos.Nombre(Campamento)}", datos.ColorCampamento(Campamento, 10), 5, 0xd);

	/// <summary>vslot 0x18: FUN_00412afb; la de enemigos (FUN_00412c06) se oculta si es el +0x61 y rotula (texto 0x19c) si es el +0x62.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (!segunda) { DibujarBandera(p); return; }
		if (Panel == null || Panel.B != Campamento) DibujarBandera(p);
		else Ocultar();
		if (Panel.C == Campamento) Rotulo(p, 0x19c);
	}

	/// <summary>vslot 0xf4: FUN_00412bdc elige el campamento (+0x61; si era el segundo, lo suelta); la de enemigos (FUN_00412c91) elige el
	/// segundo (+0x62) con su texto «0x18a 0x19c nación nombre 0x199 jefe» y suelta el primero si era él.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		var m = Panel;
		if (m == null || (Estado & 0x10) != 0) return;
		if (!segunda)
		{
			m.B = Campamento;
			if (m.C == Campamento) m.C = 0xff;
		}
		else
		{
			m.C = Campamento;
			m.PonerTexto($"{Ui.Texto(0x18a)} {Ui.Texto(0x19c)} {Ui.Texto((ushort)(0x138 + datos.Campamento(Campamento, 2)))} {datos.Nombre(Campamento)} {Ui.Texto(0x199)} {datos.Jefe(Campamento)}");
			if (m.B == Campamento) m.B = 0xff;
		}
		m.ActualizarBotones15c();
	}
}

/// <summary>El botón del asesor (vtable 0x496d34): Win 0xb0 de 0x1d×0x25 en (0xb6, 0x37), estilo 0x400, ayuda 0x254, oculto
/// si no se pide visible.</summary>
public sealed class BotonConsejo : Win
{
	readonly IDiplomaciaPanel datos;

	// FUN_004123c4: constructor de BotonConsejo
	public BotonConsejo(Interfaz ui, IDiplomaciaPanel d, bool visible)
		: base(ui, 0xb0, 0xb6, 0x37, 0x1d, 0x25, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		datos = d;
		Ayuda = 0x254;
		if (!visible) Estado |= 0x10;
	}

	/// <summary>vslot 0x18 (FUN_0041241f): visible, la bombilla 0x16ad (0x16ae bajo el ratón o con la intermitencia DAT_004d4b5e).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if ((Estado & 0x10) != 0) return;
		p.Sprite((Estado & 4) != 0 || Ui.Intermitencia5e ? 0x16ae : 0x16ad, (short)((X1 + 1 + X0) / 2), (short)((Y1 + 1 + Y0) / 2), 6);
	}

	/// <summary>vslot 0xf4 (FUN_00412488): el consejo sobre el campamento del mensaje (0x17d y 0x181: ~FUN_00413b6c del +0x61 o +0x62;
	/// 0x17e/0x17f: ~FUN_00413ac3 del +0x60) en un panel nuevo de tipo 0 con el título 0x254.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		var m = (MailPanel)Padre;
		byte j; uint f;
		switch (m.Titulo)
		{
			case 0x17d: j = m.B; f = 0x00413b6c; break;
			case 0x17e: case 0x17f: j = m.A; f = 0x00413ac3; break;
			case 0x181: j = m.C; f = 0x00413b6c; break;
			default: return;
		}
		new MailPanel(Ui, datos, 0, j, datos.Local, 0xff, 0x254, datos.Consejo(f, j));
	}
}

/// <summary>Una cantidad para regalar (vtable 0x496c00): Win 0x3b de 0x40×0x14, estilo 0x400, con su cantidad en miles
/// (+0x40), el recurso del local (+0x44) y su texto (+0x48).</summary>
public sealed class Regalo : Win
{
	public readonly byte Cantidad;
	readonly int registro;
	readonly IDiplomaciaPanel datos;
	public readonly string Texto;

	// FUN_0041225a: constructor de Regalo
	public Regalo(Interfaz ui, IDiplomaciaPanel d, short x, short y, byte cantidad, int registro)
		: base(ui, 0x3b, x, y, 0x40, 0x14, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Cantidad = cantidad; this.registro = registro; datos = d;
		Texto = $"{cantidad * 1000}";
	}

	/// <summary>vslot 0x18 (FUN_004122d1): se oculta (0x94) si el recurso no llega a la cantidad y si no se muestra; el sprite 0x16a4
	/// (0x16a5 pulsado) y la cantidad con sombra (amarillo bajo el ratón, gris claro si no); luego 0x38.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (datos.Recurso(registro) < (uint)Cantidad * 1000) Ocultar();
		else Estado &= 0xffef;
		int cx = (X1 + 1 + X0) / 2, cy = (Y1 + 1 + Y0) / 2;
		p.Sprite((Estado & 0x20) == 0 ? 0x16a4 : 0x16a5, (short)cx, (short)cy, 6);
		p.TextoSombra(cx, cy, Texto, (Estado & 4) != 0 ? Ui.Amarillo : Ui.GrisClaro, 0xf, 4, Ui.Negro);
		Restaurar(p);
	}

	/// <summary>vslot 0xf4 (FUN_0041237f): la cantidad pasa a +0x62 del panel con su texto «0x220 cantidad» y se revisan sus botones.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		var m = (MailPanel)Padre;
		m.C = Cantidad;
		m.PonerTexto($"{Ui.Texto(0x220)} {Texto}");
		m.ActualizarBotones15c();
	}
}

/// <summary>Un recurso para regalar (vtable 0x497234): Win 0x3b de 0x35×0x22, estilo 0x400, con su sprite (+0x40) y el
/// título que pone (+0x42).</summary>
public sealed class RecursoBtn : Win
{
	public readonly ushort Sprite, Titulo;

	// FUN_00412d24: constructor de RecursoBtn
	public RecursoBtn(Interfaz ui, short x, short y, ushort sprite, ushort titulo)
		: base(ui, 0x3b, x, y, 0x35, 0x22, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Sprite = sprite; Titulo = titulo;
	}

	/// <summary>vslot 0x18 (FUN_00412d7e): el sprite (el siguiente pulsado) y encima el mismo o 0x16ac bajo el ratón.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		short cx = (short)((X1 + 1 + X0) / 2), cy = (short)((Y1 + 1 + Y0) / 2);
		p.Sprite((Estado & 0x20) == 0 ? Sprite : Sprite + 1, cx, cy, 6);
		p.Sprite((Estado & 4) == 0 ? Sprite : 0x16ac, cx, cy, 6);
	}

	/// <summary>vslot 0xf4 (FUN_00412e04): el panel toma su título y su texto y revisa sus botones.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		var m = (MailPanel)Padre;
		m.Titulo = Titulo;
		m.PonerTexto(Ui.Texto(Titulo));
		m.ActualizarBotones15c();
	}
}
