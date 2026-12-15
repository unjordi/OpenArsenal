using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica.Terreno;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// FUN_0043121b (distancia de Chebyshev con envoltura toroidal) contra el exe: datos/distancia.json lo vuelca
	// `VOLCAR=logica-pruebas/datos/distancia.json python3 diferencial/prueba_distancia.py $EXE` ([ancho, alto, ax, ay, bx, by, distancia del exe]
	// en cuatro tamaños de mapa: los bordes y una muestra al azar por tamaño).
	public class DistanciaTests
	{
		static int[][] Casos() => JsonSerializer.Deserialize<int[][]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "distancia.json")));

		/// <summary>La distancia entre dos celdas envuelve por el borde del mapa y es la del exe: el camino corto por el toroide, con el medio mapa
		/// exacto sin envolver.</summary>
		[Fact]
		public void LaDistanciaToroidalEsLaDelExe()
		{
			var casos = Casos();
			foreach (var c in casos)
				Assert.True(Distancia.Toroidal(c[2], c[3], c[4], c[5], c[0], c[1]) == c[6], $"{c[0]}x{c[1]}: ({c[2]},{c[3]}) → ({c[4]},{c[5]}): exe {c[6]}");
			Assert.Contains(casos, c => c[6] < System.Math.Max(System.Math.Abs(c[4] - c[2]), System.Math.Abs(c[5] - c[3])));   // envolvió
			Assert.Contains(casos, c => c[6] == System.Math.Max(System.Math.Abs(c[4] - c[2]), System.Math.Abs(c[5] - c[3])) && c[6] > 0);
			Assert.Equal(4, casos.Select(c => (c[0], c[1])).Distinct().Count());                       // los cuatro tamaños (ancho impar y alto impar incluidos)
		}

		/// <summary>Sin envolver, dentro del medio mapa, la distancia plana (la de Campamento.Cubiertos) es la del exe y no depende del orden de los puntos.</summary>
		[Fact]
		public void LaDistanciaPlanaDentroDelMedioMapaEsLaDelExe()
		{
			var dentro = Casos().Where(c => System.Math.Abs(c[4] - c[2]) <= c[0] / 2 && System.Math.Abs(c[5] - c[3]) <= c[1] / 2).ToArray();
			Assert.NotEmpty(dentro);
			foreach (var c in dentro)
			{
				Assert.Equal(c[6], Distancia.Celdas(c[2], c[3], c[4], c[5]));
				Assert.Equal(c[6], Distancia.Celdas((c[4], c[5]), (c[2], c[3])));
			}
		}
	}
}
