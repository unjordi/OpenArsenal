using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Generador;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// datos/pcx.json: `seleccion-exe.py pcx … --casos 200 --semilla 3`: FUN_0045c8ed real con imágenes de ancho 1–70 y alto 1–12 (azar, rachas de 62–130, valores ≥ 0xb0) y
	// paleta al azar; el archivo que habría escrito. El remake escribe el mismo archivo y su lector devuelve la imagen que el exe escribió.
	public class PcxTests
	{
		sealed record Caso(int ancho, int alto, string pixeles, string paleta, string archivo, string nombre);

		static Caso[] Cargar()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "pcx.json")))
				raiz = raiz.Parent;
			return JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "pcx.json")));
		}

		/// <summary>Guardar una imagen del mapa produce el mismo archivo que el exe (nombre, cabecera, filas en RLE y paleta).</summary>
		[Fact]
		public void ElEscritorDeImagenesEscribeLoMismoQueElExe()
		{
			var casos = Cargar();
			Assert.NotEmpty(casos);
			Assert.All(casos, c => Assert.Equal("mapsave.pcx", c.nombre));
			Assert.Contains(casos, c => System.Convert.FromHexString(c.pixeles).Any(b => b >= 0xc0));
			Assert.Contains(casos, c => c.ancho > 64);   // rachas de más de 63: la cuenta se corta
			foreach (var c in casos)
				Assert.Equal(c.archivo, System.Convert.ToHexString(Pcx.Escribir(System.Convert.FromHexString(c.pixeles), c.ancho, c.alto, System.Convert.FromHexString(c.paleta))).ToLowerInvariant());
		}

		/// <summary>Cargar una imagen guardada por el exe devuelve el mismo ancho, alto y píxeles.</summary>
		[Fact]
		public void ElLectorDevuelveLaImagenQueEscribioElExe()
		{
			foreach (var c in Cargar())
			{
				var (ancho, alto, px) = Pcx.Leer(System.Convert.FromHexString(c.archivo));
				Assert.Equal((c.ancho, c.alto), (ancho, alto));
				Assert.Equal(c.pixeles, System.Convert.ToHexString(px).ToLowerInvariant());
			}
		}
	}
}
