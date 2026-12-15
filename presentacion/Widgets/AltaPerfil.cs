using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Retrato de un comandante ("FaceObj", vtable 0x4af880): Win 0x85 de 0x66×0x7a en (0x10 + 0x78·i, 0), estilo 0x400,
/// con su índice (+0x40) y la ayuda 0x177 + su dominio (tabla 0x4c35f0).</summary>
public sealed class FaceObj : Win
{
	public readonly short Indice; // +0x40
	/// <summary>DAT_004c36e4: escala del retrato.</summary>
	public byte EscalaRetrato = 50;
	readonly IPantallaPerfiles datos;

	// FUN_0045f278: constructor de FaceObj
	public FaceObj(Interfaz ui, IPantallaPerfiles d, short i)
		: base(ui, 0x85, (short)(i * 0x78 + 0x10), 0, 0x66, 0x7a, 0x400, (ushort)(Experiencia.Comandante(i).Dominio + 0x177), 6,
			ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Indice = i; datos = d;
	}

	/// <summary>vslot 0x8 (FUN_0045f2e5).</summary>
	public override string Nombre() { Traza(0x08); return "FaceObj"; }

	/// <summary>vslot 0x18 (FUN_0045f2eb): en su centro (0x30, 0x34) el marco (retratos, cuadro 6) y el retrato 8 + i, escalados.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int x = CentroX(), y = CentroY();
		p.SpriteEscalado(1, 6, x, y, EscalaRetrato, 6);
		p.SpriteEscalado(1, 8 + Indice, x, y, EscalaRetrato, 6);
	}

	/// <summary>vslot 0xf4 (FUN_0045f341): el comandante del perfil (+0x72) es éste y, si está el botón 0x13, pasa a las alineaciones
	/// (texto 0x18) con la voz 0x1db.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		datos.Perfil.Bytes6[2] = (byte)Indice;
		if (Ui.BuscarId(0x13) is Button b)
		{
			b.AlPulsar = _ => AltaPerfil.AlineacionesA(Ui, datos);
			b.Texto = 0x18;
			AltaPerfil.Voz(Ui, datos, 0x1db, 300);
		}
	}

	/// <summary>vslot 0xf8 (FUN_0045f374): «%s\rweapon %+i\rarmor %+i» con el texto de su ayuda y sus niveles ofensivo y defensivo.</summary>
	public override void MostrarAyuda()
	{
		Traza(0xf8);
		Ui.MostrarAyudaTexto(Experiencia.TextoComandante(Ui.Texto(Ayuda), Indice));
	}
}

/// <summary>Alineación ("AlignObj", vtable 0x4af724): SlidePanel 0x75 + i de 0x41×0x6d en (0x14 + 0x44·i, y) que entra dy,
/// fondo 0x45 + i, estilo | 0x400, ayuda 0x172 + i.</summary>
public sealed class AlignObj : SlidePanel
{
	readonly IPantallaPerfiles datos;

	// FUN_0045ee70: constructor de AlignObj
	public AlignObj(Interfaz ui, IPantallaPerfiles d, byte i, short y, short dy)
		: base(ui, (ushort)(i + 0x75), (short)(i * 0x44 + 0x14), y, 0x41, 0x6d, 0, dy, (ushort)(i + 0x45))
	{
		Estilo |= 0x400;
		Ayuda = (ushort)(i + 0x172);
		datos = d;
	}

	/// <summary>vslot 0x8 (FUN_0045eeb9).</summary>
	public override string Nombre() { Traza(0x08); return "AlignObj"; }

	/// <summary>vslot 0x18 (FUN_0045eebf): avanza (0x154) y pinta su sprite de fondo en su centro con el color del perfil (+0x70, hasta 8).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		Deslizar();
		byte c = datos.Perfil.Bytes6[0] < 8 ? datos.Perfil.Bytes6[0] : (byte)8;
		p.Sprite(SpriteFondo, (X1 + 1 + X0) / 2, (Y1 + 1 + Y0) / 2, c);
	}

	/// <summary>vslot 0xf4 (FUN_0045ef28): la alineación del perfil (+0x71) es la de su sprite y, si está el botón 0x13, pasa a los colores
	/// (texto 0x18) con la voz 0x1db.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		datos.Perfil.Bytes6[1] = (byte)(SpriteFondo - 0x45);
		if (Ui.BuscarId(0x13) is Button b)
		{
			b.AlPulsar = _ => AltaPerfil.ColoresA(Ui, datos);
			b.Texto = 0x18;
			AltaPerfil.Voz(Ui, datos, 0x1db, 300);
		}
	}
}

/// <summary>Color del jugador ("ColorObj", vtable 0x4af5f0): Win 6 de 0x20×0x20 en (0x2d·i, 0), estilo 0x400, con su
/// color (+0x40).</summary>
public sealed class ColorObj : Win
{
	public readonly byte Color; // +0x40
	readonly IPantallaPerfiles datos;

	// FUN_0045eceb: constructor de ColorObj
	public ColorObj(Interfaz ui, IPantallaPerfiles d, byte i)
		: base(ui, 6, (short)(i * 0x2d), 0, 0x20, 0x20, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Color = i; datos = d;
	}

	/// <summary>vslot 0x8 (FUN_0045ed3e).</summary>
	public override string Nombre() { Traza(0x08); return "ColorObj"; }

	/// <summary>vslot 0x18 (FUN_0045ed44): la bandera (sprite 0x44) en su color, en su centro (un píxel abajo y a la derecha si está hundido).</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int x = (X1 + 1 + X0) / 2, y = (Y1 + 1 + Y0) / 2;
		if ((Estado & 0x20) != 0) { x++; y++; }
		p.Sprite(0x44, (short)x, (short)y, Color);
	}

	/// <summary>vslot 0xf4 (FUN_0045ed93): el color del perfil (+0x70) es éste y, si está el botón 0x13, pasa a las naciones (texto 0x18) con
	/// la voz 0x1db.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		datos.Perfil.Bytes6[0] = Color;
		if (Ui.BuscarId(0x13) is Button b)
		{
			b.AlPulsar = _ => AltaPerfil.NacionesA(Ui, datos);
			b.Texto = 0x18;
			AltaPerfil.Voz(Ui, datos, 0x1db, 300);
		}
	}
}

/// <summary>Nación con diez nombres de su base ("NameCatObj", vtable 0x4af4bc): Win 6 de 0x55×0x7a en (10 + 0x5a·i, 0),
/// estilo 0x400, con la nación (+0x40), diez nombres sorteados (+0x42, ~FUN_0044331a) y los colores de la cabecera (+0x58) y del cuerpo
/// (+0x5c).</summary>
public sealed class NameCatObj : Win
{
	public readonly byte Nacion;                   // +0x40
	public readonly ushort[] Nombres = new ushort[10]; // +0x42
	public readonly uint Cabecera, Cuerpo;         // +0x58, +0x5c
	readonly IPantallaPerfiles datos;

	// FUN_0045e9a7: constructor de NameCatObj
	public NameCatObj(Interfaz ui, IPantallaPerfiles d, byte i)
		: base(ui, 6, (short)(i * 0x5a + 10), 0, 0x55, 0x7a, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Nacion = i; datos = d;
		Cabecera = 0x8e7251; // FUN_0045a74d(0x8e, 0x72, 0x51)
		Cuerpo = 0x7e4415;   // FUN_0045a74d(0x7e, 0x44, 0x15)
		for (int k = 0; k < 10; k++) Nombres[k] = d.SortearNombre(i);
	}

	/// <summary>vslot 0x8 (FUN_0045ea37).</summary>
	public override string Nombre() { Traza(0x08); return "NameCatObj"; }

	/// <summary>vslot 0x18 (FUN_0045ea3d): cabecera de 0xf de alto, una línea blanca y el cuerpo; el nombre de la nación en la fuente 7 y
	/// debajo sus diez nombres en la 6, centrados, de 10 en 10.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		p.Rectangulo(X0, Y0, X1, Y0 + 0xe, Cabecera);
		p.Horizontal(X0, Y0 + 0xf, X1, Ui.Blanco);
		p.Rectangulo(X0, Y0 + 0x10, X1, Y1, Cuerpo);
		int x = (X1 + 1 + X0) / 2;
		p.TextoAlineado(x, (short)(Y0 + 2), datos.Naciones[Nacion], Ui.Blanco, 7, 7);
		for (int k = 0; k < 10; k++)
			p.TextoAlineado(x, (short)(k * 10 + Y0 + 0x12), datos.NombreDe(Nacion, Nombres[k]), Ui.Blanco, 7, 6);
	}

	/// <summary>vslot 0xf4 (FUN_0045eb33): la nación del perfil (+0x73) y su nacionalidad son éstas y, si está el botón 0x13, pasa a terminar
	/// (texto 0x19) con la voz 0x1db.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		datos.Perfil.Bytes6[3] = Nacion;
		AltaPerfil.Copiar(datos.Perfil.Nacionalidad, datos.Naciones[Nacion]);
		if (Ui.BuscarId(0x13) is Button b)
		{
			b.AlPulsar = _ => AltaPerfil.Terminar(Ui, datos);
			b.Texto = 0x19;
			AltaPerfil.Voz(Ui, datos, 0x1db, 300);
		}
	}
}

/// <summary>Tecla del teclado en pantalla del nombre ("KeyObj", vtable 0x4afae8): Win 6, estilo 0x400, con su código (+0x40: carácter, o
/// 0x101 espacio, 0x105 borrar, 0x11d mayúsculas momentáneas, 0x120 bloqueo de mayúsculas) y su sprite (+0x42).</summary>
public sealed class KeyObj : Win
{
	public readonly ushort Codigo;      // +0x40
	public readonly ushort SpriteTecla; // +0x42

	public KeyObj(Interfaz ui, short x, short y, short ancho, short alto, ushort codigo, ushort sprite)
		: base(ui, 6, x, y, ancho, alto, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Codigo = codigo; SpriteTecla = sprite;
	}

	bool Minusculas => !(Ui.Teclado?.Mayusculas ?? false); // FUN_0042baaf

	/// <summary>vslot 0x8 (FUN_0045fcc6).</summary>
	public override string Nombre() { Traza(0x08); return "KeyObj"; }

	/// <summary>vslot 0x18 (FUN_0045fccc): su sprite en su centro (un píxel abajo y a la derecha si está hundida); un carácter (código
	/// &lt; 0x101) encima en fuente 4, blanco, alineación 0xf (+0x20 y 2 px arriba con FUN_0042baaf); borrar, mayúsculas (hundida, enciende
	/// las mayúsculas momentáneas 3) y bloqueo llevan su sprite 0x51, 0x52 o 0x53.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int x = CentroX(), y = CentroY();
		bool hundida = (Estado & 0x20) != 0;
		if (hundida) { x++; y++; }
		p.Sprite(SpriteTecla, x, y, 6);
		short c = (short)Codigo;
		if (c < 0x101)
		{
			byte ch = (byte)c;
			if (Minusculas) { ch += 0x20; y -= 2; }
			p.TextoAlineado(x, y, System.Text.Encoding.Latin1.GetString(new[] { ch }), Ui.Blanco, 0xf, 4);
			return;
		}
		int sprite;
		if (c == 0x105) sprite = 0x51;
		else if (c == 0x11d)
		{
			if (hundida && Ui.Teclado != null) Ui.Teclado.Banderas |= 3;
			sprite = 0x52;
		}
		else if (c == 0x120) sprite = 0x53;
		else return;
		p.Sprite(sprite, x, y, 6);
	}

	/// <summary>vslot 0xe0 (FUN_0045fdd4): su sonido al pulsarla.</summary>
	public override ushort Sonido() { Traza(0xe0); return 2; }

	/// <summary>vslot 0xf4 (FUN_0045fdd9): un carácter pasa a la tecla del cuadro (DAT_004bb36c, +0x20 con FUN_0042baaf); el espacio da 0x20;
	/// 0x11d apaga las mayúsculas momentáneas y 0x120 cambia el bloqueo (DAT_004c93f8); borrar no hace nada.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		short c = (short)Codigo;
		if (c < 0x100)
		{
			Ui.Tecla = (ushort)c;
			if (Minusculas) Ui.Tecla += 0x20;
		}
		else if (c == 0x101) Ui.Tecla = 0x20;
		else if (c == 0x11d) { if (Ui.Teclado != null) Ui.Teclado.Banderas &= 0xfffc; }
		else if (c == 0x120) { if (Ui.Teclado != null) Ui.Teclado.Banderas ^= 0x40; }
	}
}

/// <summary>La elección y el alta de un perfil en la pantalla de perfiles (FUN_0045ffd8 … FUN_004602fe). Cada manejador de cuadro lleva la
/// dirección de su función del exe (<see cref="FuncionDe"/>).</summary>
public static class AltaPerfil
{
	sealed class Paso
	{
		public uint Funcion;
		public System.Action Accion;
		public void Correr() => Accion();
	}

	/// <summary>El manejador de cuadro (PTR_FUN_004b7a78) que corre la función del exe en esa dirección.</summary>
	static System.Action Manejador(uint funcion, System.Action a) => new Paso { Funcion = funcion, Accion = a }.Correr;

	/// <summary>La dirección de la función del exe de un manejador de esta pantalla (0 si no es suyo).</summary>
	public static uint FuncionDe(System.Action m) => (m?.Target as Paso)?.Funcion ?? 0;

	/// <summary>strcpy a un campo de texto del perfil (Latin-1, terminado en 0).</summary>
	public static void Copiar(byte[] campo, string texto)
	{
		var b = System.Text.Encoding.Latin1.GetBytes(texto);
		System.Array.Clear(campo);
		System.Array.Copy(b, campo, System.Math.Min(b.Length, campo.Length - 1));
	}

	static string Texto(byte[] campo)
	{
		int n = System.Array.IndexOf(campo, (byte)0);
		return System.Text.Encoding.Latin1.GetString(campo, 0, n < 0 ? campo.Length : n);
	}

	/// <summary>FUN_0045cf10: la voz pendiente (DAT_004d40d4) tras esa espera (DAT_004d40d0); la tecla del cuadro queda en ninguna.</summary>
	public static void Voz(Interfaz ui, IPantallaPerfiles d, ushort id, uint espera)
	{
		ui.Tecla = 0x100;
		d.Espera = espera;
		d.Voz = id;
	}

	static void Boton(Interfaz ui, ushort id, ushort texto, System.Action accion)
	{
		if (ui.BuscarId(id) is Button b) { b.AlPulsar = accion == null ? null : _ => accion(); b.Texto = texto; }
	}

	static void Flechas(Interfaz ui, Win objetivo)
	{
		(ui.BuscarId(0x17) as ScrollBtn)?.PonerObjetivo(objetivo);
		(ui.BuscarId(0x18) as ScrollBtn)?.PonerObjetivo(objetivo);
	}

	static void Info(Interfaz ui, ushort texto) => (ui.BuscarId(0x25) as InfoWin)?.PonerTexto(texto);

	/// <summary>Los botones 0x13 y 0x12 sin acción ni texto (FUN_0047b934).</summary>
	static void SinBotones(Interfaz ui) { Boton(ui, 0x13, 0, null); Boton(ui, 0x12, 0, null); }

	/// <summary>Destruye a todos los hijos de un panel desde el primero (FUN_0041c277 hasta vaciar la lista).</summary>
	static void Vaciar(Panel p)
	{
		p.Hijos.Cursor = p.Hijos.Inicio.Sig;
		while (p.Hijos.Cuenta != 0)
			p.Hijos.Baja()?.Destruir();
	}

	/// <summary>FUN_004602fe: la tecla 0x102 pulsa el botón 0x12 (FUN_00460286) y la 0x103 el 0x13 (FUN_0046026b); sin voz pendiente, con
	/// tecla o con un botón del ratón la espera vuelve a 500; si no, al agotarse suena la voz (~FUN_0046b202) y espera 1000.</summary>
	// medido igual al exe (docs/diferenciales.tsv): FUN_0045cecb (la voz pendiente tras la espera)
	public static void Espera(Interfaz ui, IPantallaPerfiles d)
	{
		if (ui.Tecla == 0x102) PulsarTecla(ui, d, 0x12);
		else if (ui.Tecla == 0x103) PulsarTecla(ui, d, 0x13);
		if (d.Voz == 0 || ui.Tecla != 0x100 || (ui.Raton.Palabra & 7) != 0) d.Espera = 500;
		else if (d.Espera == 0)
		{
			d.Audio(0x0046b202, d.Voz);
			d.Espera = 1000;
		}
	}

	static System.Action EsperaM(Interfaz ui, IPantallaPerfiles d) => Manejador(0x004602fe, () => Espera(ui, d));

	/// <summary>FUN_00460286 / FUN_0046026b: sin voz y la acción del botón (+0x44).</summary>
	static void PulsarTecla(Interfaz ui, IPantallaPerfiles d, ushort id)
	{
		Voz(ui, d, 0, 0);
		if (ui.BuscarId(id) is Button b) b.AlPulsar?.Invoke(b);
	}

	/// <summary>FUN_0045ffd8 (acción de la cápsula 0x83): sin voz, sin botones ni texto; sin un perfil elegido (0x8f), toma la cápsula 0x83
	/// (FUN_00460076), pone la ficha (FUN_0045f3b4) y abre de 0x8d a 0x90 para seguir con FUN_0045ff5e; si ya hay uno, vuelve
	/// (FUN_004601d1).</summary>
	public static void CargarPerfil(Interfaz ui, IPantallaPerfiles d)
	{
		Voz(ui, d, 0, 0);
		SinBotones(ui);
		Info(ui, 0);
		if (ui.BuscarId(0x8f) == null)
		{
			if (ui.BuscarId(0x83) is PneuObj p) Elegir(ui, d, p);
			Ficha(ui, d);
			Flujo.Programar(ui, 0x8d, 0x90, 1, Manejador(0x0045ff5e, () => Elegido(ui, d)));
		}
		else ui.Manejador = Manejador(0x004601d1, () => Volver(ui, d));
	}

	public static System.Action CargarPerfilM(Interfaz ui, IPantallaPerfiles d) => Manejador(0x0045ffd8, () => CargarPerfil(ui, d));

	/// <summary>FUN_00460076: el elevador se detendrá con la cápsula a la altura de la máquina (+0x52 = su y − la de la cápsula + 0xbb), las
	/// flechas 0xb y 0xc se sueltan, la cápsula toma el id 0x8f y se oculta, y su entrada pasa al perfil (DAT_004d4038).</summary>
	static void Elegir(Interfaz ui, IPantallaPerfiles d, PneuObj p)
	{
		if (p.Padre?.Padre is SlidePanel lift) lift.ActivoY = (short)(lift.Y0 - p.Y0 + 0xbb);
		(ui.BuscarId(0xb) as ScrollBtn)?.PonerObjetivo(null);
		(ui.BuscarId(0xc) as ScrollBtn)?.PonerObjetivo(null);
		p.Id = 0x8f;
		p.Ocultar();
		d.CopiarEntrada(p.Entrada);
	}

	/// <summary>FUN_00460186: la cápsula vuelve al id 6 y se muestra, y las flechas 0xb y 0xc vuelven a mover el elevador.</summary>
	static void Devolver(Interfaz ui, PneuObj p)
	{
		p.Id = 6;
		p.Mostrar();
		(ui.BuscarId(0xb) as ScrollBtn)?.PonerObjetivo(p.Padre?.Padre);
		(ui.BuscarId(0xc) as ScrollBtn)?.PonerObjetivo(p.Padre?.Padre);
	}

	/// <summary>FUN_0045f3b4: sin la ficha del perfil 0x90, la pone al principio de la máquina 0x8c (0x32, 10; sube 0xb4; sin armar); si ya
	/// está, marca sus hijos para borrarse (0x140).</summary>
	static void Ficha(Interfaz ui, IPantallaPerfiles d)
	{
		if (ui.BuscarId(0x90) is Panel f) { f.MarcarHijos(); return; }
		if (ui.BuscarId(0x8c) is not Panel m) return;
		m.Hijos.Cursor = m.Hijos.Inicio.Sig;
		m.AgregarAntes(new PapersObj(ui, d.Perfil, 0x90, 0x32, 10, 0, -0xb4, false));
	}

	/// <summary>FUN_0045ff5e: un perfil sin archivo es nuevo (FUN_0045fe2c); si no, voz 0x1db, el botón 0x13 lo usa (FUN_0045ff30, texto 0xb), el
	/// 0x12 vuelve (FUN_004601d1, texto 0x16), la información 0x123 y a esperar.</summary>
	static void Elegido(Interfaz ui, IPantallaPerfiles d)
	{
		if (d.Perfil.Archivo[0] == 0) { ui.Manejador = Manejador(0x0045fe2c, () => Nuevo(ui, d)); return; }
		Voz(ui, d, 0x1db, 200);
		Boton(ui, 0x13, 0xb, () => Usar(ui, d));
		Boton(ui, 0x12, 0x16, () => Volver(ui, d));
		Info(ui, 0x123);
		ui.Manejador = EsperaM(ui, d);
	}

	/// <summary>FUN_0045fe2c: nombre en blanco y sin comandante (+0x72 = 0xff), voz 0x1da, sin botones, flechas ni texto, y de 0x16 a 0x16 a la
	/// pantalla del nombre (FUN_0045f73a).</summary>
	static void Nuevo(Interfaz ui, IPantallaPerfiles d)
	{
		System.Array.Clear(d.Perfil.Jugador);
		d.Perfil.Bytes6[2] = 0xff;
		Voz(ui, d, 0x1da, 200);
		SinBotones(ui);
		Flechas(ui, null);
		Info(ui, 0);
		Flujo.Programar(ui, 0x16, 0x16, 0, Manejador(0x0045f73a, () => Nombre(ui, d)));
	}

	/// <summary>FUN_0045f73a: la pantalla 8 se vacía y recibe el panel 0x92 (SlidePanel en (0, 0x88) de 0x178×0x88 que sube 0x88) con el
	/// teclado: A–L y borrar, M–Z, bloqueo de mayúsculas y À–Ë, mayúsculas momentáneas, Ì–Ö y Ø, Ù–Ü, la barra de espacio y Ý–ß; se abre
	/// de 0x91 a 0x92 hacia FUN_0045f4e9.</summary>
	static void Nombre(Interfaz ui, IPantallaPerfiles d)
	{
		if (ui.BuscarId(8) is not Panel p8) return;
		Vaciar(p8);
		p8.Agregar(new SlidePanel(ui, 0x92, 0, 0x88, 0x178, 0x88, 0, -0x88, 0));
		if (ui.BuscarId(0x92) is Panel k)
		{
			void Fila(int x, short y, int desde, int hasta)
			{
				for (int c = desde; c < hasta; c++, x += 0x18) k.Agregar(new KeyObj(ui, (short)x, y, 0x16, 0x16, (ushort)c, 0x40));
			}
			Fila(0x1b, 9, 0x41, 0x4d);
			k.Agregar(new KeyObj(ui, 0x13b, 9, 0x2c, 0x16, 0x105, 0x41));
			Fila(0xf, 0x21, 0x4d, 0x5b);
			k.Agregar(new KeyObj(ui, 0x1b, 0x39, 0x2c, 0x16, 0x120, 0x41));
			Fila(0x4b, 0x39, 0xffc0, 0xffcc);
			k.Agregar(new KeyObj(ui, 0xf, 0x51, 0x2c, 0x16, 0x11d, 0x41));
			Fila(0x3f, 0x51, 0xffcc, 0xffd7);
			k.Agregar(new KeyObj(ui, 0x147, 0x51, 0x16, 0x16, 0xffd8, 0x40));
			Fila(0x1b, 0x69, 0xffd9, 0xffdd);
			k.Agregar(new KeyObj(ui, 0x86, 0x6a, 0x78, 0x16, 0x101, 0x42));
			Fila(0x10b, 0x69, 0xffdd, 0xffe0);
		}
		Flujo.Programar(ui, 0x91, 0x92, 1, Manejador(0x0045f4e9, () => NombreListo(ui, d)));
	}

	/// <summary>FUN_0045f4e9: a esperar el nombre (0x45f49b); el botón 0x12 vuelve (FUN_004601d1, texto 0x16), la información 0x124 y la
	/// ficha 0x90 recibe el campo del nombre (InputCursor 0x14 en (0x87, 0x25) de 0x75 de ancho sobre el nombre del perfil, hasta 0x13,
	/// letras, espacio y acentuadas, estilo 0x30, fuente 6).</summary>
	static void NombreListo(Interfaz ui, IPantallaPerfiles d)
	{
		ui.Manejador = Manejador(0x0045f49b, () => EsperaNombre(ui, d));
		Boton(ui, 0x12, 0x16, () => Volver(ui, d));
		Info(ui, 0x124);
		(ui.BuscarId(0x90) as Panel)?.Agregar(new InputCursor(ui, 0x14, 0x87, 0x25, 0x75, 0, d.Perfil.Jugador, 0x13, InputCursor.Conjunto(),
			0x30, 6, null, ui.Negro, ui.Gris, ui.Blanco, ui.Blanco));
	}

	// medido igual al exe (docs/diferenciales.tsv): FUN_0045f4bc, FUN_0045f4c3 (sin nombre), FUN_0045f4ce, FUN_0045f4d5, FUN_0045f4db (con nombre), FUN_0045f4a1, FUN_0045f4a6, FUN_0045f4af, FUN_00460009 (entradas a media función de los manejadores)
	/// <summary>0x45f49b (manejador de la pantalla del nombre): sin nombre el botón 0x13 no hace nada y la voz pendiente es 0x1da; con nombre
	/// el 0x13 lo acepta (FUN_0045f41f, texto 0x18) y la voz es 0x1db; luego como FUN_004602fe.</summary>
	static void EsperaNombre(Interfaz ui, IPantallaPerfiles d)
	{
		var b = (Button)ui.BuscarId(0x13);
		if (d.Perfil.Jugador[0] == 0) { b.Texto = 0; b.AlPulsar = null; d.Voz = 0x1da; }
		else { b.AlPulsar = _ => Comandantes0(ui, d); b.Texto = 0x18; d.Voz = 0x1db; }
		Espera(ui, d);
	}

	/// <summary>FUN_0045f41f (el nombre aceptado): sin alineación (+0x71 = 0xff), la ficha (FUN_0045f3b4), sin botones ni texto, de 0x92 a 0x92 a
	/// los comandantes (FUN_0045f170) y la voz 0x1dc.</summary>
	public static void Comandantes0(Interfaz ui, IPantallaPerfiles d)
	{
		d.Perfil.Bytes6[1] = 0xff;
		var siguiente = Manejador(0x0045f170, () => Comandantes(ui, d));
		ui.Manejador = siguiente;
		Ficha(ui, d);
		SinBotones(ui);
		Info(ui, 0);
		Flujo.Programar(ui, 0x92, 0x92, 0, siguiente);
		Voz(ui, d, 0x1dc, 100);
	}

	/// <summary>FUN_0045f170: a esperar; el botón 0x12 vuelve al nombre (FUN_0045fe2c, texto 0x17); la pantalla 8 se vacía y recibe la lista 0x16
	/// (ScrollPanel en (0, 7) de 0x178×0x7a) con los 28 retratos, que entra, con las flechas 0x17/0x18 y la información 0x125.</summary>
	static void Comandantes(Interfaz ui, IPantallaPerfiles d)
	{
		ui.Manejador = EsperaM(ui, d);
		Boton(ui, 0x12, 0x17, () => Nuevo(ui, d));
		if (ui.BuscarId(8) is not Panel p8) return;
		Vaciar(p8);
		var lista = new ScrollPanel(ui, 0x16, 0, 7, 0x178, 0x7a, -0xbb6, 0x7a, false);
		p8.Agregar(lista);
		for (short i = 0; i < 0x1c; i++) lista.Agregar(new FaceObj(ui, d, i));
		lista.Activar();
		Flechas(ui, lista);
		Info(ui, 0x125);
	}

	/// <summary>FUN_0045f0d0: sin color (+0x70 = 0xff), sin botones ni flechas, la información 0x126, de 0x16 a 0x16 a las alineaciones
	/// (FUN_0045effc) y la voz 0x1dd.</summary>
	public static void AlineacionesA(Interfaz ui, IPantallaPerfiles d)
	{
		d.Perfil.Bytes6[0] = 0xff;
		SinBotones(ui);
		Flechas(ui, null);
		Info(ui, 0x126);
		Flujo.Programar(ui, 0x16, 0x16, 0, Manejador(0x0045effc, () => Alineaciones(ui, d)));
		Voz(ui, d, 0x1dd, 200);
	}

	/// <summary>FUN_0045effc: a esperar; el botón 0x12 vuelve a los comandantes (FUN_0045f41f, texto 0x17); la pantalla 8 se vacía y recibe las
	/// cinco alineaciones, alternando arriba (−0x70, entra 0x7e) y abajo (0x8b, entra −0x7d), y se abren de 0x75 a 0x79 de 10 en 10.</summary>
	static void Alineaciones(Interfaz ui, IPantallaPerfiles d)
	{
		ui.Manejador = EsperaM(ui, d);
		Boton(ui, 0x12, 0x17, () => Comandantes0(ui, d));
		if (ui.BuscarId(8) is not Panel p8) return;
		Vaciar(p8);
		for (byte i = 0; i < 5; i++)
			p8.Agregar(i % 2 == 0 ? new AlignObj(ui, d, i, -0x70, 0x7e) : new AlignObj(ui, d, i, 0x8b, -0x7d));
		Info(ui, 0x126);
		Flujo.Escalonar(ui, 0x75, 0x79, 1, 10, EsperaM(ui, d));
	}

	/// <summary>FUN_0045ef5d: sin nación ni nacionalidad, sin botones, flechas ni texto, de 0x16 a 0x16 a los colores (FUN_0045edc6) y la voz
	/// 0x1de.</summary>
	public static void ColoresA(Interfaz ui, IPantallaPerfiles d)
	{
		d.Perfil.Bytes6[3] = 0xff;
		d.Perfil.Nacionalidad[0] = 0;
		SinBotones(ui);
		Flechas(ui, null);
		Info(ui, 0);
		Flujo.Programar(ui, 0x16, 0x16, 0, Manejador(0x0045edc6, () => Colores0(ui, d)));
		Voz(ui, d, 0x1de, 100);
	}

	/// <summary>FUN_0045edc6: si falta la alineación elegida, la pantalla 8 se vacía y la recibe sola (−0x70, entra 0x65) para abrirla; si está,
	/// su reposo queda 0x19 arriba de su posición activa y se cierran de 0x79 a 0x75. Luego, de 10 en 10, a los colores (FUN_0045ec48).</summary>
	static void Colores0(Interfaz ui, IPantallaPerfiles d)
	{
		byte a = d.Perfil.Bytes6[1];
		ushort desde, hasta; byte modo;
		if (ui.BuscarId((ushort)(a + 0x75)) is not Win w)
		{
			if (ui.BuscarId(8) is not Panel p8) return;
			Vaciar(p8);
			p8.Agregar(new AlignObj(ui, d, a, -0x70, 0x65));
			desde = hasta = (ushort)(a + 0x75); modo = 1;
		}
		else
		{
			modo = 0;
			if (w is SlidePanel s) s.ReposoY = (short)(s.ActivoY - 0x19);
			desde = 0x79; hasta = 0x75;
		}
		Flujo.Escalonar(ui, desde, hasta, modo, 10, Manejador(0x0045ec48, () => Colores(ui, d)));
	}

	/// <summary>FUN_0045ec48: la pantalla 8 recibe la barra 0x7e (SlidePanel en (0x12, 0x88) de 0x154×0x20 que sube 0x23) con los ocho colores
	/// y se abre (FUN_0045ec0c).</summary>
	static void Colores(Interfaz ui, IPantallaPerfiles d)
	{
		(ui.BuscarId(8) as Panel)?.Agregar(new SlidePanel(ui, 0x7e, 0x12, 0x88, 0x154, 0x20, 0, -0x23, 0));
		if (ui.BuscarId(0x7e) is Panel barra)
			for (byte i = 0; i < 8; i++) barra.Agregar(new ColorObj(ui, d, i));
		Flujo.Escalonar(ui, 0x7e, 0x7e, 1, 10, Manejador(0x0045ec0c, () => ColoresListos(ui, d)));
	}

	/// <summary>FUN_0045ec0c: a esperar; el botón 0x12 vuelve a las alineaciones (FUN_0045f0d0, texto 0x17) y la información 0x127.</summary>
	static void ColoresListos(Interfaz ui, IPantallaPerfiles d)
	{
		ui.Manejador = EsperaM(ui, d);
		Boton(ui, 0x12, 0x17, () => AlineacionesA(ui, d));
		Info(ui, 0x127);
	}

	/// <summary>FUN_0045eb83: sin nación, sin botones ni texto; el reposo de la alineación elegida sube 100; se cierra de 0x7e a 0x75 hacia las
	/// naciones (FUN_0045e86e) y la voz 0x1df.</summary>
	public static void NacionesA(Interfaz ui, IPantallaPerfiles d)
	{
		d.Perfil.Bytes6[3] = 0xff;
		SinBotones(ui);
		Info(ui, 0);
		if (ui.BuscarId((ushort)(d.Perfil.Bytes6[1] + 0x75)) is SlidePanel s) s.ReposoY -= 100;
		Flujo.Programar(ui, 0x7e, 0x75, 0, Manejador(0x0045e86e, () => Naciones(ui, d)));
		Voz(ui, d, 0x1df, 200);
	}

	/// <summary>FUN_0045e86e: a esperar; el botón 0x12 vuelve a los colores (FUN_0045ef5d, texto 0x17); la pantalla 8 se vacía y recibe la lista
	/// 0x16 con una ficha por nación (DAT_004ca418), con las flechas, la información 0x128, y entra.</summary>
	static void Naciones(Interfaz ui, IPantallaPerfiles d)
	{
		ui.Manejador = EsperaM(ui, d);
		Boton(ui, 0x13, 0, null);
		Boton(ui, 0x12, 0x17, () => ColoresA(ui, d));
		if (ui.BuscarId(8) is not Panel p8) return;
		Vaciar(p8);
		int n = d.Naciones.Count;
		var lista = new ScrollPanel(ui, 0x16, 0, 7, 0x178, 0x7a, (short)(n * -0x5a + 0x169), 0x7a, false);
		p8.Agregar(lista);
		for (int i = 0; i < n; i++) lista.Agregar(new NameCatObj(ui, d, (byte)i));
		Flechas(ui, lista);
		Info(ui, 0x128);
		lista.Activar();
	}

	/// <summary>FUN_0045e776: sin botones, flechas ni texto; el elevador 0x8d se oculta; de 0x16 a 0x16 a guardar (FUN_0045e717) y la música
	/// 0x1e0 (~FUN_0046b202).</summary>
	public static void Terminar(Interfaz ui, IPantallaPerfiles d)
	{
		SinBotones(ui);
		Flechas(ui, null);
		Info(ui, 0);
		ui.BuscarId(0x8d)?.Ocultar();
		Flujo.Programar(ui, 0x16, 0x16, 0, Manejador(0x0045e717, () => Guardar(ui, d)));
		d.Audio(0x0046b202, 0x1e0);
	}

	/// <summary>FUN_0045e717: luego a usarlo (FUN_0045ff30); la pantalla 8 se vacía, la cápsula 0x8f toma el nombre del perfil y se guardan el
	/// perfil (~FUN_0045d2a1) y la configuración (~FUN_004599ac).</summary>
	static void Guardar(Interfaz ui, IPantallaPerfiles d)
	{
		ui.Manejador = Manejador(0x0045ff30, () => Usar(ui, d));
		if (ui.BuscarId(8) is Panel p8) Vaciar(p8);
		if (ui.BuscarId(0x8f) is PneuObj c) c.Perfil = Texto(d.Perfil.Jugador);
		d.Funcion(0x0045d2a1)();
		ui.GuardarConfiguracion?.Invoke();
	}

	/// <summary>FUN_0045ff30: el archivo del perfil pasa a la configuración (DAT_004d35c0), que se guarda, y de 0x91 a 0x90 sigue la salida
	/// (FUN_0045feee).</summary>
	static void Usar(Interfaz ui, IPantallaPerfiles d)
	{
		d.Configuracion = Texto(d.Perfil.Archivo);
		ui.GuardarConfiguracion?.Invoke();
		Flujo.Programar(ui, 0x91, 0x90, 0, Manejador(0x0045feee, () => Salir(ui, d)));
	}

	/// <summary>FUN_0045feee: la cápsula 0x8f sube 0x5f y su reposo queda 600 a la izquierda; se abre de 0x8a a 0x8f (FUN_0045fed7) y de 0x8f a
	/// 0x8f se va al menú (FUN_004602a1).</summary>
	static void Salir(Interfaz ui, IPantallaPerfiles d)
	{
		if (ui.BuscarId(0x8f) is SlidePanel c)
		{
			c.ActivoY = (short)(c.ActivoY - 0x5f);
			c.ReposoX = (short)(c.ActivoX - 600);
			c.ReposoY = c.ActivoY;
		}
		Flujo.Programar(ui, 0x8a, 0x8f, 1, Manejador(0x0045fed7,
			() => Flujo.Programar(ui, 0x8f, 0x8f, 0, Manejador(0x004602a1, () => AlMenu(ui, d)))));
	}

	/// <summary>FUN_004602a1 (botón 0x12 de la pantalla): ~FUN_0045d821 (carga el perfil de la configuración), suelta las flechas 0xb y 0xc,
	/// cierra de 0x8a a 0x92 marcando la raíz hacia el menú (~FUN_00441e30), da de baja la espera de la voz y ~FUN_0046adac.</summary>
	public static void AlMenu(Interfaz ui, IPantallaPerfiles d)
	{
		d.Funcion(0x0045d821)();
		(ui.BuscarId(0xb) as ScrollBtn)?.PonerObjetivo(null);
		(ui.BuscarId(0xc) as ScrollBtn)?.PonerObjetivo(null);
		Flujo.Programar(ui, 0x8a, 0x92, 4, d.Funcion(0x00441e30));
		d.EsperaActiva = false;
		d.Audio(0x0046adac);
	}

	/// <summary>FUN_004601d1: sin voz, sin botones, texto ni flechas, la ficha (FUN_0045f3b4) y de 0x92 a 0x8f a lo de después (FUN_004600e8).</summary>
	static void Volver(Interfaz ui, IPantallaPerfiles d)
	{
		Voz(ui, d, 0, 0);
		SinBotones(ui);
		Info(ui, 0);
		Flechas(ui, null);
		Ficha(ui, d);
		Flujo.Programar(ui, 0x92, 0x8f, 0, Manejador(0x004600e8, () => Vuelto(ui, d)));
	}

	/// <summary>FUN_004600e8: la pantalla 8 se vacía y la cápsula 0x8f vuelve al elevador (FUN_00460186); si hay otra pulsada (0x83) se carga
	/// (FUN_0045ffd8); si no, con configuración el botón 0x12 lleva al menú (FUN_004602a1, texto 0xf), la información 0x123 y a esperar.</summary>
	static void Vuelto(Interfaz ui, IPantallaPerfiles d)
	{
		if (ui.BuscarId(8) is Panel p8) Vaciar(p8);
		if (ui.BuscarId(0x8f) is PneuObj c) Devolver(ui, c);
		if (ui.BuscarId(0x83) != null) { ui.Manejador = CargarPerfilM(ui, d); return; }
		if (d.ConNuevo) Boton(ui, 0x12, 0xf, () => AlMenu(ui, d));
		Info(ui, 0x123);
		ui.Manejador = EsperaM(ui, d);
	}

	/// <summary>El manejador de espera de la pantalla (FUN_004602fe), para quien la abre.</summary>
	public static System.Action Esperar(Interfaz ui, IPantallaPerfiles d) => EsperaM(ui, d);
}
