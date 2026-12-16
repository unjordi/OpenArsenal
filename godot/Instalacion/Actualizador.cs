using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenArsenal.Godot.Juego;
using OpenArsenal.Presentacion.Actualizacion;

namespace OpenArsenal.Godot.Instalacion
{
	/// <summary>Busca la última versión publicada en GitHub, baja el instalador de este sistema, comprueba su huella y lo deja corriendo: espera a que el juego se
	/// cierre, instala encima y lo vuelve a abrir. A GitHub no se le manda nada del jugador; solo se pregunta cuál es la última versión.
	/// El repo y el editor no se actualizan así, y los builds de prueba (los datos junto al binario) solo ofrecen la página.</summary>
	public static class Actualizador
	{
		const string Ultima = "https://api.github.com/repos/unjordi/OpenArsenal/releases/latest";
		const int SegundosSinDatos = 30;

		static readonly System.Net.Http.HttpClient red = Cliente();
		static Task<Publicacion> busqueda;

		/// <summary>La versión instalada; la clave de prueba <c>actualizar_desde</c> la cambia.</summary>
		public static string Instalada => BanderasPruebas.Texto("actualizar_desde") ?? VersionJuego.Numero;

		static string Carpeta => Path.Combine(OS.GetUserDataDir(), "actualizacion");
		static string Registro => Path.Combine(OS.GetUserDataDir(), "logs", "actualizacion.log");

		/// <summary>Empieza a buscar, una vez por corrida y sin detener el arranque; sin internet no pasa nada.</summary>
		public static void Buscar()
		{
			if (busqueda != null || (OS.HasFeature("editor") && !BanderasPruebas.Tiene("actualizar_desde")) || !OpcionesRemake.BuscarActualizaciones)
				return;
			try { if (Directory.Exists(Carpeta)) Directory.Delete(Carpeta, true); }   // lo que dejó la actualización anterior
			catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // el instalador aún no se cierra: queda para el arranque siguiente
			busqueda = Task.Run(async () =>
			{
				try
				{
					using var tope = new CancellationTokenSource(TimeSpan.FromSeconds(15));
					using var pedido = Pedido(Ultima, "application/vnd.github+json");
					using var r = await red.SendAsync(pedido, tope.Token);
					r.EnsureSuccessStatusCode();
					var p = Publicacion.Leer(await r.Content.ReadAsStringAsync(tope.Token), Sufijo);
					GD.Print($"[actualización] última versión {p.Version} · instalada {Instalada}");
					return Publicacion.Posterior(p.Version, Instalada) ? p : null;
				}
				catch (Exception e)   // sin red, sin permiso o una respuesta que no se entiende: el juego sigue igual
				{
					GD.Print($"[actualización] no se pudo buscar: {e.GetBaseException().Message}");
					return null;
				}
			});
		}

		/// <summary>La versión nueva que ya se encontró, o null.</summary>
		public static Publicacion Encontrada => busqueda is { IsCompletedSuccessfully: true } b ? b.Result : null;

		/// <summary>¿Se puede instalar sola? Hace falta su instalador y que el juego esté donde lo dejó el suyo, con permiso para cambiarlo.</summary>
		public static bool Instalable(Publicacion p) => p.Instalador != null && Destino() != null && (!Datos.Disponible || Datos.Originales().StartsWith(Datos.DirImportado));

		static string Sufijo => OS.GetName() switch { "Windows" => "-windows-x64.exe", "macOS" => "-macos-arm64.dmg", "Linux" => "-linux-x64.sh", _ => null };

		/// <summary>Lo que se reemplaza: la carpeta del juego, o el .app en macOS; null si no lo puso el instalador ahí o no se puede escribir.</summary>
		static string Destino()
		{
			var exe = OS.GetExecutablePath();
			var dir = Path.GetDirectoryName(exe);
			switch (OS.GetName())
			{
				case "Windows":
					return File.Exists(Path.Combine(dir!, "desinstalar.exe")) ? dir : null;
				case "Linux":
					return File.Exists(Path.Combine(dir!, "desinstalar.sh")) && Escribible(Path.GetDirectoryName(dir)) ? dir : null;
				case "macOS":
					var app = Path.GetDirectoryName(Path.GetDirectoryName(dir));   // OpenArsenal.app/Contents/MacOS
					// AppTranslocation: macOS lo abrió desde una copia de solo lectura (recién bajado, sin mover a Aplicaciones)
					return app != null && app.EndsWith(".app") && !app.Contains("/AppTranslocation/") && Escribible(app) && Escribible(Path.GetDirectoryName(app)) ? app : null;
				default:
					return null;
			}
		}

		static bool Escribible(string dir)
		{
			try
			{
				var f = Path.Combine(dir, $".openarsenal-{System.Environment.ProcessId}");
				File.WriteAllText(f, "");
				File.Delete(f);
				return true;
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
		}

		/// <summary>Baja el instalador y comprueba su tamaño y su huella. Lanza si algo no cuadra; el archivo a medias se borra.</summary>
		public static async Task<string> Bajar(Instalador i, Action<int> avance, CancellationToken cancelar)
		{
			Directory.CreateDirectory(Carpeta);
			var ruta = Path.Combine(Carpeta, i.Nombre);
			try
			{
				using var sinDatos = CancellationTokenSource.CreateLinkedTokenSource(cancelar);
				sinDatos.CancelAfter(TimeSpan.FromSeconds(SegundosSinDatos));
				using var pedido = Pedido(i.Url, "application/octet-stream");
				using var r = await red.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, sinDatos.Token);
				r.EnsureSuccessStatusCode();
				using var huella = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
				long van = 0;
				await using (var entra = await r.Content.ReadAsStreamAsync(sinDatos.Token))
				await using (var sale = File.Create(ruta))
				{
					var b = new byte[1 << 16];
					for (int n; (n = await entra.ReadAsync(b, sinDatos.Token)) > 0;)
					{
						sinDatos.CancelAfter(TimeSpan.FromSeconds(SegundosSinDatos));
						if ((van += n) > i.Bytes)
							throw new InvalidDataException("mide más de lo publicado");
						huella.AppendData(b, 0, n);
						await sale.WriteAsync(b.AsMemory(0, n), sinDatos.Token);
						avance((int)(van * 100 / i.Bytes));
					}
				}

				if (van != i.Bytes)
					throw new InvalidDataException($"se cortó: {van} de {i.Bytes} bytes");
				if (Convert.ToHexString(huella.GetHashAndReset()).ToLowerInvariant() != i.Sha256)
					throw new InvalidDataException("la huella no es la publicada");
				GD.Print($"[actualización] {i.Nombre} bajado, huella correcta");
				return ruta;
			}
			catch
			{
				File.Delete(ruta);
				throw;
			}
		}

		/// <summary>Deja corriendo el instalador, que espera a que este proceso termine. Quien llama cierra el juego enseguida.</summary>
		public static void Instalar(string ruta)
		{
			var destino = Destino() ?? throw new InvalidOperationException("el juego no está donde lo dejó su instalador");
			var pid = System.Environment.ProcessId.ToString();
			if (OS.GetName() == "Windows")
			{
				using var w = Process.Start(new ProcessStartInfo(ruta, "/ACTUALIZAR=" + pid) { UseShellExecute = false, WorkingDirectory = Carpeta });
				return;
			}

			var guion = Path.Combine(Carpeta, "instalar.sh");
			File.WriteAllText(guion, OS.GetName() == "macOS" ? GuionMac : GuionLinux);
			var inicio = new ProcessStartInfo("/bin/bash") { UseShellExecute = false };
			foreach (var a in new[] { guion, pid, ruta, destino, Registro })
				inicio.ArgumentList.Add(a);
			using var p = Process.Start(inicio);
		}

		// $1 el juego que se cierra · $2 el instalador · $3 lo que se reemplaza · $4 el registro. Si algo falla, queda la versión de antes y se abre esa.
		const string Espera = """
			cd /
			trap '' HUP
			exec </dev/null >"$4" 2>&1
			set -eu
			for _ in $(seq 300); do kill -0 "$1" 2>/dev/null || break; sleep 0.2; done
			if kill -0 "$1" 2>/dev/null; then echo "el juego no se cerró: no se actualiza"; exit 1; fi

			""";

		const string GuionMac = Espera + """
			M="$(mktemp -d)"
			al_salir() { hdiutil detach -quiet "$M" 2>/dev/null || true; rm -rf "$3.nueva"; [ -d "$3" ] || mv "$3.anterior" "$3"; rm -rf "$3.anterior"; open "$3"; }
			trap 'al_salir "$@"' EXIT
			hdiutil attach -quiet -nobrowse -readonly -mountpoint "$M" "$2"
			rm -rf "$3.nueva" "$3.anterior"
			ditto "$M/OpenArsenal.app" "$3.nueva"
			codesign --verify --deep "$3.nueva"
			mv "$3" "$3.anterior"
			mv "$3.nueva" "$3"
			echo "actualizado"

			""";

		const string GuionLinux = Espera + """
			bash "$2" --prefix "$3" && echo "actualizado" || echo "no se pudo instalar"
			exec "$3/OpenArsenal.x86_64"

			""";

		static System.Net.Http.HttpClient Cliente()
		{
			var c = new System.Net.Http.HttpClient { Timeout = Timeout.InfiniteTimeSpan };   // los topes van por pedido
			c.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("OpenArsenal", VersionJuego.Numero));
			return c;
		}

		/// <summary>La clave de prueba <c>actualizar_llave</c> es un acceso de GitHub, para probar contra un repo privado; .NET la quita al seguir la redirección a la descarga.</summary>
		static HttpRequestMessage Pedido(string url, string acepta)
		{
			var p = new HttpRequestMessage(HttpMethod.Get, url);
			p.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(acepta));
			if (BanderasPruebas.Texto("actualizar_llave") is { } llave)
				p.Headers.Authorization = new AuthenticationHeaderValue("Bearer", llave);
			return p;
		}
	}
}
