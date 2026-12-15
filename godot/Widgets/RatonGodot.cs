using Godot;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Widgets;

/// <summary>Los botones del ratón de Godot en el del exe (FUN_0047b1ff), para todas las pantallas. La rueda no existe en el exe.</summary>
public static class RatonGodot
{
	public static void Boton(Raton raton, InputEvent e)
	{
		if (e is not InputEventMouseButton b)
			return;
		ushort bit = b.ButtonIndex switch { MouseButton.Left => 1, MouseButton.Right => 2, MouseButton.Middle => 4, _ => 0 };
		if (bit != 0)
			raton.Boton(bit, b.Pressed);
	}
}
