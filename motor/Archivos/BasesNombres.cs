using System.IO;
using System.Linq;
using System.Text;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Archivos
{
	// BASES DE NOMBRES de las unidades: cada *.nam (ARSENAL NAME FILE) en orden alfabético; línea 2 =
	// nacionalidad, luego un nombre por línea no vacía, recortado a 24 B.
	public static class BasesNombres
	{
		// FUN_004437aa = FUN_004434bc (recorre los *.nam) + FUN_0044378a (los textos «messages», godot/Datos.cs): FUN_004433a5 lee cada archivo y crea su
		// entrada con FUN_00443196 (la nacionalidad de la línea 2 y la lista de nombres no vacíos)
		public static Nombres Leer(string carpeta)
		{
			var latin1 = Encoding.Latin1;
			return new Nombres(Directory.GetFiles(carpeta, "*.nam").OrderBy(f => Path.GetFileName(f), System.StringComparer.Ordinal).Select(f =>
			{
				var l = File.ReadAllText(f, latin1).Replace("\r", "").Split('\n');
				var nombres = l.Skip(2).Where(x => x.Trim().Length > 0).Select(x => x.Length > 24 ? x[..24] : x).ToArray();
				return (l.Length > 1 ? l[1] : "", nombres);
			}));
		}
	}
}
