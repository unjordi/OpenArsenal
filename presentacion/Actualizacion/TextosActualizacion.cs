namespace OpenArsenal.Presentacion.Actualizacion;

/// <summary>Los textos de la actualización en las lenguas del juego (0 inglés, 1 francés, 2 alemán). No son del original.</summary>
public static class TextosActualizacion
{
	public static string Pregunta(byte lengua, string nueva, string actual) => lengua switch
	{
		1 => $"OpenArsenal {nueva} est disponible (vous avez {actual}). Mettre à jour maintenant ?",
		2 => $"OpenArsenal {nueva} ist verfügbar (Sie haben {actual}). Jetzt aktualisieren?",
		_ => $"OpenArsenal {nueva} is available (you have {actual}). Update now?",
	};

	public static string AbrirPagina(byte lengua, string nueva) => lengua switch
	{
		1 => $"OpenArsenal {nueva} est disponible. Ouvrir la page de téléchargement ?",
		2 => $"OpenArsenal {nueva} ist verfügbar. Download-Seite öffnen?",
		_ => $"OpenArsenal {nueva} is available. Open the download page?",
	};

	public static string Bajando(byte lengua, int ciento) => lengua switch
	{
		1 => $"Téléchargement... {ciento} %",
		2 => $"Wird geladen... {ciento} %",
		_ => $"Downloading... {ciento} %",
	};

	public static string Fallo(byte lengua) => lengua switch
	{
		1 => "La mise à jour a échoué. Ouvrir la page de téléchargement ?",
		2 => "Die Aktualisierung ist fehlgeschlagen. Download-Seite öffnen?",
		_ => "The update failed. Open the download page?",
	};
}
