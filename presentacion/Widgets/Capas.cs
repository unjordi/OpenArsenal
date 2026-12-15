namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Recorte de una capa de dibujo ("ClipObj", vtable 0x4b16e4): al dibujarse fija el recorte global. Nace con la bandera 8 (se destruye al vaciar las capas) y se da de alta en su capa.</summary>
public class Clip : Show
{
	public short X0, Y0, X1, Y1; // +0xa, +0xc, +0x10, +0x12

	// FUN_00468f0a: constructor de Clip
	public Clip(Interfaz ui, short x0, short y0, short x1, short y1, byte capa) : base(ui)
	{
		Capa = capa; X0 = x0; Y0 = y0; X1 = x1; Y1 = y1;
		Banderas = 8;
		AltaDirecta();
	}

	/// <summary>vslot 0x8 (FUN_00469169).</summary>
	public override string Nombre() { Traza(0x08); return "ClipObj"; }

	/// <summary>vslot 0x18 (FUN_0046916f): fija el recorte global (FUN_00421462).</summary>
	public virtual void Dibujar(IPintor p) { Traza(0x18); Ui.Recorte = new Interfaz.Rect { X0 = X0, Y0 = Y0, X1 = X1, Y1 = Y1 }; }
}

/// <summary>Rectángulo lleno de una capa ("BarObj", vtable 0x4b1700, constructor FUN_00468f53): esquinas ordenadas, color (+0x10).</summary>
public class Bar : Show
{
	public short X0, Y0, X1, Y1; // +0xa, +0xc, +0x14, +0x16
	public uint Color;           // +0x10

	public Bar(Interfaz ui, short x0, short y0, short x1, short y1, uint color, byte capa) : base(ui)
	{
		Capa = capa;
		Banderas = 8;
		if (x1 < x0) (x0, x1) = (x1, x0);
		if (y1 < y0) (y0, y1) = (y1, y0);
		X0 = x0; Y0 = y0; X1 = x1; Y1 = y1;
		Color = color;
		AltaDirecta();
	}

	/// <summary>vslot 0x8 (FUN_0046918c).</summary>
	public override string Nombre() { Traza(0x08); return "BarObj"; }

	/// <summary>vslot 0x18 (FUN_00469192): lo rellena.</summary>
	public virtual void Dibujar(IPintor p) { Traza(0x18); p.Rectangulo(X0, Y0, X1, Y1, Color); }
}

/// <summary>Marco de una capa ("RectangleObj", vtable 0x4b1ea0): la misma forma que Bar, dibujado como marco (FUN_004743c6). Lo arma la
/// selección por recuadro de la vista (la selección por recuadro de la vista).</summary>
public class Rectangle : Bar
{
	public Rectangle(Interfaz ui, short x0, short y0, short x1, short y1, uint color, byte capa) : base(ui, x0, y0, x1, y1, color, capa) { }

	/// <summary>vslot 0x8 (FUN_004743c0).</summary>
	public override string Nombre() { Traza(0x08); return "RectangleObj"; }

	/// <summary>vslot 0x18 (FUN_004743c6).</summary>
	public override void Dibujar(IPintor p) { Traza(0x18); Win.Recuadro(p, X0, Y0, X1, Y1, Color); }
}

/// <summary>Texto de una capa ("TextObj", vtable 0x4b171c): posición, copia propia del
/// texto, color (+0x10), alineación (+0x14) y fuente (+0x15).</summary>
public class Text : Show
{
	public short X, Y;            // +0xa, +0xc
	public uint Color;            // +0x10
	public byte Alineacion, Fuente; // +0x14, +0x15
	public string Cadena;         // +0x18

	// FUN_00468fb8: constructor; el destructor FUN_00469021 solo libera la copia del texto y sigue como Show
	public Text(Interfaz ui, short x, short y, string texto, uint color, byte alineacion, byte fuente, byte capa) : base(ui)
	{
		Capa = capa; X = x; Y = y; Color = color; Alineacion = alineacion; Fuente = fuente;
		Banderas = 8;
		Cadena = texto;
		AltaDirecta();
	}

	/// <summary>vslot 0x8 (FUN_004691b3).</summary>
	public override string Nombre() { Traza(0x08); return "TextObj"; }

	/// <summary>vslot 0x18 (FUN_0046903c): fija color, alineación (FUN_0041dbae) y fuente, y escribe (la posición va sin signo).</summary>
	public virtual void Dibujar(IPintor p) { Traza(0x18); p.TextoAlineado((ushort)X, (ushort)Y, Cadena, Color, Alineacion, Fuente); }
}

public static class Capas
{
	/// <summary>FUN_00469120: vacía las capas 0–7; lo que nació con la bandera 8 se destruye, lo demás solo sale de la capa.</summary>
	public static void Vaciar(Interfaz ui)
	{
		for (int c = 0; c < 8; c++)
		{
			var l = ui.Capas[c];
			l.Cursor = l.Inicio.Sig;
			while (l.Cuenta != 0)
			{
				var s = l.Cursor.Valor;
				bool destruir = (s.Banderas & 8) != 0;
				s.Banderas = 0;
				l.Baja();
				if (destruir) s.Destruir();
			}
		}
	}
}
