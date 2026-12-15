using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Capa PutMap contra el exe: datos/putmap.json lo genera `herramientas/vista-capas.py <exe> putmap` (FUN_0043eb84 → FUN_0043eac8
	// emuladas en Unicorn con rejillas de mapa y territorio al azar; cada llamada al copiado del tile FUN_0042096a y al dibujo del sprite
	// PTR_FUN_004c4b6c anotada en orden).
	public class PutMapTests
	{
		sealed record Caso(int ancho, int alto, int[] mapa, int[] territorio, int[] pantalla, int[] vista, int[][] llamadas);

		static Caso[] Casos() => JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "putmap.json")));

		static int[][] Remake(Caso c) =>
			PutMap.Vista(c.ancho, c.alto, (x, y) => c.mapa[x + y * c.ancho], (x, y) => c.territorio[x + y * c.ancho], c.vista[0], c.vista[1],
					c.pantalla[0], c.pantalla[1])
				.Select(d => new[] { (int)d.Pieza, d.Indice, d.X, d.Y, d.Dueno }).ToArray();

		[Fact]
		public void LaVistaDibujaLasMismasCeldasYMarcasQueElExeEnElMismoOrden()
		{
			var casos = Casos();
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				Assert.True(c.llamadas.Length > 500);
				Assert.Equal(c.llamadas.Select(l => string.Join(",", l)), Remake(c).Select(l => string.Join(",", l)));
			}
		}

		[Theory]
		[InlineData(-13, 100, -1, 4, 11)]
		[InlineData(0, 48, 0, 2, 0)]
		[InlineData(25, 24, 1, 3, 1)]
		[InlineData(-24, 24, -1, 0, 0)]
		public void PartirComoFUN_0041ec05(int p, int largo, int desde, int hasta, int resto) =>
			Assert.Equal((desde, hasta, resto), PutMap.Partir(p, largo));
	}
}
