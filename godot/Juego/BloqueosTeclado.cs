using System.IO;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Juego;

/// <summary>Los bloqueos del sistema (bloq mayús, bloq num, bloq despl) que el exe lee con GetKeyState al arrancar y al activarse la
/// ventana (FUN_0042bacf / FUN_0042bfcf → Teclado.Reiniciar). Godot no los expone: en Linux se leen de los LED del teclado
/// (/sys/class/leds/*::capslock, numlock, scrolllock); donde no hay, se conserva el estado que la propia ventana contó (las teclas de
/// bloqueo alternan al soltarse, FUN_0042bf1a).</summary>
public static class BloqueosTeclado
{
	/// <summary>Reinicia las banderas del teclado con los bloqueos actuales y sin modificadores.</summary>
	public static void Aplicar(Teclado t) => Aplicar(t, "/sys/class/leds");

	public static void Aplicar(Teclado t, string leds)
	{
		var (m, n, d) = Leer(leds);
		t.Reiniciar(m ?? (t.Banderas & 0x40) != 0, n ?? (t.Banderas & 0x80) != 0, d ?? (t.Banderas & 0x100) != 0);
	}

	/// <summary>Estado de cada LED, o null si el sistema no lo da.</summary>
	public static (bool? mayus, bool? num, bool? despl) Leer(string leds) =>
		(Led(leds, "capslock"), Led(leds, "numlock"), Led(leds, "scrolllock"));

	static bool? Led(string leds, string nombre)
	{
		try
		{
			if (!Directory.Exists(leds)) return null;
			bool? r = null;
			foreach (var d in Directory.GetDirectories(leds, "*::" + nombre))
				if (int.TryParse(File.ReadAllText(Path.Combine(d, "brightness")).Trim(), out var b))
					r = (r ?? false) || b > 0;
			return r;
		}
		catch (System.Exception) { return null; }
	}
}
