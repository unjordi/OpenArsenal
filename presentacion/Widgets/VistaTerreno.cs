namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Lo que la vista previa del terreno lee del generador: la rejilla de alturas (DAT_004ca280), su divisor (DAT_004bbe6c), el centro (DAT_004ca1b0,
/// DAT_004c9910), los campamentos con su punto y su nombre, el giro automático (DAT_004d4b6c), la región (DAT_004ca11d) y la tabla de senos (DAT_004d5348).</summary>
public interface IDatosVistaTerreno
{
	int Ancho { get; }
	int Alto { get; }
	/// <summary>Altura de la celda (columna, fila) en la rejilla (fila · ancho + columna).</summary>
	int Altura(int columna, int fila);
	int Divisor { get; }
	int CentroX { get; }
	int CentroY { get; }
	int Campamentos { get; }
	(int X, int Y) PuntoDe(int campamento);
	string NombreDe(int campamento);
	bool Gira { get; }
	int Region { get; }
	/// <summary>DAT_004d5348[i]: seno de i grados en 1/4096 (360 entradas; el coseno es la entrada (i + 90) % 360).</summary>
	short Seno(int i);
}

/// <summary>La vista previa en 3D del terreno del generador ("PutVoxel", vtable 0x4aa05c, colores por región FUN_00435312, dibujo
/// FUN_004356c6 con FUN_004354fc para cada celda y FUN_004355cf para cada campamento): cada celda es un cuadro de color de su altura, puesto en perspectiva
/// según el giro, la inclinación y el zoom; los campamentos son un mástil con su nombre.</summary>
public sealed class VistaTerreno : Win
{
	public int Giro = -0x5a;         // +0x40
	public int Inclinacion = 0x1e;   // +0x44
	public int Zoom = 0x40;          // +0x48
	int c4c, c50, c54, c58;          // senos y cosenos del giro y la inclinación (+0x4c…+0x58)
	public int Bandera5c = 1;        // +0x5c
	public readonly uint[] Colores = new uint[8];   // +0x60…+0x7c: el color de cada altura
	readonly IDatosVistaTerreno datos;

	// FUN_00435490: constructor de VistaTerreno
	public VistaTerreno(Interfaz ui, IDatosVistaTerreno datos) : base(ui, 0x6d, 0xfa, 200, 0, 0, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		this.datos = datos;
		Tema(datos.Region);
	}

	static uint Rgb(int r, int g, int b) => (uint)(r << 16 | g << 8 | b);   // FUN_0045a74d en 32 bits

	/// <summary>FUN_00435312: los cuatro colores de agua y los cuatro de tierra según la región (0, 1, 2 u otra).</summary>
	public void Tema(int region)
	{
		Colores[0] = Rgb(0x2c, 0x3c, 0x5c);
		Colores[1] = Rgb(0x40, 0x48, 0x70);
		Colores[2] = Rgb(0x3c, 0x54, 0x80);
		Colores[3] = Rgb(0x44, 0x60, 0x94);
		switch ((byte)region)
		{
			case 0: Colores[4] = Rgb(0x24, 0x48, 0x1c); Colores[5] = Rgb(0x3c, 0x70, 0x30); Colores[6] = Rgb(0x48, 0x90, 0x3c); Colores[7] = Rgb(0x6c, 0xb4, 0x5c); break;
			case 1: Colores[4] = Rgb(0x70, 0x78, 0x80); Colores[5] = Rgb(0x90, 0x98, 0xa0); Colores[6] = Rgb(0xb8, 0xc0, 200); Colores[7] = Rgb(0xd8, 0xe0, 0xe8); break;
			case 2: Colores[4] = Rgb(0xf0, 0xa4, 0x38); Colores[5] = Rgb(0xfc, 0xd4, 0x4c); Colores[6] = Rgb(0xfc, 0xec, 0x90); Colores[7] = Rgb(0xfc, 0xfc, 200); break;
			default: Colores[4] = Rgb(0xb4, 100, 0x14); Colores[5] = Rgb(0xe4, 0x80, 0x20); Colores[6] = Rgb(0xf0, 0xa0, 0x38); Colores[7] = Rgb(0xf8, 0xb8, 0x40); break;
		}
	}

	/// <summary>vslot 0x8.</summary>
	public override string Nombre() { Traza(0x08); return "PutVoxelObj"; }

	/// <summary>vslot 0x128 (FUN_00435924): las teclas que giran la vista con aceleración (+0x5c): 0x2b/0x2d suben y bajan el zoom, 0x10d/0x10e el giro y
	/// 0x10f/0x110 la inclinación, cada una en su paso actual, que crece en uno; cualquier otra tecla lo devuelve a 1. No toca el foco.</summary>
	public override void Teclado()
	{
		Traza(0x128);
		int paso = Bandera5c;
		switch (Ui.Tecla)
		{
			case 0x2b: Zoom += paso; break;
			case 0x2d: Zoom -= paso; break;
			case 0x10d: Giro += paso; break;
			case 0x10e: Giro -= paso; break;
			case 0x10f: Inclinacion += paso; break;
			case 0x110: Inclinacion -= paso; break;
			default: Bandera5c = 1; return;
		}
		Bandera5c = paso + 1;
	}

	/// <summary>FUN_004354fc: el cuadro de una celda.</summary>
	void Celda(IPintor p, int x, int y, int altura)
	{
		int idx = altura / datos.Divisor;
		int nivel = idx - 3;
		if (nivel < 0) nivel = 0;
		int dy = y - datos.CentroY, dx = x - datos.CentroX;
		int profundidad = (c4c * dy + c50 * dx) >> 12;
		int d = ((c58 * profundidad) >> 12) + 400;
		if (0 < d)
		{
			d = Zoom * 400 / d;
			int px = (((c50 * dy - c4c * dx) >> 12) * d >> 6) + X0;
			int py = Y0 - (c54 * d * profundidad >> 0x12);
			p.Rectangulo(px, py - (c58 * d * nivel * 3 >> 0x12), (d >> 6) + px, (d >> 6) + py, Colores[idx]);
		}
	}

	/// <summary>FUN_004355cf: el mástil y el nombre de un campamento.</summary>
	void Campamento(IPintor p, int j)
	{
		uint color = Ui.ColorJugador((byte)j, 10);
		var (cx, cy) = datos.PuntoDe(j);
		int y = cy - datos.CentroY, x = cx - datos.CentroX;
		int profundidad = (c50 * x + c4c * y) >> 12;
		int d = ((c58 * profundidad) >> 12) + 400;
		if (0 < d)
		{
			d = Zoom * 400 / d;
			int px = (((c50 * y - c4c * x) >> 12) * d >> 6) + X0;
			int py = Y0 - (c54 * d * profundidad >> 0x12);
			int alto = c58 * d * 0x15 >> 0x12;
			p.Rectangulo(px, py - alto, px, py, color);
			p.TextoBoton(px, py - alto, datos.NombreDe(j), color, 0xb, 9);
		}
	}

	/// <summary>vslot 0x18 (FUN_004356c6): acota zoom, inclinación y giro, recalcula senos y cosenos y dibuja las celdas en el orden que pide el giro (de atrás
	/// hacia delante), luego los campamentos; con el giro automático lo avanza un grado.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if (Zoom > 0x80) Zoom = 0x80; else if (Zoom < 10) Zoom = 10;
		if (Inclinacion >= 0x5b) Inclinacion = 0x5a; else if (Inclinacion < 0) Inclinacion = 0;
		if (Giro >= 0x168) Giro -= 0x168; else if (Giro < 0) Giro += 0x168;
		int g = Giro;
		c4c = datos.Seno(g);
		c50 = datos.Seno((g + 0x5a) % 0x168);
		c54 = datos.Seno(Inclinacion);
		c58 = datos.Seno((Inclinacion + 0x5a) % 0x168);
		int w = datos.Ancho, h = datos.Alto;
		if (g < 0xe1 && g < 0x13b && 0x2c < g)
		{
			if (g < 0x87)
			{
				for (var f = h - 1; f >= 0; f--)
					for (var c = 0; c < w; c++) Celda(p, c, f, datos.Altura(c, f));
			}
			else
			{
				for (var c = 0; c < w; c++)
					for (var f = 0; f < h; f++) Celda(p, c, f, datos.Altura(c, f));
			}
		}
		else if (g >= 0xe1 && g < 0x13b)
		{
			for (var f = 0; f < h; f++)
				for (var c = 0; c < w; c++) Celda(p, c, f, datos.Altura(c, f));
		}
		else
		{
			for (var c = w - 1; c >= 0; c--)
				for (var f = 0; f < h; f++) Celda(p, c, f, datos.Altura(c, f));
		}

		for (var j = 0; j < datos.Campamentos; j++)
			Campamento(p, j);
		if (datos.Gira)
			Giro++;
	}
}
