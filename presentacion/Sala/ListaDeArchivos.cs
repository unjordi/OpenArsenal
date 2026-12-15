using System.Collections.Generic;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Una entrada de la lista de archivos ("FileObj", vtable 0x4b1b5c): Win 0x35 con su nombre (+0x40) y su color
/// (+0x44): el dado, o el de carpeta (DAT_004d3cb8) si el nombre termina en '\'. Ayuda 0x3d1 si queda en blanco (archivo), 0x3d3 si es
/// «..\» y 0x3d2 si es otra carpeta.</summary>
public sealed class FileWin : Win
{
	public readonly string Archivo;   // +0x40
	public uint Color;                // +0x44
	readonly uint colorCarpeta;       // DAT_004d3cb8

	// FUN_0046a665: constructor de FileWin
	public FileWin(Interfaz ui, short x, short y, short ancho, short alto, string archivo, uint color, uint colorCarpeta)
		: base(ui, 0x35, x, y, ancho, alto, 0x400, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Archivo = archivo;
		this.colorCarpeta = colorCarpeta;
		Color = archivo.EndsWith('\\') ? colorCarpeta : color;
		Ayuda = (ushort)(Color == ui.Blanco ? 0x3d1 : archivo == "..\\" ? 0x3d3 : 0x3d2);
	}

	public override string Nombre() { Traza(0x08); return "FileObj"; }

	/// <summary>vslot 0xf4 (FUN_0046a76f): en el explorador (el padre de su lista), una carpeta (su color) navega a la ruta + su nombre y
	/// un archivo (blanco) va a la rocola (~FUN_0046ac16, <see cref="Explorador.AlElegirArchivo"/>) con esa ruta.</summary>
	public override void Accion()
	{
		Traza(0xf4);
		if (Padre?.Padre?.Padre is not Explorador e)
			return;
		if (Color == colorCarpeta)
			e.Navegar(e.Ruta + Archivo);
		else if (Color == Ui.Blanco)
			e.AlElegirArchivo?.Invoke(e.Ruta + Archivo);
	}

	/// <summary>vslot 0x18 (FUN_0046a718): bajo el ratón (estado 4) rellena su rectángulo de granate (DAT_004d3998); luego su nombre con
	/// contorno negro en (x0 + 2, centro y), en su color, modo 0xd y fuente 9.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		if ((Estado & 4) != 0)
			p.Rectangulo(X0, Y0, X1, Y1, Ui.Granate);
		p.TextoSombra(X0 + 2, CentroY(), Archivo, Color, 0xd, 9, Ui.Negro);
	}
}

/// <summary>Lista de archivos ("FileListObj", vtable 0x4b19f0): lista vertical 0x10a que consume la lista global de nombres
/// (DAT_004c7b40) en orden, una entrada cada <paramref name="altoFila"/> px de su ancho; si no caben, el tope es lo que sobra (negativo).</summary>
public sealed class FileList : ScrollPanel
{
	// FUN_0046a5c6: constructor de FileList
	public FileList(Interfaz ui, short x, short y, short ancho, short alto, short altoFila, List<string> lista, uint colorCarpeta)
		: base(ui, 0x10a, x, y, ancho, alto, 0, 0, true)
	{
		short fila = 0;
		while (lista.Count != 0)
		{
			Agregar(new FileWin(ui, 0, fila, ancho, altoFila, lista[0], ui.Blanco, colorCarpeta));
			lista.RemoveAt(0);
			fila += altoFila;
		}

		var resto = (short)(alto - fila);
		if (resto < 0)
			Tope = resto;
	}

	public override string Nombre() { Traza(0x08); return "FileListObj"; }

	/// <summary>FUN_0046a4dd: panel <paramref name="id"/> (estilo 0x50, borde rojo claro DAT_004d39a0 y rojo oscuro DAT_004d3684) con la
	/// lista en (0xd, 1) de (ancho − 0xe) × (alto − 2) y sus flechas 0xb (1, 1) y 0xc (1, alto − 0xd), de 0xc × 0xc, sprites 0x16b4/0x16b5.</summary>
	public static Panel Crear(Interfaz ui, ushort id, short x, short y, short ancho, short alto, short altoFila, List<string> lista, uint colorCarpeta)
	{
		var p = new Panel(ui, id, x, y, ancho, alto, 0x50, ui.Negro, ui.RojoClaro, ui.RojoOscuro, 6);
		var l = new FileList(ui, 0xd, 1, (short)(ancho - 0xe), (short)(alto - 2), altoFila, lista, colorCarpeta);
		p.Agregar(l);
		p.Agregar(new ScrollBtn(ui, l, 0xb, 1, 1, 0xc, 0xc, 0x16b4));
		p.Agregar(new ScrollBtn(ui, l, 0xc, 1, (short)(alto - 0xd), 0xc, 0xc, 0x16b5));
		return p;
	}
}
