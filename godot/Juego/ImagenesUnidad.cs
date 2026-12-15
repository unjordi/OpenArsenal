using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using OpenArsenal.Logica.Puntuacion;

namespace OpenArsenal.Godot.Juego;

/// <summary>La imagen de una unidad en los documentos ({device n}: menus[u16 en 0x4b9216 + tipo·0x54], la misma lámina de la ficha de la enciclopedia),
/// de la tabla de unidades del exe que la enciclopedia ya usa.</summary>
static class ImagenesUnidad
{
	static ushort[] laminas;

	[ModuleInitializer]
	internal static void Registrar() => MaquetaDocumento.Lamina = De;

	static int De(int tipo)
	{
		laminas ??= Cargar();
		return tipo >= 0 && tipo < laminas.Length ? laminas[tipo] : 0;
	}

	static ushort[] Cargar()
	{
		var unidades = Datos.TablasEnciclopedia().GetProperty("unidades");
		return unidades.EnumerateArray().Select(r => { var b = r.EnumerateArray().Select(v => (byte)v.GetInt32()).ToArray(); return (ushort)(b[0x36] | b[0x37] << 8); }).ToArray();
	}
}
