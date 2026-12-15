using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Capa PutFog (vista plana) contra el exe: datos/putfog.json lo genera `herramientas/vista-capas.py <exe> putfog` (FUN_0043eb84 →
	// FUN_0043ed57 emuladas con la rejilla del mapa al azar, la mitad de las celdas exploradas; cada dibujo de sprite anotado en orden).
	public class PutFogTests
	{
		sealed record Caso(int ancho, int alto, int[] mapa, int[] pantalla, int[] vista, int[][] llamadas, int capa);

		static Caso[] Casos() => JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "putfog.json")));

		static int[][] Remake(Caso c) =>
			PutFog.Vista(c.ancho, c.alto, (x, y) => c.mapa[x + y * c.ancho], c.vista[0], c.vista[1], c.pantalla[0], c.pantalla[1])
				.Select(d => new[] { (int)d.Pieza, d.Indice, d.X, d.Y, d.Dueno }).ToArray();

		[Fact]
		public void LaNieblaCubreLasMismasCeldasConLaMismaMascaraQueElExe()
		{
			var casos = Casos();
			Assert.NotEmpty(casos);
			Assert.All(casos, c => Assert.Equal(c.capa, PutFog.Capa));   // la lista de dibujo que le pone su constructor en el exe
			foreach (var c in casos)
			{
				Assert.True(c.llamadas.Length > 100);
				Assert.Equal(c.llamadas.Select(l => string.Join(",", l)), Remake(c).Select(l => string.Join(",", l)));
			}
		}
	}
}
