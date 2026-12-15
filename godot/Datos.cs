using System.Linq;
using System.IO;
using Godot;

namespace OpenArsenal.Godot
{
	/// <summary>Dónde están los datos del juego: <c>originales/</c> (atlas de sprites, terreno y paleta) y <c>recursos/V2</c> (mapas, textos, sonidos). Se buscan
	/// en este orden: la variable OPENARSENAL_DATOS; hacia arriba desde el proyecto (en el editor) o desde el ejecutable (los exportes de
	/// herramientas/exportar-godot.sh los dejan junto al binario); y la carpeta del usuario (<see cref="DirUsuario"/>/datos), donde el primer arranque
	/// importa la copia original del jugador (<see cref="Instalacion.PantallaOriginal"/>). El remake no lleva datos originales.</summary>
	public static class Datos
	{
		static string originales, v2;

		/// <summary>Carpeta de datos propios del remake en el perfil del usuario (XDG_DATA_HOME/OpenArsenal, %APPDATA%\OpenArsenal, ~/Library/Application Support/OpenArsenal).</summary>
		public static string DirUsuario => EsAndroid ? ProjectSettings.GlobalizePath("user://") : Path.Combine(OS.GetDataDir(), "OpenArsenal");

		/// <summary>Android: no hay carpeta junto al ejecutable y los datos propios viven en user:// (la carpeta privada de la app).</summary>
		public static bool EsAndroid => OS.GetName() == "Android";

		/// <summary>Donde el importador deja los datos de la copia original.</summary>
		public static string DirImportado => Path.Combine(DirUsuario, "datos");

		/// <summary>Las pistas de audio del CD de Taste of Power que el jugador importó (opcional; fuera de <see cref="DirImportado"/> para que reimportar el juego no las borre).</summary>
		public static string DirCd => Path.Combine(DirUsuario, "musica-cd");

		/// <summary>La ruta de la copia original que el jugador eligió (para reimportar sin preguntar).</summary>
		public static string ArchivoOriginal => EsAndroid ? Path.Combine(DirUsuario, "original.txt") : Path.Combine(OS.GetConfigDir(), "OpenArsenal", "original.txt");

		/// <summary>DAT_004d3600 (+0x40 de arsenal2.cfg): la lengua del juego, «eng», «fra» o «ger» (FUN_004594ed).</summary>
		public static string Lengua => OpenArsenal.Motor.Infra.Idioma.Sufijo(Juego.ConfiguracionJuego.Actual.Bytes[0x40]);

		/// <summary>La carpeta de los textos de la lengua del juego (con su separador final).</summary>
		public static string DirTextos => Path.Combine(V2(), "datos", "textos", Lengua) + Path.DirectorySeparatorChar;

		/// <summary>Un texto de la lengua del juego: «&lt;nombre&gt;.&lt;lengua&gt;» (messages, help, credits, citation…).</summary>
		public static string Texto(string nombre) => DirTextos + nombre + "." + Lengua;

		/// <summary>Las tablas del exe que lee la enciclopedia (unidades, aviones, armas): viajan con el juego en res://datos (las escribe herramientas/widgets-exe.py enciclopedia).</summary>
		public static System.Text.Json.JsonElement TablasEnciclopedia() =>
			tablasEnciclopedia ??= System.Text.Json.JsonDocument.Parse(global::Godot.FileAccess.GetFileAsString("res://datos/enciclopedia-tablas.json")).RootElement.GetProperty("tablas");
		static System.Text.Json.JsonElement? tablasEnciclopedia;

		/// <summary>FUN_0044309b: las líneas de «messages» con cada '#' cambiado por '\r' (el salto de línea de los textos del juego).</summary>
		public static string[] Mensajes() =>
			System.IO.File.ReadAllText(Texto("messages"), System.Text.Encoding.Latin1).Split("\r\n").Select(l => l.Replace('#', '\r')).ToArray();

		/// <summary>Olvida lo resuelto (tras importar).</summary>
		public static void Reiniciar() { originales = v2 = null; adf = null; adfBuscado = false; }

		static byte[] adf;
		static bool adfBuscado;

		/// <summary>El arsenal2.adf de la copia original del jugador (la música de la rocola sale de él): el que dejó el importador o la copia del jugador de la
		/// que se importó; null (con su aviso en el log) si no hay ninguno.</summary>
		public static byte[] Adf()
		{
			if (adfBuscado)
				return adf;
			adfBuscado = true;
			try
			{
				var guardado = Path.Combine(DirImportado, "arsenal2.adf");
				if (File.Exists(guardado))
					adf = File.ReadAllBytes(guardado);
				else if (File.Exists(ArchivoOriginal))
					adf = Importador.Origen.Localizar(File.ReadAllText(ArchivoOriginal).Trim(), out _)?.Adf;
				else if (!Originales().StartsWith(DirImportado) && Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".arsenal", "arsenal2.adf") is { } dev && File.Exists(dev))
				{
					// corrida desde el repo (los datos no son los importados): nadie pasó por la pantalla de la copia original, así que no hay
					// original.txt; el .adf es la copia del propio desarrollador, junto al exe de los diferenciales
					adf = File.ReadAllBytes(dev);
					GD.Print("[openarsenal] arsenal2.adf de ~/.arsenal (corrida desde el repo)");
				}
			}
			catch (System.Exception e) when (e is IOException or System.UnauthorizedAccessException or InvalidDataException)
			{
				GD.PrintErr($"[openarsenal] no se pudo leer el arsenal2.adf: {e.Message}");
			}

			if (adf == null)
				GD.Print("[openarsenal] sin arsenal2.adf de la copia original: la rocola solo lista la carpeta de música del jugador");
			return adf;
		}

		/// <summary>¿Están los datos que el juego lee?</summary>
		public static bool Disponible => Directory.Exists(Originales()) && V2() != null;

		static string Base() => EsAndroid ? null : OS.HasFeature("editor") ? ProjectSettings.GlobalizePath("res://") : OS.GetExecutablePath().GetBaseDir();

		/// <summary>Carpeta <c>originales</c> (o dónde estaría en la del usuario si falta).</summary>
		public static string Originales(string relativa = "") => Path.Combine(originales ??= Variable("originales") ?? Buscar(Base(), "originales")
			?? Path.Combine(DirImportado, "originales"), relativa);

		/// <summary>Carpeta <c>recursos/V2</c> (null si no existe).</summary>
		public static string V2(string relativa = "")
		{
			v2 ??= Variable(Path.Combine("recursos", "V2")) ?? (Buscar(Base(), Path.Combine("recursos", "V2", "mapas")) is { } d ? Path.GetDirectoryName(d)
				: Directory.Exists(Path.Combine(DirImportado, "recursos", "V2", "mapas")) ? Path.Combine(DirImportado, "recursos", "V2") : null);
			return v2 == null ? null : Path.Combine(v2, relativa);
		}

		static string Variable(string hijo) =>
			System.Environment.GetEnvironmentVariable("OPENARSENAL_DATOS") is { Length: > 0 } r && Directory.Exists(Path.Combine(r, hijo)) ? Path.Combine(r, hijo) : null;

		static string Buscar(string desde, string hijo)
		{
			if (string.IsNullOrEmpty(desde))
				return null;
			for (var d = new DirectoryInfo(desde); d != null; d = d.Parent)
				if (Directory.Exists(Path.Combine(d.FullName, hijo)))
					return Path.Combine(d.FullName, hijo);
			return null;
		}
	}
}
