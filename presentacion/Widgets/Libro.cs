using OpenArsenal.Logica.Puntuacion;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que el libro de récords lee fuera de la interfaz (y el aviso «pulsa una tecla» que lo acompaña).</summary>
public interface ILibroRecords : IPantallaCampanas
{
	/// <summary>~FUN_00465825: el archivo «records» leído (sin archivo, vacío).</summary>
	LibroRecords Libro { get; }
	/// <summary>DAT_004c3b40: el puesto recién dado de alta (parpadea), o negativo.</summary>
	int Puesto { get; }
	/// <summary>PTR_FUN_004bc19c: lo que sigue al cerrar el libro.</summary>
	System.Action Despues { get; }
}

/// <summary>El libro de récords ("BookObj", vtable 0x4b10b8): SlidePanel 0x93 de 0x280×0x1d6 en (0x280, 5) que entra 0x280,
/// fondo 0xd8, con las entradas del libro, su página (+0x70, la del puesto nuevo), la última (+0x72), el color de los nombres en vaivén
/// (+0x74 = 0x33, paso +0x76 = 1, cada 2 cuadros +0x78) y, con más de 10 entradas, sus botones de página.</summary>
public sealed class BookObj : SlidePanel
{
	public short Pagina, Ultima;                // +0x70, +0x72
	public short Color = 0x33, Paso = 1;        // +0x74, +0x76
	public int Espera = 2;                      // +0x78
	readonly ILibroRecords datos;
	readonly LibroRecords libro;

	// FUN_00465b30: constructor de BookObj
	public BookObj(Interfaz ui, ILibroRecords d) : base(ui, 0x93, 0x280, 5, 0x280, 0x1d6, -0x280, 0, 0xd8)
	{
		datos = d;
		libro = d.Libro;
		Pagina = (short)(d.Puesto / 10);
		if (Pagina < 0) Pagina = 0;
		Ultima = (short)((uint)(libro.Entradas.Count - 1) / 10); // sin signo: con el libro vacío da −26215 y la página queda negativa
		if (Ultima < Pagina) Pagina = Ultima;
		if (libro.Entradas.Count > 10)
		{
			AgregarDirecto(new PageBtn(ui, 0x24, 0xd9, -1, 0));
			AgregarDirecto(new PageBtn(ui, 0x22b, 0xda, 1, Ultima));
		}
	}

	/// <summary>vslot 0x8 (FUN_00465c5b).</summary>
	public override string Nombre() { Traza(0x08); return "BookObj"; }

	/// <summary>vslot 0x15c (FUN_00465cf9): el color avanza con el paso y rebota (&lt; 0x34 → +1, &gt; 0x3c → −1).</summary>
	public void Vaiven(ref short paso, ref short color)
	{
		Traza(0x15c);
		color += paso;
		if (color < 0x34) paso = 1;
		else if (color > 0x3c) paso = -1;
	}

	/// <summary>vslot 0x18 (FUN_00465d24): lo de SlidePanel, los números de las dos páginas (fuente 6, gris oscuro, alineación 0xf); con
	/// animación, cada 2 cuadros el color avanza (0x15c); y las 10 entradas de la página (fuente 2, alineación 0xd, cada 0x28): el nombre
	/// en el color que avanza entrada a entrada, el galón, la ideología (texto 0x152 + B2), la ciudad, su cinta, estrellas y grado, el
	/// puesto y los puntos (azules si son positivos, rojos si no). El puesto nuevo parpadea con la intermitencia.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		DibujarDeslizante(p);
		int primero = (ushort)(Pagina * 10); // el salto recorre la lista (ushort) vueltas y se queda al final si no alcanza
		short y = (short)(Y0 + 0x3c), x = (short)(X0 + 0x1e);
		p.TextoAlineado(x + 0x96, y + 0x186, $"{Pagina * 2 + 1}", Ui.GrisOscuro, 0xf, 6);
		p.TextoAlineado(x + 0x1ae, y + 0x186, $"{Pagina * 2 + 2}", Ui.GrisOscuro, 0xf, 6);
		if (Ui.Animar && --Espera == 0)
		{
			Espera = 2;
			Vaiven(ref Paso, ref Color);
		}
		short paso = Paso, color = Color;
		uint Indice(short i) => Ui.Paleta?.Invoke(i) ?? (uint)i; // el color de los nombres es índice de la paleta
		uint vigente = Indice(color);
		for (int i = 0; i < 10; i++)
		{
			int n = primero + i;
			if (n >= libro.Entradas.Count) return;
			if (Ui.Intermitencia || n != datos.Puesto)
			{
				var e = libro.Entradas[n];
				string nombre = Cadena(e.Nombre), ciudad = Cadena(e.Ciudad);
				p.TextoAlineado(x + 0xf, y, nombre, vigente, 0xd, 2);
				p.SpriteEscalado(0, MaquetaDocumento.Galon(e.B1), (short)(x + 0xa0), y, 0x32, 6);
				p.TextoAlineado(x + 200, y, Ui.Texto((ushort)(0x152 + e.B2)), vigente, 0xd, 2);
				p.TextoAlineado(x + 0x131, y, ciudad, vigente, 0xd, 2);
				p.SpriteEscalado(0, MaquetaDocumento.Cinta(ciudad) & 0xff, (short)(x + 0x1b1), (short)(y + 0x17), 0x32, 6);
				p.SpriteEscalado(0, 0x44 + e.B4, (short)(x + 0x1b1), (short)(y + 0x17), 0x32, 6);
				p.SpriteEscalado(0, 0x32 + e.B3, (short)(x + 0x1df), (short)(y - 5), 0x32, 6);
				vigente = (int)e.Puntos > 0 ? Ui.Azul : Ui.Rojo;
				p.TextoAlineado(x + 0x230, y, $"{n + 1}", vigente, 0xd, 2);
				p.TextoAlineado(x + 0x1fe, y, $"{(int)e.Puntos}", vigente, 0xd, 2);
			}
			Vaiven(ref paso, ref color);
			vigente = Indice(color);
			y += 0x28;
		}
	}

	static string Cadena(byte[] b)
	{
		int n = System.Array.IndexOf(b, (byte)0);
		return System.Text.Encoding.Latin1.GetString(b, 0, n < 0 ? b.Length : n);
	}
}

/// <summary>Botón de página del libro ("PageBtnObj", vtable 0x4b0f84 sobre SprWin FUN_0047bf2a): 0x32×0x32 en (x, 0x19f) con su sprite,
/// estilo | 0x400, paso (+0x44) y página límite (+0x46).</summary>
public sealed class PageBtn : SprWin
{
	public readonly short Paso, Limite;

	public PageBtn(Interfaz ui, short x, ushort sprite, short paso, short limite) : base(ui, 6, x, 0x19f, 0x32, 0x32, sprite)
	{
		Estilo |= 0x400;
		Paso = paso; Limite = limite;
	}

	/// <summary>vslot 0x8 (FUN_00465cb1).</summary>
	public override string Nombre() { Traza(0x08); return "PageBtnObj"; }
	/// <summary>vslot 0xe0 (FUN_0047b935): sin sonido.</summary>
	public override ushort Sonido() { Traza(0xe0); return 0; }
	/// <summary>vslot 0x114 (FUN_004020ee).</summary>
	public override bool BuscarClave(uint a, uint b, out Win w) { Traza(0x114); w = null; return false; }

	/// <summary>vslot 0x18 (FUN_00465cd0): en su página límite se oculta (0x94); si no, se muestra (0x98) y se dibuja como SprWin.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (((BookObj)Padre).Pagina == Limite) { Ocultar(); return; }
		Mostrar();
		DibujarSprite(p);
	}

	/// <summary>vslot 0xf4 (FUN_00465cb7): si no está en su límite, la página avanza su paso.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		var b = (BookObj)Padre;
		if (b.Pagina != Limite) b.Pagina += Paso;
	}
}

/// <summary>La pantalla del libro de récords.</summary>
public static class PantallaLibro
{
	/// <summary>FUN_00465ff2: el libro y el aviso «pulsa una tecla» en y = 10 con espera 0x32 que lo cierra (FUN_00465fda: la transición
	/// de 0x93 a 0x93 con el modo 4 hacia PTR_FUN_004bc19c); la transición que lo abre de 0x93 a 0x93 con el modo 1 sigue con ~FUN_0047b934.</summary>
	// medido igual al exe (docs/diferenciales.tsv): FUN_004654a0 (salto a FUN_00465ff2); FUN_00465498 abre el libro
	public static void Abrir(Interfaz ui, ILibroRecords d)
	{
		var r = (Panel)ui.Raiz;
		r.Agregar(new BookObj(ui, d));
		r.Agregar(new HitAnyKey(ui, 10, 0x32, () => Flujo.Programar(ui, 0x93, 0x93, 4, d.Despues), d));
		Flujo.Programar(ui, 0x93, 0x93, 1, d.Funcion(0x0047b934));
	}
}
