using System.Collections.Generic;
using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Logica.Reloj;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Una citación de la carrera (lista DAT_004d40c8, 0x20 B: puntos, segundos de la fecha, texto de 20 bytes, siguiente en +0x1c).</summary>
public readonly record struct Citacion(int Puntos, uint Fecha, string Texto);

/// <summary>Tarjeta de una citación ("MedalObj", vtable 0x4af388, 0x64 B): Win id 0xaa con la medalla del grado
/// (+0x40 = 0x32 + grado FUN_004625b9), la cinta del texto (+0x42 = FUN_0045d9e8 & 0xff) y las estrellas (+0x44 = 0x44 + FUN_004625d0),
/// el renglón del texto (+0x46), puntos (+0x48), fecha (+0x4c), escala (+0x50) y texto (+0x51).</summary>
public sealed class MedalObj : Win
{
	public ushort SpriteGrado, SpriteCinta, SpriteEstrellas; // +0x40, +0x42, +0x44
	public short Renglon;                                    // +0x46
	public int Puntos;                                       // +0x48
	public uint Fecha;                                       // +0x4c
	public byte Escala;                                      // +0x50
	public string Texto;                                     // +0x51

	// FUN_0045de6a: constructor de MedalObj
	public MedalObj(Interfaz ui, short x, short y, short ancho, short alto, short renglon, bool desplazado, byte escala, Citacion c)
		: base(ui, 0xaa, x, y, ancho, alto, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		SpriteGrado = (ushort)(Carrera.Grado(c.Puntos) + 0x32);
		SpriteEstrellas = (ushort)((Carrera.Estrellas(c.Puntos) & 0xff) + 0x44);
		Puntos = c.Puntos; Fecha = c.Fecha; Texto = c.Texto;
		SpriteCinta = (ushort)(MaquetaDocumento.Cinta(c.Texto) & 0xff);
		Renglon = desplazado ? (short)(renglon + 6) : renglon;
		Escala = escala;
	}

	/// <summary>vslot 0x8 (FUN_0045df0f).</summary>
	public override string Nombre() { Traza(0x08); return "MedalObj"; }

	/// <summary>vslot 0x18 (FUN_0045df15): en su centro la cinta, las estrellas y la medalla del paquete medals a su escala; debajo,
	/// desde Y0 + renglón, el texto en blanco, los puntos en verde y, si hay, la fecha en blanco (contorno, alineación 7, fuente 1,
	/// renglones de 7 px).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int cx = CentroX();
		short cy = (short)CentroY();
		p.SpriteEscalado(0, SpriteCinta, (short)cx, cy, Escala, 6);
		p.SpriteEscalado(0, SpriteEstrellas, (short)cx, cy, Escala, 6);
		p.SpriteEscalado(0, SpriteGrado, (short)cx, cy, Escala, 6);
		short y = (short)(Y0 + Renglon);
		p.TextoBoton(cx, y, Texto, Ui.Blanco, 7, 1);
		p.TextoBoton(cx, (short)(y + 7), Puntos.ToString(), Ui.Verde, 7, 1);
		if (Fecha != 0)
			p.TextoBoton(cx, (short)(y + 0xe), Tiempo.Texto(Fecha), Ui.Blanco, 7, 1);
	}
}

/// <summary>Las citaciones de la carrera en tarjetas (ScrollPanel id 0xab de 0x104×0x78 en (0, 0xf5), eje y, vtable 0x4af21c = la de
/// ScrollPanel; ~FUN_0045dcf2).</summary>
public sealed class Medallero : ScrollPanel
{
	/// <summary>Columnas y escala por nivel de zoom DAT_004d3605 (tabla 0x4c36d8).</summary>
	public static readonly (byte Columnas, byte Escala)[] PorZoom = { (4, 100), (6, 75), (8, 50) };

	// FUN_0045dcf2: constructor de Medallero
	public Medallero(Interfaz ui, IReadOnlyList<Citacion> citaciones) : base(ui, 0xab, 0, 0xf5, 0x104, 0x78, 0, 0, true)
	{
		Rellenar(citaciones);
	}

	/// <summary>FUN_0045dd23: deja la lista en su origen (dirección, velocidad, posición, destino y tope a 0), destruye las tarjetas y las
	/// vuelve a armar al zoom vigente: ancho escala·0x5e/100, alto escala·0x78/100, avanzando (0x104 − ancho)/(columnas − 1) y bajando
	/// de renglón cuando la siguiente no cabe; el renglón del texto es escala·2/100, más 6 en tarjetas alternas. Si las filas pasan de
	/// 0x78 y quedan más, el tope es lo que sobra (negativo).</summary>
	public void Rellenar(IReadOnlyList<Citacion> citaciones)
	{
		Direccion = 0; Velocidad = 0; Posicion = 0; Destino = 0; Tope = 0;
		Hijos.Cursor = Hijos.Inicio.Sig;
		while (Hijos.Cuenta != 0)
			Hijos.Baja()?.Destruir();
		int x = 0, y = 0;
		var (columnas, escala) = PorZoom[Ui.Zoom];
		int ancho = escala * 0x5e / 100, alto = escala * 0x78 / 100;
		int visible = (short)X1 - (short)X0 + 1;
		bool desplazado = false;
		for (int i = 0; i < citaciones.Count; i++)
		{
			AgregarAntes(new MedalObj(Ui, (short)x, (short)y, (short)ancho, (short)alto, (short)(escala * 2 / 100), desplazado, escala, citaciones[i]));
			x += (0x104 - ancho) / (columnas - 1);
			desplazado = !desplazado;
			if (visible < ancho + x)
			{
				y += alto;
				int sobra = 0x78 - alto - y;
				if (sobra < 0 && i + 1 < citaciones.Count) Tope = sobra;
				x = 0;
			}
		}
	}
}

/// <summary>La ficha personal de la carrera ("PapersObj", vtable 0x4aef84): SlidePanel de 0x104×0x17a con fondo 0x3c,
/// estilo | 0x400, que lee el perfil del jugador (0x4d4062…0x4d40c8 = PerfilApf). Creada sin armar nace oculta; armada (vslot 0x15c)
/// lleva el medallero, sus dos flechas y los botones de zoom.</summary>
public sealed class PapersObj : SlidePanel
{
	public PerfilApf Perfil;
	/// <summary>FUN_0045cf95: la fecha de liberación del perfil (DiploFecha 3–5) aún no llega (mktime contra time()): por omisión la del perfil
	/// contra el reloj del sistema (<see cref="Logica.Puntuacion.Prision"/>); las pruebas la sustituyen.</summary>
	public System.Func<bool> EnPrision;
	/// <summary>DAT_004c36e4: escala del retrato.</summary>
	public byte EscalaRetrato = 50;

	// FUN_0045da16: constructor de PapersObj
	public PapersObj(Interfaz ui, PerfilApf perfil, ushort id, short x, short y, short dx, short dy, bool armar)
		: base(ui, id, x, y, 0x104, 0x17a, dx, dy, 0x3c)
	{
		Perfil = perfil;
		EnPrision = () => Logica.Puntuacion.Prision.EnPrision(Perfil);
		Estilo |= 0x400;
		if (!armar) Estado |= 0x10;
		else ArmarSinTraza();
	}

	/// <summary>Las citaciones del perfil para el medallero.</summary>
	public List<Citacion> Citaciones()
	{
		var l = new List<Citacion>();
		foreach (var (puntos, segundos, ciudad) in Perfil.Citaciones)
		{
			int n = System.Array.IndexOf(ciudad, (byte)0);
			l.Add(new Citacion((int)puntos, segundos, System.Text.Encoding.Latin1.GetString(ciudad, 0, n < 0 ? ciudad.Length : n)));
		}
		return l;
	}

	/// <summary>vslot 0x8 (FUN_00460c69).</summary>
	public override string Nombre() { Traza(0x08); return "PapersObj"; }

	/// <summary>vslot 0x84 (FUN_00460c6f): al volver a reposo se marca (estado 1) para que la quiten.</summary>
	public override void AlLlegarReposo() { Traza(0x84); Estado |= 1; }

	/// <summary>vslot 0x15c (FUN_0045da60).</summary>
	public void Armar() { Traza(0x15c); ArmarSinTraza(); }
	public override void Vslot15c(int arg) => Armar();

	/// <summary>FUN_0045da60: con citaciones, el medallero 0xab (nuevo y dado de alta, o rellenado), las flechas 0xb (0xef, 0xf7) y 0xc
	/// (0xef, 0x159) de 0x14×0x15 con sprites 0x65/0x67 (nuevas y dadas de alta, o reapuntadas al medallero) y los botones de zoom 0x19
	/// y 0x1a si faltan.</summary>
	void ArmarSinTraza()
	{
		var cit = Citaciones();
		if (cit.Count == 0) return;
		var m = Buscar(0xab) as Medallero;
		if (m == null) { m = new Medallero(Ui, cit); Agregar(m); }
		else m.Rellenar(cit);
		foreach (var (id, y, sprite) in new (ushort, short, ushort)[] { (0xb, 0xf7, 0x65), (0xc, 0x159, 0x67) })
		{
			if (Buscar(id) is ScrollBtn f) f.PonerObjetivo(m);
			else Agregar(new ScrollBtn(Ui, m, id, 0xef, y, 0x14, 0x15, sprite));
		}
		if (Buscar(0x19) == null) Agregar(new ZoomButton(Ui, 0x19, 0xd2) { AlCambiar = Armar });   // su 0x15c del padre
		if (Buscar(0x1a) == null) Agregar(new ZoomButton(Ui, 0x1a, 0xe6) { AlCambiar = Armar });
	}

	/// <summary>vslot 0x18 (FUN_0045e0b3): avanza; el fondo; el galón del rango (paquete medals, sin escalar) en (X0 + 0xc3, Y0 + 0xaf);
	/// los rótulos (fuente 1, DAT_004d39a4, alineación 10 y luego 9); los valores (fuente 0xb, DAT_004d3cb0, alineación 9; la 10 cambia
	/// a fuente 10): nombre, actitud, color, nombres de las unidades, rango y total, reputación, ego/sabiduría/lealtad, faltas y tiempo de
	/// juego; con retrato (&lt; 0x1c) su marco, el fondo blanco, la cara y, en prisión, la reja con «Free on» y la fecha en rojo, si no los
	/// dos tornillos 0x43; la bandera de la actitud con el color del equipo; y lo de Panel.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Deslizar();
		short x = (short)X0, y = (short)Y0;
		p.Sprite(SpriteFondo, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, 6);
		var b = Perfil.Bytes6;
		p.SpritePaquete(0, MaquetaDocumento.Galon(b[4]), x + 0xc3, y + 0xaf, 6);
		void T(int dx, int dy, string t, byte f, uint c, byte a) => p.Texto((short)(x + dx), (short)(y + dy), t, f, c, a);
		string X(int id) => Ui.Texto((ushort)id);
		uint rot = Ui.Rotulos, val = Ui.GrisOscuro;
		foreach (var (dx, dy, id) in new[] { (0xfd, 0x25, 0x129), (0xfd, 0x3b, 0x12a), (0xfd, 0x51, 0x12b), (0xfd, 0x67, 0x12c), (0xfd, 0x80, 0x12d),
			(0x7c, 0xb3, 0x12e), (0x7c, 0xcd, 0x2f0), (0x7c, 0xd9, 0x2f1), (0x7c, 0xe5, 0x2f2), (0xa0, 0xe5, 0x2f3), (0xc8, 0xe5, 0x2f4), (0xf0, 0xe5, 0x2f5) })
			T(dx, dy, X(id), 1, rot, 10);
		T(5, 0xf3, X(0x12f), 1, rot, 9);
		T(0x87, 0xcd, X(0x2f6), 1, rot, 9);
		T(5, 0xcd, X(System.Math.Clamp(Perfil.Generosidad + 0x160, 0x15d, 0x163)), 0xb, val, 9);
		T(5, 0xd9, X(System.Math.Clamp(Perfil.Valentia + 0x167, 0x164, 0x16a)), 0xb, val, 9);
		T(5, 0xe5, X(System.Math.Clamp(Perfil.Lealtad + 0x16e, 0x16b, 0x171)), 0xb, val, 9);
		T(0x87, 0x25, Cadena(Perfil.Jugador), 0xb, val, 9);
		if (Perfil.Amonestaciones != 0) T(0xa2, 0xe5, Perfil.Amonestaciones.ToString(), 0xb, val, 9);
		if (Perfil.Degradaciones != 0) T(0xca, 0xe5, Perfil.Degradaciones.ToString(), 0xb, val, 9);
		if (Perfil.Prisiones != 0) T(0xf2, 0xe5, Perfil.Prisiones.ToString(), 0xb, val, 9);
		T(0x87, 0xd9, Tiempo.Texto(Perfil.Acumulado), 0xb, val, 9);
		T(5, 0xb3, X(0x152 + b[5]), 10, val, 9);
		T(5, 0xc1, Perfil.Reputacion.ToString(), 10, val, 9);
		T(0x87, 0x80, Titulo(b[4]), 10, val, 9);
		T(0x87, 0x8f, ((int)Perfil.Total).ToString(), 10, val, 9);
		if (b[1] < 5) T(0x87, 0x3b, X(0xe0 + b[1]), 0xb, val, 9);
		if (b[0] < 8) T(0x87, 0x51, X(0x138 + b[0]), 0xb, val, 9);
		if (Perfil.Nacionalidad[0] != 0) T(0x87, 0x67, Cadena(Perfil.Nacionalidad), 0xb, val, 9);
		if (b[2] < 0x1c)
		{
			Recuadro(p, x + 6, y + 0x17, x + 0x7b, y + 0xa4, Ui.Blanco - 2);
			p.Rectangulo(X0 + 7, Y0 + 0x18, X0 + 0x7a, Y0 + 0xa3, Ui.Blanco);
			short rx = (short)(x + 0x41), ry = (short)(y + 0x5e);
			p.SpriteEscalado(1, 6, rx, ry, EscalaRetrato, 6);
			p.SpriteEscalado(1, 8 + b[2], rx, ry, EscalaRetrato, 6);
			if (EnPrision())
			{
				p.SpriteEscalado(1, 7, rx, ry, EscalaRetrato, 6);
				var f = Perfil.DiploFecha;
				string fecha = Carrera.Fecha((Carrera.Idioma)Ui.IdiomaActual, f[3], X(0x27e + f[4]), f[5] + 0x76c);
				p.Texto(rx, (short)(y + 0x21), $"{X(0x28a)} {fecha}", 1, Ui.Rojo, 0xb);
			}
			else
			{
				p.Sprite(0x43, X0 + 0x12, Y0 + 0x9a, 6);
				p.Sprite(0x43, X0 + 0x70, Y0 + 0x22, 6);
			}
		}
		if (b[1] < 5) p.Sprite(0x4a + b[1], X0 + 0x62, Y0 + 0x87, b[0] < 8 ? b[0] : (byte)8);
		DibujarFondo(p);
		DibujarHijos(p);
	}

	static string Cadena(byte[] b)
	{
		int n = System.Array.IndexOf(b, (byte)0);
		return System.Text.Encoding.Latin1.GetString(b, 0, n < 0 ? b.Length : n);
	}

	string Titulo(byte r) => TituloRango(Ui, r);

	/// <summary>FUN_0045d8b1: título del rango (0–17 → texto 0x140 + r; 18–20 → 0x3de + r; si no «???rank???»).</summary>
	public static string TituloRango(Interfaz ui, byte r) =>
		r < 0x12 ? ui.Texto((ushort)(0x140 + r)) : r < 0x15 ? ui.Texto((ushort)(0x3de + r)) : "???rank???";
}
