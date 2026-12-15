using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Cargador y escritor de escenarios (FUN_00433008 + FUN_00432e95) contra el exe: motor-pruebas/datos/escenarios-exe.json lo vuelca
	// diferencial/prueba_escenario.py (cada .agf/.gam de recursos/V2 cargado por el exe y guardado como escenario y como partida, con el
	// nombre «Ana» de autor en el modo 3). Con ESCENARIO_VOLCAR = la carpeta de lo que guardó el exe, el fallo dice el primer byte distinto.
	public class EscenarioExeTests
	{
		static string Raiz()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "motor-pruebas", "datos", "escenarios-exe.json")))
					return d.FullName;
			return null;
		}

		/// <summary>El jugador abre cualquier escenario o partida del juego y lo guarda como escenario o como partida: el archivo que escribe el
		/// Motor es el mismo que escribe el exe (la versión actual y su formato, la marca de escenario y el autor).</summary>
		[ConRecursosFact]
		public void GuardarLoCargadoEsComoEnElExe()
		{
			var raiz = Raiz();
			Assert.NotNull(raiz);
			var filas = JsonDocument.Parse(File.ReadAllText(Path.Combine(raiz, "motor-pruebas", "datos", "escenarios-exe.json"))).RootElement;
			var volcado = System.Environment.GetEnvironmentVariable("ESCENARIO_VOLCAR");
			// las bases de nombres que carga el exe del arsenal2.adf (la carpeta de recursos trae además las del V2.0H)
			var bases = JsonDocument.Parse(File.ReadAllText(Path.Combine(raiz, "motor-pruebas", "datos", "bases-nombres-exe.json"))).RootElement
				.EnumerateArray().Select(b => (b.GetProperty("nacionalidad").GetString(), new string[b.GetProperty("nombres").GetInt32()])).ToList();
			var n = 0;
			var variantes = 0;
			var fallos = new System.Collections.Generic.List<string>();
			foreach (var f in filas.EnumerateArray())
			{
				var archivo = f.GetProperty("archivo").GetString();
				var crudo = File.ReadAllBytes(Path.Combine(raiz, "recursos", "V2", archivo));
				if (f.TryGetProperty("parche", out var parche))   // variante del arnés: u16 en desplazamientos del archivo
					foreach (var pa in parche.EnumerateArray())
					{
						crudo[pa[0].GetInt32()] = (byte)pa[1].GetInt32();
						crudo[pa[0].GetInt32() + 1] = (byte)(pa[1].GetInt32() >> 8);
					}
				if (f.TryGetProperty("variante", out var va))
				{
					archivo += "." + va.GetString();
					variantes++;
				}
				var e = Escenario.Leer(crudo)
					.Normalizar(new OpenArsenal.Logica.Unidades.Nombres(bases), new OpenArsenal.Logica.AzarExe(f.GetProperty("semilla").GetInt32()));
				foreach (var (modo, bytes) in new[] { ("escenario", GuardarPartida.Escribir(e, partida: false)), ("partida", GuardarPartida.Escribir(e, partida: true, autor: "Ana")) })
				{
					var exe = f.GetProperty(modo);
					var sha = System.Convert.ToHexString(SHA1.HashData(bytes)).ToLowerInvariant();
					if (sha == exe.GetProperty("sha1").GetString())
						continue;
					var donde = "";
					if (volcado != null)
					{
						var x = File.ReadAllBytes(Path.Combine(volcado, $"{Path.GetFileName(archivo)}.{modo}"));
						File.WriteAllBytes(Path.Combine(volcado, $"{Path.GetFileName(archivo)}.{modo}.motor"), bytes);
						var i = 0;
						while (i < x.Length && i < bytes.Length && x[i] == bytes[i])
							i++;
						donde = $"; primer byte distinto {i}: exe {(i < x.Length ? x[i] : -1)} / motor {(i < bytes.Length ? bytes[i] : -1)}";
					}
					fallos.Add($"{archivo} ({modo}): largo exe {exe.GetProperty("largo").GetInt32()} / motor {bytes.Length}{donde}");
				}
				n++;
			}
			Assert.True(fallos.Count == 0, $"{fallos.Count} distintos:\n" + string.Join("\n", fallos.Take(12)));
			Assert.True(n > 50, $"{n} archivos");
			Assert.True(variantes > 0, "sin la variante con la defensa de nombre fuera de lista");
		}
	}
}
