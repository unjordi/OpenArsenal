using System.Collections.Generic;
using System.Text;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>La ventana de eco del generador de mapas ("EchoWindow"): una
/// lista de líneas de progreso ("rise mountains", "plant forest"…) dibujadas una bajo otra, con un máximo de líneas.</summary>
public sealed class VentanaEco : Win
{
	public byte Modo;        // +0x40: la alineación de cada línea
	public byte MaxLineas;   // +0x41
	public readonly List<string> Lineas = new();   // lista +0x44, con su cuenta en +0x50

	/// <summary>Constructor (FUN_0043b53b, vtable 0x4aa6a0). Los destructores FUN_0043b620 / FUN_0043b63c solo liberan la lista de líneas: la recoge el GC.</summary>
	public VentanaEco(Interfaz ui, ushort id, short x, short y, short ancho, short alto, byte maxLineas, byte fuente, uint color, byte modo)
		: base(ui, id, x, y, ancho, alto, 0, 0, fuente, color, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
	{
		Modo = modo;
		MaxLineas = maxLineas;
	}

	/// <summary>vslot 0x8.</summary>
	public override string Nombre() { Traza(0x08); return "EchoWinObj"; }

	/// <summary>FUN_004348d3: sin texto vacía la lista; con texto añade una copia (a lo más 254 caracteres, FUN_00471a04) al final y quita las primeras mientras
	/// haya más que <see cref="MaxLineas"/>.</summary>
	public void Anadir(string texto)
	{
		if (texto == null)
		{
			Lineas.Clear();
			return;
		}

		Lineas.Add(texto.Length > 254 ? texto.Substring(0, 254) : texto);
		while (Lineas.Count > MaxLineas)
			Lineas.RemoveAt(0);
	}

	/// <summary>vslot 0x18 (FUN_0043b59f): cada línea medida con FUN_0041e413 y escrita con FUN_0041e473 desde (X0, Y0), una bajo otra a alto + 1.</summary>
	public override void Dibujar(IPintor p)
	{
		Traza(0x18);
		int y = Y0;
		foreach (var l in Lineas)
		{
			Ui.Fuentes.MedirFormato(Encoding.Latin1.GetBytes(l + "\0"), out var ancho, out var alto, Fuente);
			p.TextoFormato(X0, y, ancho, alto, l, Fuente, ColorFondo, Modo);
			y += 1 + alto;
		}
	}
}
