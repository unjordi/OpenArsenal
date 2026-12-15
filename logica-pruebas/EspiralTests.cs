using System.Linq;
using OpenArsenal.Logica.Terreno;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class EspiralTests
	{
		[Fact]
		public void EspiralCubreElCuadradoDe31SinRepetirYEmpiezaArribaDerecha()
		{
			Assert.Equal(31 * 31, Espiral.Celdas.Distinct().Count());
			Assert.Equal(Espiral.Celdas.Length, Espiral.Celdas.Distinct().Count());
			Assert.All(Espiral.Celdas, c => Assert.True(System.Math.Abs(c.X) <= 15 && System.Math.Abs(c.Y) <= 15));
			Assert.Equal((0, 0), Espiral.Celdas[0]);
			Assert.Equal((0, -1), Espiral.Celdas[1]);
			Assert.Equal((-1, -1), Espiral.Celdas[2]);
			Assert.Equal((1, -1), Espiral.Celdas[8]);
		}
	}
}
