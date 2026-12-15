using System;
using System.IO;
using System.Threading.Tasks;
using Godot;
using OpenArsenal.Importador;

namespace OpenArsenal.Godot.Instalacion
{
	/// <summary>El primer arranque: pide la copia original de ARSENAL (la carpeta instalada o el CD montado, el .zip o arsenal2.adf), la verifica y la
	/// importa a <see cref="Datos.DirImportado"/>. Al terminar recarga la escena y el juego encuentra los datos.</summary>
	public partial class PantallaOriginal : Control
	{
		readonly Label estado = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
		readonly LineEdit ruta = new() { PlaceholderText = "Carpeta, .zip o arsenal2.adf de ARSENAL — Extended Power (V2.0D, V2.0H o la final)" };
		readonly LineEdit rutaCd = new() { PlaceholderText = "Opcional: imagen .cue/.bin o carpeta del CD de Taste of Power (música de la rocola)" };
		readonly Button importar = new() { Text = "Importar" };
		readonly Button examinar = new() { Text = "Examinar…" };
		readonly ProgressBar barra = new() { MaxValue = 1, Step = 0.001 };
		FileDialog dialogo;
		volatile string mensaje = "";
		volatile string error;
		double avance;
		volatile bool terminado, trabajando;

		public override void _Ready()
		{
			Size = GetViewportRect().Size;   // el padre (Principal) es un Node2D: no da tamaño a los anclajes
			var centro = new CenterContainer();
			centro.SetAnchorsPreset(LayoutPreset.FullRect);
			AddChild(centro);
			var caja = new VBoxContainer { CustomMinimumSize = new Vector2(720, 0) };
			centro.AddChild(caja);
			caja.AddChild(new Label
			{
				Text = "OpenArsenal necesita tu copia original de ARSENAL — Extended Power (V2.0D, V2.0H o la final).\nElige la carpeta donde está instalado (o el CD montado), o el .zip con el juego. "
					+ "Los datos se leen de ahí una sola vez; el remake no los incluye.",
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
			});
			var fila = new HBoxContainer();
			ruta.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			fila.AddChild(ruta); fila.AddChild(examinar); fila.AddChild(importar);
			caja.AddChild(fila);
			caja.AddChild(rutaCd);
			caja.AddChild(barra);
			caja.AddChild(estado);
			dialogo = new FileDialog { FileMode = FileDialog.FileModeEnum.OpenAny, Access = FileDialog.AccessEnum.Filesystem, Title = "Copia original de ARSENAL", Size = new Vector2I(900, 600) };
			dialogo.DirSelected += d => ruta.Text = d;
			dialogo.FileSelected += f => ruta.Text = f;
			AddChild(dialogo);
			if (Datos.EsAndroid)   // el adf no es un medio: hace falta «acceso a todos los archivos» (manage_external_storage) para leerlo de Descargas
			{
				OS.RequestPermissions();
				dialogo.CurrentDir = "/storage/emulated/0/Download";
				if (ruta.Text.Length == 0)
					ruta.Text = "/storage/emulated/0/Download";
			}

			examinar.Pressed += () => dialogo.PopupCentered();
			importar.Pressed += Importar;
			if (File.Exists(Datos.ArchivoOriginal))
				ruta.Text = File.ReadAllText(Datos.ArchivoOriginal).Trim();
			estado.Text = "";
		}

		void Importar()
		{
			if (trabajando)
				return;
			var r = ruta.Text.Trim();
			trabajando = true; error = null; mensaje = "Leyendo…";
			importar.Disabled = examinar.Disabled = true;
			Task.Run(() =>
			{
				try
				{
					Importacion.Correr(r, (m, a) => { mensaje = m; avance = a; });
					Importacion.CorrerCd(rutaCd.Text.Trim(), (m, a) => { mensaje = m; avance = a; });
					terminado = true;
				}
				catch (Exception e) when (e is InvalidOperationException or IOException or InvalidDataException or UnauthorizedAccessException)
				{
					error = e.Message;
				}
				finally
				{
					trabajando = false;
				}
			});
		}

		public override void _Process(double delta)
		{
			barra.Value = avance;
			estado.Text = error ?? mensaje;
			estado.AddThemeColorOverride("font_color", error != null ? new Color(1, 0.45f, 0.4f) : Colors.White);
			if (error != null && !trabajando)
				importar.Disabled = examinar.Disabled = false;
			if (terminado)
			{
				terminado = false;
				Datos.Reiniciar();
				GetTree().ReloadCurrentScene();
			}
		}
	}

	/// <summary>Localiza, verifica e importa la copia original, y recuerda de dónde la tomó.</summary>
	public static class Importacion
	{
		/// <summary>Lanza <see cref="InvalidOperationException"/> con el porqué si la copia no sirve.</summary>
		public static void Correr(string ruta, Action<string, double> progreso)
		{
			var copia = Importador.Origen.Localizar(ruta, out var error) ?? throw new InvalidOperationException(error);
			if (Importador.Origen.Verificar(copia) is { } mal)
				throw new InvalidOperationException(mal);
			Importador.Importador.Importar(copia, Datos.DirImportado, progreso);
			Directory.CreateDirectory(Path.GetDirectoryName(Datos.ArchivoOriginal)!);
			File.WriteAllText(Datos.ArchivoOriginal, ruta + "\n");
		}

		/// <summary>La copia de Taste of Power es opcional: vacía no hace nada. Un error de la copia (no es una imagen de CD, sin pistas) se anota en el log y la
		/// rocola sigue con alexel.</summary>
		public static void CorrerCd(string ruta, Action<string, double> progreso)
		{
			if (string.IsNullOrWhiteSpace(ruta))
				return;
			try
			{
				var n = Importador.CdAudio.Importar(ruta, Datos.DirCd, progreso);
				GD.Print($"[openarsenal] {n} pistas del CD de Taste of Power importadas a {Datos.DirCd}");
			}
			catch (Exception e) when (e is InvalidOperationException or IOException or UnauthorizedAccessException)
			{
				GD.PrintErr($"[openarsenal] sin música del CD de Taste of Power: {e.Message}");
			}
		}
	}

	/// <summary>El primer arranque, común a las dos escenas de entrada (el juego y la partida suelta): sin datos, importa de la copia de <c>--original</c> /
	/// OPENARSENAL_ORIGINAL (sin pantalla) o muestra <see cref="PantallaOriginal"/>. Si lo importado es de otra versión del importador, lo rehace una vez
	/// desde la copia de original.txt (si ya no está, pide otra); con lo importado al día no lee el adf.</summary>
	public static class PrimerArranque
	{
		/// <summary>true si los datos están y la escena puede seguir; false si la escena debe detenerse (se muestra la pantalla, o falló y el programa sale con 4).</summary>
		public static bool Asegurar(Node anfitrion, string argOriginal)
		{
			if (System.Environment.GetEnvironmentVariable("OPENARSENAL_V1") is { Length: > 0 } v1 && Importador.CdAudio.Pistas(Datos.DirCd).Count == 0)
				Importacion.CorrerCd(v1, (m, p) => GD.Print($"[openarsenal] CD de Taste of Power · {m}"));
			var original = argOriginal ?? System.Environment.GetEnvironmentVariable("OPENARSENAL_ORIGINAL");
			if (Datos.Disponible && !ImportadoViejo())
			{
				VersionJuego.Anotar();
				return true;
			}

			var reimporte = Datos.Disponible && string.IsNullOrEmpty(original) && File.Exists(Datos.ArchivoOriginal);
			if (reimporte)
			{
				original = File.ReadAllText(Datos.ArchivoOriginal).Trim();   // lo importado es de otra versión del importador: se rehace una vez desde la misma copia
				GD.Print("[openarsenal] lo importado es de otra versión del importador: se reimporta de " + original);
			}

			if (string.IsNullOrEmpty(original))
			{
				GD.Print("[openarsenal] sin datos: pide la copia original");
				anfitrion.SetProcess(false);
				anfitrion.AddChild(new PantallaOriginal());
				return false;
			}

			try
			{
				Importacion.Correr(original, (m, p) => GD.Print($"[openarsenal] importando · {m}"));
			}
			catch (InvalidOperationException e)
			{
				GD.PrintErr($"[openarsenal] {e.Message}");
				anfitrion.SetProcess(false);
				if (reimporte)
					anfitrion.AddChild(new PantallaOriginal());   // la copia de la que se importó ya no está: se pide otra
				else
					anfitrion.GetTree().Quit(4);
				return false;
			}

			Datos.Reiniciar();
			VersionJuego.Anotar();
			return true;
		}

		/// <summary>Los datos que lee el juego son los que importó el jugador y salieron de otra versión del importador.</summary>
		static bool ImportadoViejo() =>
			Datos.Originales().StartsWith(Datos.DirImportado) && !Importador.Importador.AlDia(Datos.DirImportado);
	}
}
