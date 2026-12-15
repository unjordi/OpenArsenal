using OpenArsenal.Logica.Puntuacion;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que el cuaderno lee de la partida y lo que le pide (registros de los campamentos DAT_004c84b8 + j·0x54 y DAT_004c8758 +
/// j·0x68, perfil del local, libro de récords).</summary>
public interface IDatosCuaderno
{
	int Local { get; }                 // DAT_004c835c
	ushort Banderas35a { get; }        // DAT_004c835a
	bool Presente(int j);              // +0
	byte Nacion(int j);                // +3
	byte Comandante(int j);            // +4
	string Nombre(int j);              // +0x15
	byte Rango(int j);                 // +0x49
	byte Ideologia(int j);             // +0x4a
	byte Nivel(int j);                 // DAT_004c8758
	int Territorio(int j);             // DAT_004c876c
	int Total(int j);                  // DAT_004c8770
	int Maximo { get; }                // DAT_004d4294
	bool Derrotado(int j);             // FUN_00410f89
	bool Gano(int j);                  // FUN_00410fbf
	bool CuentaComoGanador(int j);     // vslot 0x15c del panel (FUN_0046399c)
	/// <summary>Registro del local: +4 = el comandante del perfil (DAT_004d40aa) y +0x15 = su nombre (DAT_004d4062).</summary>
	void PerfilAlLocal();
	/// <summary>FUN_00463ad6 (Logica.Puntuacion.ConteoFin): los eventos de j ordenados, su nivel medio y su total.</summary>
	void Resumen(int j);
	/// <summary>FUN_00465a84: alta de j en el libro de récords (nombre, rango, ideología, ciudad, grado y estrellas del máximo, máximo).</summary>
	void AltaLibro(int j);
	/// <summary>El conteo animado de j (FUN_00463f16: Logica.Puntuacion.ConteoFin sobre los eventos de j y el bono de la fase 2); null = sin conteo.</summary>
	ConteoFin Conteo(int j) => null;
}

/// <summary>Ficha de un jugador del cuaderno ("PlayerBtn", vtable 0x4b0bc0, FUN_0046373b): Win 0x85 en (x, alto de pantalla − 0x41) de
/// 0x32 × 0x3c, estilo 0x400, fuente 6, con el jugador (+0x40) y el texto de su resultado (+0x44): 0x2a8 si fue derrotado (FUN_00410f89),
/// 0x2a9 si ganó (FUN_00410fbf), si no ninguno.</summary>
public sealed class FichaJugador : Win
{
	public readonly byte Jugador;    // +0x40
	public readonly ushort Resultado; // +0x44 (id del texto; 0 = ninguno)

	public FichaJugador(Interfaz ui, byte jugador, short x, bool derrotado, bool gano)
		: base(ui, 0x85, x, (short)(ui.AltoPantalla - 0x41), 0x32, 0x3c, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Jugador = jugador;
		Resultado = derrotado ? (ushort)0x2a8 : gano ? (ushort)0x2a9 : (ushort)0;
	}

	/// <summary>Los registros de la partida (los mismos del cuaderno).</summary>
	public IDatosCuaderno Datos;

	/// <summary>vslot 0x18 (FUN_004637ca): bajo el ratón (+0x12 &amp; 4), un rectángulo del color del jugador (FUN_0046bb72, tono 0xc) 3 px por
	/// fuera; los retratos de su nación (con su color) y de su comandante (8 + comandante; el del local, el del perfil DAT_004d40aa, que el
	/// cuaderno ya puso en su registro) al 0x19 % en su centro; con total ≠ 0 (y, si es el máximo DAT_004d4294, solo con la intermitencia
	/// DAT_004d4b5d apagada), en azul (rojo si es negativo), alineación 0xb y la fuente vigente: su resultado en Y0 − 10 y su total en Y0 − 2.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if ((Estado & 4) != 0)
			p.Rectangulo(X0 - 3, Y0 - 3, X1 + 3, Y1 + 3, Ui.ColorJugador?.Invoke(Jugador, 0xc) ?? 0);
		int cx = (X1 + 1 + X0) / 2, cy = (short)((Y1 + 1 + Y0) / 2);
		p.SpriteEscalado(1, Datos.Nacion(Jugador), (short)cx, cy, 0x19, Jugador);
		p.SpriteEscalado(1, 8 + Datos.Comandante(Jugador), (short)cx, cy, 0x19, 6);
		int total = Datos.Total(Jugador);
		if (total == 0 || (total == Datos.Maximo && Ui.Intermitencia))
			return;
		var color = total < 0 ? Ui.Rojo : Ui.Azul;
		byte fuente = Ui.Fuentes?.Actual ?? 0;
		if (Resultado != 0)
			p.Texto((short)cx, Y0 - 10, Ui.Texto(Resultado), fuente, color, 0xb);
		p.Texto((short)cx, Y0 - 2, total.ToString(), fuente, color, 0xb);
	}

	/// <summary>vslot 0xf4 (FUN_0046390d): el cuaderno (su padre) pasa a la ficha de este jugador (su vslot 0x160 = FUN_004639c8).</summary>
	public override void Accion()
	{
		Traza(0xf4);
		(Padre as Cuaderno)?.ElegirFicha(Jugador);
	}
}

/// <summary>El cuaderno de la pantalla de fin ("ScorePanelObj", vtable 0x4b0a4c, FUN_0046352f): panel deslizante 0xa7 que entra desde
/// la izquierda (x = −0x280, desplazamiento 0x280, fondo 99) con la lista vertical 0x15 (0, 0x91; 0x230 × 0x10a) en +0xec, sus flechas
/// 0xb y 0xc en x = 0x230 (y 0x91 y 0x172, 0x14 × 0x32, sprites 100 y 0x66) y una ficha por campamento presente, centradas cada 0x3c.</summary>
public sealed class Cuaderno : SlidePanel
{
	readonly IDatosCuaderno datos;
	public readonly ScrollPanel Lista;  // +0xec
	public byte Jugador;                // +0x60
	public byte Fase;                   // +0x61
	public byte Nivel;                  // +0x62
	public uint ColorNivel;             // +0x64 (FUN_0045a7ba)
	public bool CuentaGanador, Derrotado; // +0x68, +0x69
	public int Territorio;              // +0xf8
	public int Total, Bono, PasoBono, Espera, F0;  // +0xf4, +0xfc, +0x100, +0x104, +0xf0
	public int UnidadesDestruidas, EdificiosDestruidos, UnidadesPerdidas, EdificiosPerdidos;   // +0x108, +0x10c, +0x110, +0x114
	public ushort TextoNivel;           // +0x118 (id del texto)
	public string FactorNivel = "";     // +0x11c (tabla 0x4c3ed8 + nivel·0x18)
	public byte EscalaRetrato = 50;     // DAT_004c36e4
	ConteoFin conteo;                   // el de la ficha elegida
	/// <summary>DAT_004d4290: el conteo saltado (primera tecla, FUN_00465714) o terminado; es de todo el cuaderno, no de la ficha.</summary>
	public bool Saltado;
	FilaCuaderno ultimaFila;            // +0xf0

	/// <summary>FUN_0046352f: el panel, la lista y sus flechas; el perfil pasa al registro del local; por cada campamento presente su resumen
	/// (FUN_00463ad6) y su ficha (FUN_0046373b) desde x = (640 − 0x3c · presentes) / 2; con máximo, el alta en el libro de cada presente
	/// que lo alcanzó; la ficha del local elegida (FUN_004639c8) y el temporizador (+0x104) en 1.</summary>
	public Cuaderno(Interfaz ui, IDatosCuaderno datos)
		: base(ui, 0xa7, -0x280, 0, 0x280, 0x1e0, 0x280, 0, 99)
	{
		this.datos = datos;
		Lista = new ScrollPanel(ui, 0x15, 0, 0x91, 0x230, 0x10a, 0, 0, true);
		Agregar(Lista);
		Agregar(new ScrollBtn(ui, Lista, 0xb, 0x230, 0x91, 0x14, 0x32, 100));
		Agregar(new ScrollBtn(ui, Lista, 0xc, 0x230, 0x172, 0x14, 0x32, 0x66));
		datos.PerfilAlLocal();
		var n = 0;
		for (var j = 0; j < 8; j++)
			if (datos.Presente(j))
				n++;
		var x = (n * -0x3c + 0x280) / 2;
		for (var j = 0; j < 8; j++)
			if (datos.Presente(j))
			{
				datos.Resumen(j);
				Agregar(new FichaJugador(ui, (byte)j, (short)x, datos.Derrotado(j), datos.Gano(j)) { Datos = datos });
				x += 0x3c;
			}

		if (datos.Maximo != 0)
			for (var j = 0; j < 8; j++)
				if (datos.Presente(j) && datos.Total(j) == datos.Maximo)
					datos.AltaLibro(j);
		ElegirFicha((byte)datos.Local);
		Espera = 1;
	}

	/// <summary>vslot 0x8 (FUN_00463735).</summary>
	public override string Nombre() { Traza(0x08); return "ScorePanelObj"; }

	/// <summary>FUN_004639c8: la ficha de <paramref name="j"/>: fase 1, el conteo a 0, la lista vacía y en su origen; ¿cuenta como ganador?
	/// (vslot 0x15c), ¿derrotado?, su territorio, su nivel con su color (FUN_0045a7ba), su texto (tabla 0x4c3ee4: 305–311, 892) y su factor.</summary>
	public void ElegirFicha(byte j)
	{
		Jugador = j;
		Fase = 1;
		PasoBono = F0 = Total = Bono = Espera = 0;
		UnidadesDestruidas = EdificiosDestruidos = UnidadesPerdidas = EdificiosPerdidos = 0;
		Lista.Direccion = Lista.Posicion = Lista.Tope = Lista.Velocidad = 0;
		Lista.Hijos.Clear();
		CuentaGanador = datos.CuentaComoGanador(j);
		Derrotado = datos.Derrotado(j);
		Territorio = datos.Territorio(j);
		Nivel = datos.Nivel(j);
		ColorNivel = Ui.ColoresDificultad[System.Math.Min((int)Nivel, 7)];
		TextoNivel = Nivel < 8 ? TextosNivel[Nivel] : (ushort)0;
		FactorNivel = Nivel < 8 ? Vista.TextoFlotante.Factor[Nivel, 0] : "";
		ultimaFila = null;
		conteo = datos.Conteo(j);
		if (conteo != null)
			conteo.AlAgregar = AgregarEntrada;
	}

	/// <summary>vslot 0x154 = FUN_00463f16: lo que la interfaz corre cada cuadro (<see cref="Contar"/>).</summary>
	public override void Deslizar() { Traza(0x154); Contar(); }

	/// <summary>FUN_00463f16 (vslot 0x154 → un tick): el panel se desliza (FUN_0047c750) y, en su lugar (vslot 0x70), el conteo avanza
	/// (Logica ConteoFin.Tick: Agregar = FUN_00463d31, cambio de fase = FUN_00463ec3, bono al total = FUN_00463ed1); sus contadores
	/// pasan al panel.</summary>
	public void Contar()
	{
		DeslizarSlide();
		if (conteo == null)
			return;
		if (Saltado)
			conteo.Saltar = true;
		conteo.Tick(PuedeDesactivarse());
		Saltado |= conteo.Saltar;
		Fase = (byte)conteo.Fase;
		Espera = conteo.Espera;
		Total = conteo.Total;
		Bono = conteo.Bono;
		PasoBono = conteo.PasoBono;
		UnidadesDestruidas = conteo.UnidadesDestruidas;
		UnidadesPerdidas = conteo.UnidadesPerdidas;
		EdificiosDestruidos = conteo.EdificiosDestruidos;
		EdificiosPerdidos = conteo.EdificiosPerdidos;
	}

	/// <summary>FUN_00463d31 (la parte del panel): la entrada se funde con la última fila (FilaCuaderno.Fundir, vslot 0x158) o abre una
	/// fila nueva 4 px bajo ella; la lista se desplaza para dejarla a la vista (tope = alto visible − alto del contenido; con el salto, de golpe).</summary>
	void AgregarEntrada(ConteoFin.Entrada e)
	{
		if (ultimaFila == null || !ultimaFila.Fundir(e.Cat, (byte)e.Sub, (byte)e.Victima, (short)e.Puntos, (byte)e.Nivel))
		{
			short y = ultimaFila != null ? (short)(ultimaFila.Y1 - Lista.Y0 + 4) : (short)0;
			ultimaFila = new FilaCuaderno(Ui, (byte)e.Cat, (byte)e.Sub, (byte)e.Victima, (short)e.Puntos, (byte)e.Nivel, y);
			Lista.Agregar(ultimaFila);
		}

		var tope = (short)(Lista.Hijos.Inicio.Sig.Valor.Y0 - ultimaFila.Y1 + 0x10a);
		if (tope < 0)
		{
			Lista.Tope = tope;
			if (conteo.Saltar)
				Lista.DireccionB8(0);
			else if (Lista.Y1 + 0x14 >= ultimaFila.Y0)
				Lista.DireccionB8(1);
		}
	}

	/// <summary>Tabla 0x4c3ee4 (u16 cada 0x18 B): el texto del nivel de la partida.</summary>
	public static readonly ushort[] TextosNivel = { 305, 306, 307, 308, 309, 310, 311, 892 };

	/// <summary>vslot 0x18 (FUN_00463ff2): como panel deslizante (FUN_0047c82b); los retratos del jugador (banco 1: su nación con su color y
	/// 8 + su comandante; escala DAT_004c36e4) en (X0 + 500, Y0 + 0x50); fuente 0xc, color del jugador (FUN_0046bb72, tono 8) y alineación
	/// 10: nombre, nación, rango y actitud desde (X0 + 0x1b8, Y0 + 0x32) cada 0xf; los rótulos en X0 + 0x91 (DAT_004d3cb0) y en X0 + 0x127;
	/// con alineación 9 los contadores en X0 + 0x96 y, salvo en la fase 1, el nivel y el resultado; el bono y el total en X0 + 300.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarDeslizante(p);
		short x = (short)X0, y = (short)Y0;
		p.SpriteEscalado(1, datos.Nacion(Jugador), (short)(x + 500), (short)(y + 0x50), EscalaRetrato, Jugador);
		p.SpriteEscalado(1, 8 + datos.Comandante(Jugador), (short)(x + 500), (short)(y + 0x50), EscalaRetrato, 6);
		string X(int id) => Ui.Texto((ushort)id);
		byte fuente = 0xc, alin = 10;
		var color = Ui.ColorJugador?.Invoke(Jugador, 8) ?? 0;
		void T(int dx, int dy, string t) => p.Texto((short)(x + dx), (short)(y + dy), t, fuente, color, alin);
		T(0x1b8, 0x32, datos.Nombre(Jugador));
		T(0x1b8, 0x41, X(0xe0 + datos.Nacion(Jugador)));
		T(0x1b8, 0x50, Titulo(datos.Rango(Jugador)));
		T(0x1b8, 0x5f, X(0x152 + datos.Ideologia(Jugador)));
		color = Ui.GrisOscuro;
		T(0x91, 0x32, X(0x26e));
		T(0x91, 0x41, X(0x26b));
		T(0x91, 0x50, X(0x26f));
		T(0x91, 0x5f, X(0x26d));
		if (Fase != 1)
		{
			T(0x91, 0x6e, X(0x267));
			if (!CuentaGanador)
				T(0x91, 0x7d, X(0x381));
			else
			{
				T(0x91, 0x7d, X(0x268));
				T(0x91, 0x8c, X(0x378));
			}
		}

		if (Bono != 0 && Fase != 0)
			T(0x127, 0x50, X(0x37b));
		T(0x127, 0x5f, X(0x37a));
		alin = 9;
		color = Ui.Azul; T(0x96, 0x32, UnidadesDestruidas.ToString());
		color = Ui.Rojo; T(0x96, 0x41, UnidadesPerdidas.ToString());
		color = Ui.Azul; T(0x96, 0x50, EdificiosDestruidos.ToString());
		color = Ui.Rojo; T(0x96, 0x5f, EdificiosPerdidos.ToString());
		if (Fase != 1)
		{
			color = ColorNivel;
			T(0x96, 0x6e, X(TextoNivel));
			if (!CuentaGanador)
			{
				color = Ui.Rojo;
				string r = null;
				if (Derrotado)
					r = X(0x2a8);
				else if (Jugador == datos.Local)
					r = (datos.Banderas35a & 0x20) == 0 ? X(0x379) : (datos.Banderas35a & 0x200) != 0 ? X(0x380) : null;
				if (r != null)
					T(0x96, 0x7d, r);
			}
			else
			{
				T(0x96, 0x7d, FactorNivel);
				T(0x96, 0x8c, datos.Territorio(Jugador).ToString());
			}
		}

		if (Bono != 0 && Fase != 0)
		{
			color = Bono < 0 ? Ui.Rojo : Ui.Azul;
			T(300, 0x50, Bono.ToString());
		}

		color = Total < 0 ? Ui.Rojo : Ui.Azul;
		T(300, 0x5f, Total.ToString());
	}

	/// <summary>FUN_0045d8b1: título del rango (0–17 → texto 0x140 + r; 18–20 → 0x3de + r; si no «???rank???»).</summary>
	string Titulo(byte r) => r < 0x12 ? Ui.Texto((ushort)(0x140 + r)) : r < 0x15 ? Ui.Texto((ushort)(0x3de + r)) : "???rank???";
}

/// <summary>Una sub-línea de una fila del cuaderno (vtable 0x4b07b8): Win 0xa8 en (0x82, y) de 400 de ancho con la víctima
/// (+0x50), sus puntos (+0x54), la lista de marcas (+0x40: el nivel de cada evento), la marca (+0x58, sprite del banco 4) con su ancho + 1
/// (+0x5c) y su alto + 2 (+0x5e), y el cursor (+0x60) donde va la siguiente; el alto es el de una marca.</summary>
public sealed class SubLineaCuaderno : Win
{
	public readonly byte Victima;                  // +0x50
	public int Puntos;                             // +0x54
	public readonly System.Collections.Generic.List<byte> Marcas = new();   // +0x40
	public readonly ushort Marca;                  // +0x58
	public readonly short AnchoMarca, AltoMarca;   // +0x5c, +0x5e
	public short Cursor;                           // +0x60

	// FUN_00462ea1: constructor de SubLineaCuaderno
	public SubLineaCuaderno(Interfaz ui, byte victima, short puntos, byte nivel, short n, short y, ushort marca)
		: base(ui, 0xa8, 0x82, y, 400, 0, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Victima = victima;
		Marca = marca;
		var (w, h) = ui.Tam4(marca);
		AnchoMarca = (short)(w + 1);
		AltoMarca = (short)(h + 2);
		Cursor = (short)(AnchoMarca / 2 + X0);
		Y1 = (short)(Y0 + AltoMarca - 1);
		Sumar(victima, puntos, nivel, n);
	}

	/// <summary>vslot 0x134 (FUN_00462fa9): si es la misma víctima, <paramref name="n"/> marcas de ese nivel (cada una avanza el cursor un
	/// ancho de marca y 10 más salvo el nivel 3; al pasarse del borde derecho vuelve al principio una marca más abajo) y suma los puntos.</summary>
	public bool Sumar(byte victima, short puntos, byte nivel, short n)
	{
		Traza(0x134);
		if (victima != Victima)
			return false;
		short medio = (short)(AnchoMarca / 2);
		for (int k = 0; k < (ushort)n; k++)
		{
			Marcas.Add(nivel);
			Cursor += AnchoMarca;
			if (nivel != 3)
				Cursor += 10;
			if (X1 < Cursor + medio)
			{
				Cursor = (short)(X0 + medio);
				Y1 += AltoMarca;
			}
		}
		Puntos += puntos;
		return true;
	}

	/// <summary>vslot 0x18 (FUN_0046304a): fuente 1, alineación 0xe: los puntos en azul (rojo si son negativos) en X0 − 0x14 y, en el color
	/// de la víctima (FUN_0046bb72, tono 10), su cuenta en X0 − 5, a media altura de la primera marca; luego con alineación 0xf cada marca
	/// (sprite con el color de la víctima) y, salvo el nivel 3, su factor (tabla 0x4c3ed8 + nivel·0x18, la de los negativos con puntos
	/// negativos) en el mismo color de los puntos, 10 px más; al pasarse del borde derecho sigue una marca más abajo.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		short medio = (short)(AnchoMarca / 2);
		short cy = (short)(AltoMarca / 2 + Y0);
		var colorPuntos = Puntos < 0 ? Ui.Rojo : Ui.Azul;
		p.Texto(X0 - 0x14, cy, Puntos.ToString(), 1, colorPuntos, 0xe);
		p.Texto(X0 - 5, cy, Marcas.Count.ToString(), 1, Ui.ColorJugador?.Invoke(Victima, 10) ?? 0, 0xe);
		short x = (short)(medio + X0);
		foreach (var b in Marcas)
		{
			p.Sprite(Marca, x, cy, Victima);
			if (b != 3)
			{
				p.Texto(medio + 5 + x, cy, Vista.TextoFlotante.Factor[b, Puntos < 0 ? 1 : 0], 1, colorPuntos, 0xf);
				x += 10;
			}
			x += AnchoMarca;
			if (X1 < x + medio)
			{
				x = (short)(medio + X0);
				cy += AltoMarca;
			}
		}
	}
}

/// <summary>Una fila del cuaderno (vtable 0x4b08f0, FUN_004631be): Panel 0xa8 en (10, y) de 0x208 de ancho (+0x12 |= 8) con la categoría
/// (+0x50), el subtipo (+0x51), su icono (+0x52), la marca de sus sub-líneas (+0x54) y su texto (+0x56) (Logica ConteoFin.Pieza); su alto
/// es el del icono + 10; luego funde la primera entrada (FUN_0046340f).</summary>
public sealed class FilaCuaderno : Panel
{
	public readonly byte Categoria, Subtipo;          // +0x50, +0x51
	public readonly ushort Icono, Marca, TextoFila;   // +0x52, +0x54, +0x56

	public FilaCuaderno(Interfaz ui, byte categoria, byte subtipo, byte victima, short puntos, byte nivel, short y)
		: base(ui, 0xa8, 10, y, 0x208, 0, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
	{
		Estado |= 8;
		Categoria = categoria;
		var (icono, marca, texto) = Logica.Puntuacion.ConteoFin.Pieza(categoria, subtipo);
		(Icono, Marca, TextoFila) = ((ushort)icono, (ushort)marca, (ushort)texto);
		Subtipo = categoria is 8 or 9 ? (byte)0 : subtipo;
		Y1 += (short)(ui.Tam4(Icono).Alto + 10);
		// en una categoría sin pieza el exe funde la primera entrada con categoría, subtipo y puntos en 0 (no cuaja salvo la categoría 0)
		if (categoria is 2 or 4 or 8 or 9 or (>= 0xb and <= 0x15))
			Fundir(categoria, subtipo, victima, puntos, nivel);
		else
			Fundir(0, 0, victima, 0, nivel);
	}

	/// <summary>FUN_0046340f: misma categoría y (salvo en las 8 y 9, que cuentan <paramref name="subtipo"/> marcas) mismo subtipo: suma a la
	/// última sub-línea si es la misma víctima o agrega una (vslot 0x154); la fila crece hasta el borde de abajo de la sub-línea.</summary>
	public bool Fundir(int categoria, byte subtipo, byte victima, short puntos, byte nivel)
	{
		if (categoria != Categoria || (subtipo != Subtipo && categoria != 9 && categoria != 8))
			return false;
		short n = (short)(categoria is 8 or 9 ? subtipo : 1);
		var ultima = Hijos.Cuenta != 0 ? Hijos.Fin.Ant.Valor as SubLineaCuaderno : null;
		if (ultima == null || !ultima.Sumar(victima, puntos, nivel, n))
			ultima = AgregarSubLinea(victima, puntos, nivel, n, ultima);
		if (Y1 < ultima.Y1)
			Y1 = ultima.Y1;
		return true;
	}

	/// <summary>vslot 0x154 (FUN_004633b5): una sub-línea nueva bajo la última (2 px más abajo; arriba si no hay), con la marca de la fila.</summary>
	public SubLineaCuaderno AgregarSubLinea(byte victima, short puntos, byte nivel, short n, SubLineaCuaderno ultima)
	{
		Traza(0x154);
		short y = ultima != null ? (short)(ultima.Y1 - Y0 + 2) : (short)0;
		var s = new SubLineaCuaderno(Ui, victima, puntos, nivel, n, y, Marca);
		Agregar(s);
		return s;
	}

	/// <summary>vslot 0x18 (FUN_004634b7): como panel (fondo e hijos), su icono a (X0 + 0x3c, Y0 + (alto del icono + 4) / 2) y su texto
	/// debajo, en (X0 + 0x3c, Y0 + alto + 5), fuente 9, alineación 0xf, en el gris oscuro DAT_004d3cb0.</summary>
	public override void Dibujar(IPintor p)
	{
		base.Dibujar(p);
		short h = Ui.Tam4(Icono).Alto;
		p.Sprite(Icono, X0 + 0x3c, (h + 4) / 2 + Y0, 6);
		p.Texto(X0 + 0x3c, (ushort)(Y0 + h) + 5, Ui.Texto(TextoFila), 9, Ui.GrisOscuro, 0xf);
	}
}
