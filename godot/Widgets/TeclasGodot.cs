using Godot;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Widgets;

/// <summary>Las teclas de Godot al teclado del exe (FUN_0047b1ff: WM_KEYDOWN → FUN_0042bae1, WM_KEYUP → FUN_0042bf1a), el mismo en los menús, la partida y el
/// fin: cada pantalla toma de la cola la tecla del cuadro (FUN_0042ba4f, <see cref="Teclado.Tomar"/>).</summary>
public static class TeclasGodot
{
	/// <summary>Una tecla pulsada o soltada. La autorrepetición también entra a la cola, como cada WM_KEYDOWN repetido. NOTA DEL REMAKE: la tabla del exe da el
	/// carácter del teclado inglés; con <paramref name="texto"/> (se escribe en un campo) y en los signos vale el de la distribución del jugador.</summary>
	public static void Recibir(Teclado t, InputEventKey k, bool texto)
	{
		var vk = Virtual(k.Keycode);
		if (!k.Pressed)
		{
			if (vk != 0)
				t.Soltar(vk);
			return;
		}

		if ((t.Banderas & 0x3c) == 0 && k.Unicode is > 0x20 and <= 0xff && (texto || vk == 0 || vk >= 0xba))
			t.Encolar((ushort)k.Unicode);
		else if (vk != 0)
			t.Pulsar(vk);
	}

	/// <summary>La tecla virtual de Windows de una tecla de Godot; 0 si no tiene.</summary>
	static int Virtual(Key k) => k switch
	{
		Key.Backspace => 8, Key.Tab => 9, Key.Enter or Key.KpEnter => 0x0d, Key.Shift => 0x10, Key.Ctrl => 0x11, Key.Alt => 0x12, Key.Pause => 0x13,
		Key.Escape => 0x1b, Key.Space => 0x20, Key.Left => 0x25, Key.Up => 0x26, Key.Right => 0x27, Key.Down => 0x28, Key.Delete => 0x2e,
		>= Key.Key0 and <= Key.Key9 => (int)k, >= Key.A and <= Key.Z => (int)k, Key.KpAdd => 0x6b, Key.KpSubtract => 0x6d,
		>= Key.F1 and <= Key.F12 => 0x70 + (int)(k - Key.F1), Key.Equal or Key.Plus => 0xbb, Key.Minus => 0xbd,
		>= Key.Kp0 and <= Key.Kp9 => 0x60 + (int)(k - Key.Kp0), Key.KpMultiply => 0x6a, Key.KpPeriod => 0x6c, Key.KpDivide => 0x6f,
		Key.Semicolon => 0xba, Key.Comma => 0xbc, Key.Period => 0xbe, Key.Slash => 0xbf, Key.Quoteleft => 0xc0, Key.Bracketleft => 0xdb,
		Key.Backslash => 0xdc, Key.Bracketright => 0xdd, Key.Apostrophe => 0xde,
		Key.Pageup => 0x21, Key.Pagedown => 0x22, Key.End => 0x23, Key.Home => 0x24, Key.Insert => 0x2d,
		Key.Capslock => 0x14, Key.Numlock => 0x90, Key.Scrolllock => 0x91, _ => 0,
	};
}
