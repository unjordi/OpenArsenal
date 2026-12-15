namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que la enciclopedia lee fuera de la interfaz.</summary>
public interface IEnciclopedia
{
	/// <summary>Registro de 0x54 bytes del tipo en la tabla de unidades (0x4b91e0 + tipo·0x54).</summary>
	byte[] Unidad(int tipo);
	/// <summary>Registro de 0x10 bytes de un avión en vuelo (0x4b7680 + (tipo − 0x2d)·0x10).</summary>
	byte[] Avion(int tipo);
	/// <summary>Registro de 0x1e bytes del arma (0x4bc3c0 + n·0x1e).</summary>
	byte[] Arma(int n);
	/// <summary>DAT_004c8ea4: el texto del archivo encyclo.* (~FUN_0044309b lo carga al crear la ventana).</summary>
	string Texto(int id);
	/// <summary>DAT_004bb36c: el estado de la aplicación (con 0x102 la enciclopedia sale en cuanto se abre).</summary>
	int Estado { get; }
	/// <summary>La función del exe en esa dirección (direcciones de 8 dígitos: menciones).</summary>
	System.Action Funcion(uint funcion);
}

/// <summary>Ficha de un tipo ("CardObj", vtable 0x4a91a4): Win 0xc3 de 300×0x195 en (x, 5) con los datos del tipo, sus
/// armas y su texto partido.</summary>
public sealed class Card : Win
{
	public readonly byte Tipo;
	public ushort Lamina, Oro, Combustible, Hierro, Demora, Vida, Blindaje, Autonomia, AltoTexto; // +0x40 … +0x50
	public byte Movimiento, Velocidad;                                                    // +0x52, +0x53
	public byte Arma1, Arma2, Arma3, ArmaEspecial, Cuenta, ArmaExtra;                     // +0x54 … +0x59
	public string Texto = "";                                                             // +0x5a

	static ushort U16(byte[] r, int o) => (ushort)(r[o] | r[o + 1] << 8);

	/// <summary>Conjunto DAT_004c8cb8 (FUN_0041b3d6): tipos 6–0xe y 0x15–0x36 salvo 0x1d, 0x28 y 0x2d.</summary>
	public static bool ConArma(int t) => (t >= 6 && t < 0xf || t >= 0x15 && t < 0x37) && t != 0x28 && t != 0x1d && t != 0x2d;
	/// <summary>Conjunto DAT_004c8c98 (FUN_0041b3d6): tipos 0x1d–0x26 y 0x2d–0x36.</summary>
	public static bool Aereo(int t) => t >= 0x1d && t < 0x27 || t >= 0x2d && t < 0x37;

	readonly IEnciclopedia datos;

	// FUN_0041c7e6: constructor de Card
	public Card(Interfaz ui, short x, byte tipo, IEnciclopedia d)
		: base(ui, 0xc3, x, 5, 300, 0x195, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		datos = d;
		Tipo = tipo;
		var r = d.Unidad(tipo);
		Lamina = U16(r, 0x36); Oro = U16(r, 8); Combustible = U16(r, 0xa); Hierro = U16(r, 0xc); Demora = U16(r, 6); Vida = U16(r, 0xe);
		Blindaje = r[0x10];
		Velocidad = r[0x11];
		Autonomia = (ushort)((uint)Combustible * Velocidad / 0x18);
		Movimiento = r[0x2f];
		ArmaExtra = r[0x2b];
		byte[] av = null;
		if (ConArma(tipo)) Arma1 = r[0x2a];
		if (Aereo(tipo))
		{
			av = d.Avion(tipo);
			Arma1 = av[0]; Arma2 = av[1]; ArmaEspecial = av[2]; Cuenta = av[3];
			Autonomia = U16(av, 6);
		}
		bool conTabla = false;
		if (tipo < 0x19)
		{
			if (tipo == 0x18) { Arma2 = Arma1; Arma3 = Arma1; }
			else if (tipo == 5) conTabla = true;
			else if (tipo == 0xc) Arma2 = 0xc;
			else if (tipo == 0xe) ArmaExtra = 0x28;
			else if (tipo == 0x16) { Arma2 = 5; Arma3 = 0x26; }
			else if (tipo == 0x17) { Arma3 = 5; Arma2 = Arma1; }
		}
		else if (tipo == 0x28) conTabla = true;
		else if (tipo == 0x30) ArmaExtra = 0x13;
		else if (tipo == 0x34) { Arma1 = 0x14; ArmaExtra = 0x27; }
		else if (tipo == 0x35) ArmaExtra = av[4];
		else if (tipo == 0x36) ArmaExtra = 0x1a;
		if (conTabla) Arma1 = r[0x2a];
		short w = 0x12c, h = 0x64;
		var buf = new byte[500];
		var src = System.Text.Encoding.Latin1.GetBytes(d.Texto(U16(r, 0x38)) + "\0");
		if (ui.Fuentes != null)
		{
			ui.Fuentes.Cortar(src, buf, ref w, ref h, 9, 499);
			Texto = System.Text.Encoding.Latin1.GetString(buf, 0, System.Array.IndexOf(buf, (byte)0));
		}
		else Texto = d.Texto(U16(r, 0x38));
		AltoTexto = (ushort)(h + 0xd2);
	}

	/// <summary>vslot 0x8 (FUN_0041c9dc).</summary>
	public override string Nombre() { Traza(0x08); return "CardObj"; }

	string T(int id) => Ui.Texto((ushort)id);

	/// <summary>Línea de un arma: nombre, daño (+0xa) y alcance (+0xd) con el último par dado.</summary>
	string LineaArma(byte n, int ultimo, int valor)
	{
		var a = datos.Arma(n);
		return $"{T(U16(a, 0))}    {T(0x2b6)}: {U16(a, 0xa)}    {T(0x2b7)}: {a[0xd]}    {T(ultimo)}: {valor}";
	}

	/// <summary>vslot 0x18 (FUN_0041c9e2): si toca el recorte (0x44), la lámina 0x118 y la del tipo en (centro, y + 100), el texto (fuente
	/// 9, blanco, alineación 5) en y + 200 y debajo del texto las líneas de producción (oro, combustible, hierro, demora), características
	/// (vida, blindaje[, velocidad, autonomía]), tecnología (movimiento) y armas (o «ninguna», texto 0x2ba); los
	/// rótulos en fuente 7 y crema.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (!Visible()) return;
		int cx = (X1 + 1 + X0) / 2, ys = Y0 + 100;
		p.Sprite(0x118, cx, ys, 6);
		p.Sprite(Lamina, cx, ys, 6);
		uint c = Ui.Blanco;
		p.TextoAlineado(X0, (short)(Y0 + 200), Texto, c, 5, 9);
		short y = (short)(Y0 + AltoTexto + 10);
		p.TextoAlineado(X0, y, $"{T(0x2ac)}: {Oro}    {T(0x2ad)}: {Combustible}    {T(0x2ae)}: {Hierro}    {T(0x2af)}: {Demora}", c, 5, 9);
		y += 0x1e;
		p.TextoAlineado(X0, y, Velocidad == 0
			? $"{T(0x2b1)}: {Vida}    {T(0x2b2)}: {Blindaje}"
			: $"{T(0x2b1)}: {Vida}    {T(0x2b2)}: {Blindaje}    {T(0x2b3)}: {Velocidad}    {T(0x2b4)}: {Autonomia}", c, 5, 9);
		y += 0x1e;
		p.TextoAlineado(X0, y, Movimiento == 0xff ? T(0x2ba) : T(0xb9 + Movimiento), c, 5, 9);
		y += 0x1e;
		bool alguna = false;
		if (ArmaEspecial != 0) { p.TextoAlineado(X0, y, LineaArma(ArmaEspecial, 0x2bc, Cuenta), c, 5, 9); y += 0xa; alguna = true; }
		foreach (var n in new[] { Arma1, Arma2, Arma3 })
		{
			if (n == 0) continue;
			p.TextoAlineado(X0, y, LineaArma(n, 0x2b4, datos.Arma(n)[0xc]), c, 5, 9);
			y += 0xa; alguna = true;
		}
		if (ArmaExtra != 0)
		{
			var a = datos.Arma(ArmaExtra);
			p.TextoAlineado(X0, y, $"{T(0x2b8)}: {T(U16(a, 0))}   {T(0x2b6)}: {U16(a, 0xa)}   {T(0x2b7)}: {a[0xd]}   {T(0x2b4)}: {a[0xc]}", c, 5, 9);
			y += 0xa; alguna = true;
		}
		if (!alguna) p.TextoAlineado(X0, y, T(0x2ba), c, 5, 9);
		short yr = (short)(Y0 + AltoTexto);
		p.TextoAlineado(X0, yr, T(0x2ab), Ui.Crema, 5, 7);
		p.TextoAlineado(X0, (short)(yr + 0x1e), T(0x2b0), Ui.Crema, 5, 7);
		p.TextoAlineado(X0, (short)(yr + 0x3c), T(0x2b9), Ui.Crema, 5, 7);
		p.TextoAlineado(X0, (short)(yr + 0x5a), T(0x2b5), Ui.Crema, 5, 7);
	}
}

/// <summary>La ventana de la enciclopedia ("EncycloObj", vtable 0x4a9048): SlidePanel 0xc0 de 0x1d3×0x1db en (0x99, −0x1db)
/// que baja 0x1db, fondo 0xe4, con la lista 0xc2 (+0x60) de las fichas y las láminas y sus flechas 0x17/0x18.</summary>
public sealed class EncycloObj : SlidePanel
{
	/// <summary>Tipos de las fichas, en su orden (0x4ba84c).</summary>
	public static readonly byte[] Orden =
	{
		0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 19, 20, 25, 21, 22, 23, 24, 26, 27, 28, 46, 47, 49, 48, 50, 51, 52, 53, 54,
		39, 40, 41, 42, 43,
	};

	public readonly ScrollPanel Lista;
	/// <summary>FUN_0041c572 como manejador (lo pone FUN_0041c58c).</summary>
	public readonly System.Action Salir;

	// FUN_0041c5f9: constructor de EncycloObj
	public EncycloObj(Interfaz ui, IEnciclopedia d) : base(ui, 0xc0, 0x99, -0x1db, 0x1d3, 0x1db, 0, 0x1db, 0xe4)
	{
		Salir = () => Enciclopedia.Salir(ui, d);
		Lista = new ScrollPanel(ui, 0xc2, 9, 0x2c, 0x1c0, 0x19f, 0, 0, false);
		Agregar(Lista);
		Agregar(new ScrollBtn(ui, Lista, 0x17, 0, 0x2f, 10, 0x19f, 0));
		Agregar(new ScrollBtn(ui, Lista, 0x18, 0x1ca, 0x2f, 10, 0x19f, 0));
		short x = 10;
		foreach (var t in Orden)
		{
			Lista.Agregar(new Card(ui, x, t, d));
			x += 0x136;
		}
		Lista.Agregar(new SprWin(ui, 6, x, 0, 0x1c9, 0x19f, 0x10e));
		x += 0x1c9 + 10;
		Lista.Agregar(new SprWin(ui, 6, x, 0, 0x1a1, 0x19f, 0x10f));
		x += 0x1a1 + 10;
		Lista.Agregar(new SprWin(ui, 6, x, 0, 0x19f, 0x19f, 0x10d));
		Lista.Tope = 0x1b6 - (short)(0x19f + 10 + x);
	}

	/// <summary>vslot 0x8 (FUN_0041ce11).</summary>
	public override string Nombre() { Traza(0x08); return "EncycloObj"; }

	/// <summary>vslot 0x18 (FUN_0041ce17): el rectángulo de la lista en negro y lo de SlidePanel.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		p.Rectangulo(Lista.X0, Lista.Y0, Lista.X1, Lista.Y1, Ui.Negro);
		DibujarDeslizante(p);
	}
}

/// <summary>El índice de la enciclopedia ("BobinoObj", vtable 0x4a8eec): SlidePanel 0xc1 de 0x90×0x13d en (−0x90, 0xa3) que
/// entra 0x90, fondo 0xe5, con 5 botones invisibles que llevan la lista a la ficha 0, 0xf, 0x19, 0x22 o 0x27 y el 0x27 que sale.</summary>
public sealed class BobinoObj : SlidePanel
{
	// FUN_0041c34b: constructor de BobinoObj
	public BobinoObj(Interfaz ui, IEnciclopedia d) : base(ui, 0xc1, -0x90, 0xa3, 0x90, 0x13d, 0x90, 0, 0xe5)
	{
		void Boton(ushort id, short x, short y, short w, short h, System.Action a) =>
			Agregar(new Button(ui, id, x, y, w, h, _ => a(), 0, 0, 0, 6, 0, false, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde));
		Boton(6, 6, 5, 0x7c, 0x21, () => Enciclopedia.Ir(ui, 0));
		Boton(6, 1, 0x2d, 0x67, 0x24, () => Enciclopedia.Ir(ui, 0xf));
		Boton(6, 7, 0x57, 0x7a, 0x20, () => Enciclopedia.Ir(ui, 0x19));
		Boton(6, 2, 0x84, 0x78, 0x21, () => Enciclopedia.Ir(ui, 0x22));
		Boton(6, 10, 0xb3, 0x67, 0x1f, () => Enciclopedia.Ir(ui, 0x27));
		Boton(0x27, 4, 0x114, 0x60, 0x23, () => Enciclopedia.Salir(ui, d));
	}

	/// <summary>vslot 0x8 (FUN_0041c56c).</summary>
	public override string Nombre() { Traza(0x08); return "BobinoObj"; }
}

/// <summary>La pantalla de la enciclopedia (FUN_0041c5a2, FUN_0041c58c, FUN_0041c572, FUN_0041c300 y sus botones).</summary>
public static class Enciclopedia
{
	/// <summary>FUN_0041c5a2: da de alta la ventana y el índice y programa la transición que abre de 0xc1 a 0xc0 con el modo 1 hacia
	/// <see cref="AlLlegar"/>.</summary>
	public static void Abrir(Interfaz ui, IEnciclopedia d)
	{
		var r = (Panel)ui.Raiz;
		var e = new EncycloObj(ui, d);
		r.Agregar(e);
		r.Agregar(new BobinoObj(ui, d));
		Flujo.Programar(ui, 0xc1, 0xc0, 1, () => AlLlegar(ui, d, e));
	}

	/// <summary>FUN_0041c58c: con el estado 0x102 el manejador pasa a <see cref="EncycloObj.Salir"/>.</summary>
	public static void AlLlegar(Interfaz ui, IEnciclopedia d, EncycloObj e)
	{
		if (d.Estado == 0x102) ui.Manejador = e.Salir;
	}

	/// <summary>FUN_0041c572: la transición que cierra de 0xc0 a 0xc1 con el modo 4 y sigue con ~FUN_00441e30.</summary>
	public static void Salir(Interfaz ui, IEnciclopedia d) => Flujo.Programar(ui, 0xc0, 0xc1, 4, d.Funcion(0x00441e30));

	/// <summary>FUN_0041c300 (FUN_0041c31e, FUN_0041c327, FUN_0041c330, FUN_0041c339, FUN_0041c342): la lista 0xc2 a la ficha n (0x15c).</summary>
	public static void Ir(Interfaz ui, short n)
	{
		if (ui.BuscarId(0xc2) is ScrollPanel l) l.IrA(n);
	}
}
