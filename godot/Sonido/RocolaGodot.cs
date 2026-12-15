using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Presentacion.Sonido;

namespace OpenArsenal.Godot.Sonido;

/// <summary>El decodificador de MP3 de la rocola (la frontera de FUN_0044b0ec y el objeto DAT_004d2648) con un AudioStreamMP3 de Godot. Las rutas
/// llegan como las guarda la rocola (carpetas con «\», relativas a user://); el volumen de la música (DAT_004d3646, de 0 a 128) sale de
/// <see cref="Volumen"/>. Las dos líneas de la etiqueta son el nombre del archivo (Godot no lee la etiqueta ID3).</summary>
public partial class ReproductorMp3Godot : Node, IReproductorMp3
{
	AudioStreamPlayer jugador;
	public System.Func<int> Volumen = () => 128;
	public string Campo1 { get; private set; } = "";
	public string Campo2 { get; private set; } = "";
	public bool Cargando => false;
	public string Reproduciendo;
	int ultimoVolumen = -1;

	public override void _Ready()
	{
		Altavoz.BusWave();
		jugador = new AudioStreamPlayer { Bus = "Wave" };   // el exe saca la música por el mezclador, bajo la línea Wave
		AddChild(jugador);
	}

	public override void _Process(double delta)
	{
		if (jugador != null)
		{
			jugador.VolumeDb = Volumen() <= 0 ? -80 : Mathf.LinearToDb(Volumen() / 128f);
			if (Volumen() != ultimoVolumen && System.Environment.GetEnvironmentVariable("OPENARSENAL_LOG_SONIDO") == "1")
				GD.Print($"[sonido] u={Time.GetUnixTimeFromSystem():F3} musica-volumen={Volumen()} db={jugador.VolumeDb:F1}");
			ultimoVolumen = Volumen();
		}
	}

	/// <summary>Prefijo de la ruta de una pista del CD de Taste of Power en la lista de la rocola («cd:cd-track02.wav»).</summary>
	public const string PrefijoCd = "cd:";

	static AudioStream ArmarFlujo(string archivo)
	{
		var datos = File.ReadAllBytes(archivo);
		switch (Path.GetExtension(archivo).ToLowerInvariant())
		{
			case ".wav":   // la que escribe el importador: RIFF de 44 bytes, 16 bits, estéreo, 44 100 Hz
				var pcm = new byte[datos.Length - 44];
				System.Array.Copy(datos, 44, pcm, 0, pcm.Length);
				return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, Stereo = true, MixRate = 44100, Data = pcm };
			case ".ogg":
				return AudioStreamOggVorbis.LoadFromBuffer(datos);
			default:
				return new AudioStreamMP3 { Data = datos };
		}
	}

	public static string Resolver(string ruta) => DiscosRocola.Resolver(ruta);

	public bool Reproducir(string ruta)
	{
		byte[] datos;
		string archivo;
		if (ruta.StartsWith(PrefijoCd))
		{
			archivo = Path.Combine(Datos.DirCd, ruta[PrefijoCd.Length..]);
			if (!File.Exists(archivo))
				return false;
			var flujo = ArmarFlujo(archivo);
			if (flujo == null || flujo.GetLength() <= 0)
				return false;
			jugador.Stream = flujo;
			jugador.StreamPaused = false;
			jugador.Play();
			Campo1 = Path.GetFileNameWithoutExtension(archivo);
			Campo2 = "";
			Reproduciendo = archivo;
			return true;
		}

		if (ruta.StartsWith(OpenArsenal.Motor.Infra.MusicaAdf.Prefijo))
		{
			archivo = ruta[OpenArsenal.Motor.Infra.MusicaAdf.Prefijo.Length..];
			datos = Datos.Adf() is { } adf ? OpenArsenal.Motor.Infra.MusicaAdf.Extraer(adf, archivo) : null;
			if (datos == null)
				return false;
		}
		else
		{
			archivo = Resolver(ruta);
			if (!File.Exists(archivo))
				return false;
			datos = File.ReadAllBytes(archivo);
		}

		var mp3 = new AudioStreamMP3 { Data = datos };
		if (mp3.GetLength() <= 0)
			return false;
		jugador.Stream = mp3;
		jugador.StreamPaused = false;
		jugador.Play();
		if (System.Environment.GetEnvironmentVariable("OPENARSENAL_LOG_SONIDO") == "1")
			GD.Print($"[sonido] u={Time.GetUnixTimeFromSystem():F3} musica={archivo} vol={Volumen()}");
		Campo1 = Path.GetFileNameWithoutExtension(archivo);
		Campo2 = "";
		Reproduciendo = archivo;
		return true;
	}

	public bool Detener() { jugador.Stop(); Reproduciendo = null; return true; }
	public bool Pausar() { jugador.StreamPaused = true; return true; }
	public bool Reanudar() { jugador.StreamPaused = false; return true; }
	public bool SigueSonando() => jugador.Playing || jugador.StreamPaused;
	public bool Iniciar() => true;
	public void Cerrar() => jugador?.Stop();
	public double Posicion => jugador?.GetPlaybackPosition() ?? 0;
}

/// <summary>playlist.txt (en user://) y los *.mp3 de la carpeta del jugador (user://musica/, que se crea vacía) que la rocola lista cuando no hay
/// lista. El remake no trae música: sin canciones la carpeta MUSIC queda vacía.</summary>
public sealed class ArchivosRocolaGodot : IArchivosRocola
{
	public const string CarpetaMusica = "musica\\";
	/// <summary>La carpeta de datos del jugador: las rutas de la rocola son relativas a ella.</summary>
	public static string Raiz
	{
		get
		{
			var r = OS.GetUserDataDir();
			Directory.CreateDirectory(Path.Combine(r, "musica"));
			return r;
		}
	}
	readonly string lista = Path.Combine(OS.GetUserDataDir(), "playlist.txt");

	public IReadOnlyList<string> LeerLista() => File.Exists(lista) ? File.ReadAllLines(lista).Where(l => l.Length > 0).ToList() : new List<string>();

	/// <summary>Las de alexel del arsenal2.adf de la copia del jugador (en el orden del exe), las pistas del CD de Taste of Power importadas (en orden de
	/// pista) y las de su carpeta de música.</summary>
	public IReadOnlyList<string> ListarMp3()
	{
		var r = OpenArsenal.Motor.Infra.MusicaAdf.Canciones(Datos.Adf()).Select(n => OpenArsenal.Motor.Infra.MusicaAdf.Prefijo + n).ToList();
		var d = Path.Combine(Raiz, "musica");
		r.AddRange(OpenArsenal.Importador.CdAudio.Pistas(Datos.DirCd).Select(n => ReproductorMp3Godot.PrefijoCd + n));
		if (Directory.Exists(d))
			r.AddRange(Directory.GetFiles(d, "*.mp3").OrderBy(f => f, System.StringComparer.Ordinal).Select(f => CarpetaMusica + Path.GetFileName(f)));
		return r;
	}

	public void BorrarLista() { if (File.Exists(lista)) File.Delete(lista); }
	public void AgregarLinea(string ruta) => File.AppendAllText(lista, ruta + "\n");
}

/// <summary>Los discos del explorador de canciones (GetLogicalDrives y GetDriveTypeA en FUN_0046a984). En Windows, los del sistema. NOTA DEL REMAKE: macOS y
/// Linux no tienen letras: C: es la carpeta personal y D: la raíz del sistema. Lo demás es relativo a la carpeta de datos del juego (user://).</summary>
public static class DiscosRocola
{
	static readonly bool Letras = System.OperatingSystem.IsWindows();

	public static uint Unidades()
	{
		if (!Letras)
			return 1u << 2 | 1u << 3;
		var u = 0u;
		foreach (var d in DriveInfo.GetDrives())
			if (d.Name.Length > 0 && char.ToUpperInvariant(d.Name[0]) is >= 'A' and <= 'Z' and var c)
				u |= 1u << (c - 'A');
		return u;
	}

	/// <summary>3 = disco fijo, el único que lista el explorador; los extraíbles y los de red del jugador cuentan como fijos para que pueda elegirlos.</summary>
	public static uint Tipo(string raiz)
	{
		if (!Letras)
			return 3;
		try { return new DriveInfo(raiz) is { IsReady: true, DriveType: DriveType.Fixed or DriveType.Removable or DriveType.Network } ? 3u : 1u; }
		catch (System.Exception) { return 1; }
	}

	/// <summary>La ruta del disco de una ruta de la rocola (con «\»).</summary>
	public static string Resolver(string ruta)
	{
		if (ruta.Length > 2 && char.IsAsciiLetter(ruta[0]) && ruta[1] == ':' && ruta[2] == '\\')
			return Letras ? ruta : Path.Combine(ruta[0] is 'C' or 'c' ? System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile) : "/",
				ruta[3..].Replace('\\', '/'));
		return Path.Combine(ArchivosRocolaGodot.Raiz, ruta.Replace('\\', '/'));
	}
}

/// <summary>El listado del explorador de canciones (FUN_00403411 sobre el disco): los archivos que cuadran con el patrón y, con la bandera 0x10, las
/// carpetas con «\» al final. Lo que el jugador no puede leer no sale.</summary>
public static class ListadoRocolaGodot
{
	static readonly EnumerationOptions Opciones = new() { IgnoreInaccessible = true, MatchCasing = MatchCasing.CaseInsensitive };

	public static List<string> Listar(string rutaYPatron, int banderas)
	{
		var i = rutaYPatron.LastIndexOf('\\');
		var d = i >= 0 ? DiscosRocola.Resolver(rutaYPatron[..(i + 1)]) : ArchivosRocolaGodot.Raiz;
		var r = new List<string>();
		try
		{
			if ((banderas & 0x10) != 0)
				r.AddRange(Directory.GetDirectories(d, "*", Opciones).OrderBy(x => x, System.StringComparer.OrdinalIgnoreCase).Select(x => Path.GetFileName(x) + "\\"));
			r.AddRange(Directory.GetFiles(d, rutaYPatron[(i + 1)..], Opciones).OrderBy(x => x, System.StringComparer.OrdinalIgnoreCase).Select(Path.GetFileName));
		}
		catch (System.Exception e) when (e is IOException or System.UnauthorizedAccessException)
		{
			GD.PrintErr($"[musica] no se pudo leer {d}: {e.Message}");
		}

		return r;
	}
}
