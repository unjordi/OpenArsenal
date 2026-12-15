namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que los paneles laterales leen de la tabla de campamentos DAT_004c84b8 (0x54 B por campamento) y de la de edificios
/// 0x4b7cd0 (0x40 B por tipo).</summary>
public interface ITablaCampamentos
{
	/// <summary>DAT_004c835c: el jugador local.</summary>
	byte Local { get; }
	/// <summary>Un byte de DAT_004c84b8 + 0x54·campamento + desplazamiento.</summary>
	byte Byte(int campamento, int desplazamiento);
	/// <summary>El nombre del comandante (DAT_004c84cd + 0x54·campamento).</summary>
	string Nombre(int campamento);
	/// <summary>Nombre (0x4b7d0c) y tecla (0x4b7d08) del edificio de ese tipo.</summary>
	string NombreEdificio(int tipo);
	char TeclaEdificio(int tipo);
	/// <summary>~FUN_0045ce30 (cambia el comandante del campamento) y ~FUN_0044f0e2 (rearma los nombres): fuera de la interfaz.</summary>
	void CambiarComandante(int campamento, int comandante);
}

/// <summary>Botón «Auto Player» del editor (vtable 0x4b2574): Button id 6, texto 0x39e, fuente 7, acción ~FUN_00476114
/// (alterna el byte +1 del campamento local: la CPU lo juega; con él puesto revela el mapa, si no vuelve la niebla).</summary>
public sealed class AutoPlayerBtn : Button
{
	public readonly ITablaCampamentos Tabla;

	// FUN_0047659f: constructor de AutoPlayerBtn
	public AutoPlayerBtn(Interfaz ui, ITablaCampamentos tabla, short x, short y, short ancho, short alto, System.Action<Button> accion)
		: base(ui, 6, x, y, ancho, alto, accion, 0x39e, 0, 0, 7, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Tabla = tabla;
	}

	/// <summary>vslot 0x18 (FUN_004765f4): bajo el ratón se rellena de blanco (0x54); un rectángulo 4/2 px adentro, rojo si el campamento
	/// local lo juega la CPU (byte +1) o negro; el texto con sombra centrado, verde si está hundido o blanco (los colores van en un byte).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if ((Estado & 4) != 0) Rellenar(p, Ui.Blanco);
		uint c = (byte)(Tabla.Byte(Tabla.Local, 1) != 0 ? Ui.Rojo : Ui.Negro);
		p.Rectangulo(X0 + 4, Y0 + 2, X1 - 4, Y1 - 2, c);
		uint t = (byte)((Estado & 0x20) != 0 ? Ui.Verde : Ui.Blanco);
		p.TextoSombra((X1 + 1 + X0) / 2, (Y0 + 1 + Y1) / 2, Ui.Texto(Texto), t, 0xf, Fuente, Ui.Negro);
	}
}

/// <summary>Casilla con el texto a la izquierda (vtable 0x4aa418: Button con el dibujo FUN_0047d611).</summary>
public sealed class CheckBtn : Button
{
	public CheckBtn(Interfaz ui, ushort id, short x, short y, short ancho, short alto, System.Action<Button> accion, ushort texto, ushort estilo,
		ushort sprite, byte fuente, ushort ayuda, bool hundido, uint fondo, uint borde, uint bordeAlt, uint fondoAlt, uint colorTexto, uint textoAlt)
		: base(ui, id, x, y, ancho, alto, accion, texto, estilo, sprite, fuente, ayuda, hundido, fondo, borde, bordeAlt, fondoAlt, colorTexto, textoAlt) { }

	/// <summary>vslot 0x18 (FUN_0047d611): su fondo y borde; el texto con contorno alineado 0xe en X0 − 5 con su color; hundida, una
	/// cruz de seis líneas con el color alterno.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
		int cy = (Y1 + 1 + Y0) / 2;
		p.TextoBoton((short)(X0 - 5), cy, Ui.Texto(Texto), ColorTexto, 0xe, Fuente);
		if ((Estado & 0x20) == 0) return;
		uint c = ColorTextoAlt;
		p.Linea(X0 + 3, Y0 + 2, X1 - 2, Y1 - 3, c);
		p.Linea(X0 + 2, Y1 - 3, X1 - 3, Y0 + 2, c);
		p.Linea(X0 + 2, Y0 + 3, X1 - 3, Y1 - 2, c);
		p.Linea(X0 + 3, Y1 - 2, X1 - 2, Y0 + 3, c);
		p.Linea(X0 + 2, Y0 + 2, X1 - 2, Y1 - 2, c);
		p.Linea(X0 + 2, Y1 - 2, X1 - 2, Y0 + 2, c);
	}
}

/// <summary>Botón de un edificio del editor (vtable 0x4b26a8): Button id 0x6c de 0x44×0x2e con el tipo en su texto (+0x40), el sprite
/// del tipo (tabla 0x4b7cd0), fuente 7 y ayuda 0xac + tipo.</summary>
public sealed class BuildBtn : Button
{
	public readonly ITablaCampamentos Tabla;

	public BuildBtn(Interfaz ui, ITablaCampamentos tabla, byte tipo, ushort sprite, System.Action<Button> accion)
		: base(ui, 0x6c, (short)(tipo % 2 * 0x48 + 5), (short)(tipo / 2 * 0x30 + 0xbe), 0x44, 0x2e, accion, tipo, 0, sprite, 7, (ushort)(tipo + 0xac), false,
			ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Tabla = tabla;
	}

	/// <summary>vslot 0x18 (FUN_004776ea): bisel rojo oscuro/claro; se rellena (0x54) de rojo bajo el ratón o negro; el sprite del tipo en
	/// el centro; el nombre del edificio con contorno 10 px arriba (fuente 6, verde si hundido o blanco) y «key &lt;tecla&gt;» 10 px abajo
	/// (fuente 7, verde).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Bisel(p, X0, Y0, X1, Y1, Ui.RojoOscuro, Ui.RojoClaro);
		Rellenar(p, (Estado & 4) != 0 ? Ui.Rojo : Ui.Negro);
		int cx = (X1 + 1 + X0) / 2, cy = (Y0 + 1 + Y1) / 2;
		if (Sprite != 0) p.Sprite(Sprite, (short)cx, (short)cy, 6);
		p.TextoBoton(cx, cy - 10, Tabla.NombreEdificio(Texto), (Estado & 0x20) != 0 ? Ui.Verde : Ui.Blanco, 0xf, 6);
		p.TextoBoton(cx, cy + 10, $"key {Tabla.TeclaEdificio(Texto)}", Ui.Verde, 0xf, 7);
	}
}

/// <summary>Retrato del comandante del editor (vtable 0x4b27dc): Win id 0x85 de 100×0x78, estilo 0x450, fuente 7, colores
/// negro, rojo claro, rojo oscuro, rojo, blanco, verde.</summary>
public sealed class Commander : Win
{
	public readonly ITablaCampamentos Tabla;

	// FUN_004774ba: constructor de Commander
	public Commander(Interfaz ui, ITablaCampamentos tabla, short x, short y)
		: base(ui, 0x85, x, y, 100, 0x78, 0x450, 0, 7, ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Rojo, ui.Blanco, ui.Verde)
	{
		Tabla = tabla;
	}

	/// <summary>vslot 0x18 (FUN_0047750c): su fondo; la insignia de la nación (retratos[byte +3], en el color del byte +2) y la cara
	/// (retratos[8 + byte +4]) al 30 % 10 px sobre el centro; con sombra, alineación 5 y su color de texto: el nombre en Y0 + 3 y las
	/// palabras de la personalidad (0x1ab + byte +0x3e, 0x1b1 + byte +0x3d, 0x1ae + byte +0x3c) en Y0 + 0x57, 0x61 y 0x6b.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarFondo(p);
		int l = Tabla.Local;
		short cy = (short)((Y1 + 1 + Y0) / 2 - 10), cx = (short)((X1 + 1 + X0) / 2);
		p.SpriteEscalado(1, Tabla.Byte(l, 3), cx, cy, 0x1e, Tabla.Byte(l, 2));
		p.SpriteEscalado(1, 8 + Tabla.Byte(l, 4), cx, cy, 0x1e, 6);
		short x = (short)(X0 + 5);
		p.TextoSombra(x, (short)(Y0 + 3), Tabla.Nombre(l), ColorTexto, 5, Fuente, Ui.Negro);
		p.TextoSombra(x, (short)(Y0 + 0x57), Ui.Texto((ushort)(0x1ab + (sbyte)Tabla.Byte(l, 0x3e))), ColorTexto, 5, Fuente, Ui.Negro);
		p.TextoSombra(x, (short)(Y0 + 0x61), Ui.Texto((ushort)(0x1b1 + (sbyte)Tabla.Byte(l, 0x3d))), ColorTexto, 5, Fuente, Ui.Negro);
		p.TextoSombra(x, (short)(Y0 + 0x6b), Ui.Texto((ushort)(0x1ae + (sbyte)Tabla.Byte(l, 0x3c))), ColorTexto, 5, Fuente, Ui.Negro);
	}

	/// <summary>vslot 0x100 (FUN_00477679): con el botón 8 o 0x10 del ratón baja o sube la cara (byte +4) entre 0x28 y 0x39 dando la
	/// vuelta, cambia el comandante (CambiarComandante, con la cara − 0x28) y pone en el contador 0x6a el byte +0x49 del campamento.</summary>
	public override void ProcesarRaton()
	{
		Traza(0x100);
		var r = Ui.Raton;
		if ((r.Palabra & 0x18) == 0) return;
		int l = Tabla.Local;
		short v = Tabla.Byte(l, 4);
		if ((r.Palabra & 8) != 0) v--; else if ((r.Palabra & 0x10) != 0) v++;
		if (v < 0x28) v = 0x39; else if (v > 0x39) v = 0x28;
		Tabla.CambiarComandante(l, (byte)(v - 0x28));
		if (Ui.BuscarId(0x6a) is CountBox c) c.Valor = Tabla.Byte(l, 0x49);
	}
}

/// <summary>Lo que los paneles laterales leen además de la tabla de campamentos.</summary>
public interface IDatosLaterales : ITablaCampamentos
{
	/// <summary>El nombre de la ciudad del campamento local (DAT_004c83b8 + 0x20·local), que el campo edita en su sitio.</summary>
	byte[] Ciudad { get; }
	/// <summary>DAT_004c835a (opciones de la partida; 0x80 = Play with Ranks) y DAT_004c4f04.</summary>
	ushort OpcionesPartida { get; }
	int Valor4f04 { get; }
	/// <summary>DAT_004ca17b: el autor del escenario ofuscado (cada byte + 'c', 32 bytes).</summary>
	byte[] AutorOfuscado { get; }
	/// <summary>La función del exe en esa dirección (direcciones de 8 dígitos: menciones).</summary>
	System.Action<Button> Accion(uint funcion);
	System.Action<int> AlCambiar(uint funcion);
}

/// <summary>Los paneles laterales de la pantalla de partida, en la vista DAT_004d667c (los arma FUN_00477879 según DAT_004d6678).</summary>
public static class PanelesLaterales
{
	static Panel Lateral(Interfaz ui, ushort id, short alto) =>
		new(ui, id, 0, 0x37, 0x96, alto, 0x50, ui.Granate, ui.RojoOscuro, ui.RojoClaro, 6);

	static Button Rojo(Interfaz ui, ushort id, short y, System.Action<Button> accion, ushort texto) =>
		new(ui, id, 5, y, 0x8c, 0x14, accion, texto, 0x50, 0, 7, 0, false, ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Rojo, ui.Blanco, ui.Verde);

	/// <summary>FUN_00475003(v), la acción del contador 0xff y de las teclas + y −: DAT_004c4f04 = el byte bajo de v (lo devuelve) y, con
	/// DAT_004d675c en 0, el contador 0xff de la vista (FUN_0047d847) toma v entero en su +0x50.</summary>
	public static byte Pincel(Interfaz ui, int v, bool d675cEsCero)
	{
		if (d675cEsCero && ui.BuscarId(0xff) is CountBox c) c.Valor = v;
		return (byte)v;
	}

	/// <summary>FUN_004764bf (partida observada, Pantalla & 0x10): si falta, el panel 0xe9 de 0x32 de alto con el contador del jugador
	/// local 0xeb (0–7, rótulo 0x4d, ~FUN_004750d1) y el «Auto Player».</summary>
	public static void Observador(Interfaz ui, Panel vista, IDatosLaterales d)
	{
		if (ui.BuscarId(0xe9) != null) return;
		var p = Lateral(ui, 0xe9, 0x32);
		vista.Agregar(p);
		p.Agregar(CountBox.Rojo(ui, 0xeb, 0x32, 5, 0x5a, 0xf, d.Local, 1, 0, 7, 0x4d, 0, d.AlCambiar(0x004750d1), 0x50, 6));
		p.Agregar(new AutoPlayerBtn(ui, d, 5, 0x19, 0x8c, 0x14, d.Accion(0x00476114)));
	}

	/// <summary>FUN_00476724 (editor con Pantalla & 0x20): si falta, el panel 0xea de 0x50 de alto con la casilla «Play with Ranks» (bit
	/// 0x80 de las opciones) y los botones 0xe0 (0x3fe, ~FUN_004766cb) y 0xde (0x394, ~FUN_00475bc3).</summary>
	public static void Rangos(Interfaz ui, Panel vista, IDatosLaterales d)
	{
		if (ui.BuscarId(0xea) != null) return;
		var p = Lateral(ui, 0xea, 0x50);
		vista.Agregar(p);
		p.Agregar(new CheckBtn(ui, 6, 0x82, 10, 0xc, 0xc, d.Accion(0x004408df), 0x296, 0x52, 0, 9, 0, (d.OpcionesPartida >> 7 & 1) != 0,
			ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Negro, ui.Blanco, ui.Verde));
		p.Agregar(Rojo(ui, 0xe0, 0x1e, d.Accion(0x004766cb), 0x3fe));
		p.Agregar(Rojo(ui, 0xde, 0x37, d.Accion(0x00475bc3), 0x394));
	}

	/// <summary>FUN_00476f3b (editor): si falta, el panel 0x6b de 0x2a8 de alto con el contador del jugador local 0xeb, «City Name» y su
	/// campo (0x11 letras del conjunto de nombres), el retrato del comandante, el contador 0x6a (byte +0x49, 0–0x11, ~FUN_00475162), los
	/// trece edificios (~FUN_004751e1), el botón 0x21, el contador 0xff (DAT_004c4f04, 0–0xff, rótulo 0x3b6), los botones 0xe6, 0x10e,
	/// 0xdf y 0x30 y el rótulo «Author: &lt;autor&gt;».</summary>
	public static void Editor(Interfaz ui, Panel vista, IDatosLaterales d, ushort[] spritesEdificios)
	{
		if (ui.BuscarId(0x6b) != null) return;
		var p = Lateral(ui, 0x6b, 0x2a8);
		vista.Agregar(p);
		p.Agregar(CountBox.Rojo(ui, 0xeb, 0x32, 5, 0x5a, 0xf, d.Local, 1, 0, 7, 0x4d, 0, d.AlCambiar(0x004750d1), 0x50, 6));
		p.Agregar(new TextBox(ui, 7, 8, 0x19, 0x2a, 0xf, System.Text.Encoding.Latin1.GetBytes("City Name\0"), 9, ui.Blanco, 7));
		p.Agregar(new InputBox(ui, 0x14, 0x32, 0x19, 0x5a, 0xf, d.Ciudad, 0x11, Set256.Interfaz().Nombre, 0x50, 6, null,
			ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Blanco));
		p.Agregar(new Commander(ui, d, 0x1e, 0x2d));
		p.Agregar(CountBox.Rojo(ui, 0x6a, 1, 0xaa, 0x94, 0xf, d.Byte(d.Local, 0x49), 1, 0, 0x11, 0, 0x140, d.AlCambiar(0x00475162), 0x850, 9));
		for (byte t = 0; t < 13; t++) p.Agregar(new BuildBtn(ui, d, t, spritesEdificios[t], d.Accion(0x004751e1)));
		p.Agregar(new Button(ui, 0x21, 0x4d, 0x1de, 0x44, 0x2e, d.Accion(0x00474ffb), 0x50, 0x50, 0, 7, 0, false,
			ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Rojo, ui.Blanco, ui.Verde));
		p.Agregar(CountBox.Rojo(ui, 0xff, 0x32, 0x212, 0x5a, 0xf, d.Valor4f04, 1, 0, 0xff, 0x3b6, 0, d.AlCambiar(0x00475003), 0x850, 6));
		p.Agregar(Rojo(ui, 0xe6, 0x226, d.Accion(0x00476a94), 0x4e));
		p.Agregar(Rojo(ui, 0x10e, 0x244, d.Accion(0x0043be2d), 0x3d9));
		p.Agregar(Rojo(ui, 0xdf, 0x262, d.Accion(0x004768de), 0x51));
		p.Agregar(Rojo(ui, 0x30, 0x280, d.Accion(0x00475e0e), 0xc));
		var a = (byte[])d.AutorOfuscado.Clone();
		int n = 0;
		while (n < a.Length && a[n] != 0) { a[n] -= (byte)'c'; n++; }
		string autor = System.Text.Encoding.Latin1.GetString(a, 0, n);
		p.Agregar(new TextBox(ui, 7, 10, 0x294, 0x82, 0xf, System.Text.Encoding.Latin1.GetBytes($"{ui.Texto(0x386)}: {autor}\0"), 6, ui.Blanco, 7));
	}
}
