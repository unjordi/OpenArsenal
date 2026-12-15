using Godot;

namespace OpenArsenal.Godot
{
	/// <summary>La versión de OpenArsenal es «0.ÉPICA.BUILD» (config/version de project.godot, que cambia herramientas/version.sh). En el juego sale como la siguiente del
	/// original, «2.ÉPICA.BUILD», con la letra de la copia con la que corre: 0.2.1 es la 2.2.1D con los datos de la V2.0D y la 2.2.1H con los de la V2.0H, sin letra si
	/// no se conoce. El exe muestra la suya («v2.D»).</summary>
	public static class VersionJuego
	{
		static bool anotada;

		public static string Numero => ProjectSettings.GetSetting("application/config/version").AsString();

		/// <summary>Lo importado por el jugador trae su huella; los datos junto al binario (las corridas desde el repo y los builds de prueba) son los de la V2.0D.</summary>
		public static string Letra => Datos.Originales().StartsWith(Datos.DirImportado) ? Importador.Importador.Letra(Datos.DirImportado) : "D";

		/// <summary>La que se ve en el juego: 2.2.1D.</summary>
		public static string Completa => "2" + Numero[Numero.IndexOf('.')..] + Letra;

		/// <summary>Una línea en el registro, una vez por corrida: con qué versión y en qué sistema se vio un bug.</summary>
		public static void Anotar()
		{
			if (anotada)
				return;
			anotada = true;
			GD.Print($"[openarsenal] versión {Completa} (OpenArsenal {Numero}) · {OS.GetName()} {OS.GetVersion()} · {OS.GetProcessorName()}");
		}
	}
}
