using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;

namespace OpenArsenal.Godot.Juego;

/// <summary>Los niveles de campaña que el jugador ganó, como escenarios sueltos en user://escenarios. FUN_004410fc copia al ganar «&lt;nombre&gt;.asf»
/// como «&lt;nombre&gt;.agf» dentro de arsenal2.adf (FUN_00402756) y desde entonces Play → New Game lo lista; NOTA DEL REMAKE: la copia va a la carpeta
/// del jugador, no al .adf.</summary>
public static class EscenariosDesbloqueados
{
	public static string Carpeta
	{
		get
		{
			var c = Path.Combine(OS.GetUserDataDir(), "escenarios");
			Directory.CreateDirectory(c);
			return c;
		}
	}

	/// <summary>Si ya hay un «&lt;nombre&gt;.agf»: entre los escenarios originales o los desbloqueados.</summary>
	public static bool Existe(string nombre) =>
		!string.IsNullOrEmpty(nombre) && (File.Exists(Path.Combine(Carpeta, nombre + ".agf")) || Datos.V2("mapas") is { } m && File.Exists(Path.Combine(m, nombre + ".agf")));

	/// <summary>El nivel ganado queda como escenario suelto (si su .asf existe y aún no hay un .agf con ese nombre): FUN_00402756, a la carpeta en vez del .adf.</summary>
	public static void Desbloquear(string asf, string nombre)
	{
		if (string.IsNullOrEmpty(nombre) || !File.Exists(asf) || Existe(nombre))
			return;
		File.Copy(asf, Path.Combine(Carpeta, nombre + ".agf"));
		GD.Print($"[openarsenal] campaña: {nombre} desbloqueado en New Game");
	}

	/// <summary>Los .agf de New Game: los originales y los desbloqueados, ordenados juntos por nombre (FUN_00403411 con la carpeta y el .adf).</summary>
	public static IEnumerable<string> Todos(string dirOriginales)
	{
		var l = new List<string>();
		if (dirOriginales != null && Directory.Exists(dirOriginales))
			l.AddRange(Directory.GetFiles(dirOriginales, "*.agf"));
		l.AddRange(Directory.GetFiles(Carpeta, "*.agf"));
		return l.OrderBy(r => Path.GetFileName(r).ToLowerInvariant(), System.StringComparer.Ordinal);
	}
}
