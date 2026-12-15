using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// El rand() del CRT del Motor (Partida.Crt) y de la vista (EfectosDeVista.Crt) es Logica.RandCrt. datos/rand-crt.json lo genera
	// `herramientas/azar-exe.py <exe> crt logica-pruebas/datos/rand-crt.json --casos 500 --semilla 1`: FUN_00471bd9 (con FUN_00488b85) del exe
	// por semilla y secuencia de máximos, incluidos los bordes (max < 2, 0x7fff, 0x8000, 0x7fffffff).
	public class RandCrtTests
	{
		sealed record Caso(uint semilla, int[] maximos, int[] valores, uint final);

		[Fact]
		public void ElRandDelCrtSacaLoMismoQueElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "rand-crt.json")));
			Assert.NotEmpty(casos);
			Assert.True(casos.Sum(c => c.maximos.Count(m => m < 2)) > 100);   // llamadas que no avanzan la semilla
			Assert.True(casos.Sum(c => c.maximos.Count(m => m > 0x7fff)) > 100);
			foreach (var c in casos)
			{
				var r = new RandCrt(c.semilla);
				Assert.Equal(c.valores, c.maximos.Select(r.Siguiente).ToArray());
				Assert.Equal(c.final, r.Semilla);
			}
		}
	}
}
