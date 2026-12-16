using Godot;

namespace OpenArsenal.Godot.Juego;

/// <summary>Las opciones propias del remake (no existen en el exe, así que no van en <c>arsenal2.cfg</c>, cuyo formato es el del exe): el archivo
/// <c>user://remake.cfg</c> (ConfigFile de Godot).</summary>
public static class OpcionesRemake
{
	const string Archivo = "user://remake.cfg";

	/// <summary>Píxeles de pantalla por píxel de la interfaz de la partida (HUD, carpetas, minimapa): 2 por omisión, mientras el mapa sigue a 1×1
	/// (decisión del proyecto, a la espera de un zoom más fino). Sección «interfaz», clave «escala».</summary>
	public static float EscalaInterfaz
	{
		get
		{
			var c = new ConfigFile();
			return c.Load(Archivo) == Error.Ok ? Mathf.Clamp((float)(double)c.GetValue("interfaz", "escala", 2.0), 1f, 4f) : 2f;
		}
	}

	/// <summary>Jugar a pantalla completa (el exe siempre lo hacía) o en ventana (falso por omisión). Sección «video», clave «pantalla_completa»;
	/// lo cambia el renglón «Full Screen» de Display Size.</summary>
	public static bool PantallaCompleta
	{
		get
		{
			var c = new ConfigFile();
			return c.Load(Archivo) == Error.Ok && (bool)c.GetValue("video", "pantalla_completa", false);
		}
		set
		{
			var c = new ConfigFile();
			c.Load(Archivo);
			c.SetValue("video", "pantalla_completa", value);
			c.Save(Archivo);
		}
	}

	/// <summary>Buscar en GitHub si hay versión nueva al abrir el juego (cierto por omisión). Sección «actualizacion», clave «buscar».</summary>
	public static bool BuscarActualizaciones
	{
		get
		{
			var c = new ConfigFile();
			return c.Load(Archivo) != Error.Ok || (bool)c.GetValue("actualizacion", "buscar", true);
		}
	}

	/// <summary>La versión a la que el jugador dijo que no, y el día: «0.2.3 2026-12-16». Sección «actualizacion», clave «pospuesta».</summary>
	public static string ActualizacionPospuesta
	{
		get
		{
			var c = new ConfigFile();
			return c.Load(Archivo) == Error.Ok ? c.GetValue("actualizacion", "pospuesta", "").AsString() : "";
		}
		set
		{
			var c = new ConfigFile();
			c.Load(Archivo);
			c.SetValue("actualizacion", "pospuesta", value);
			c.Save(Archivo);
		}
	}
}
