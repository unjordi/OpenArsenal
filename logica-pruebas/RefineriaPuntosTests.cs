using OpenArsenal.Logica.Campamento;
using OpenArsenal.Logica.Construccion;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class RefineriaPuntosTests
	{
		[Theory]
		[InlineData(0, 11, 19)]
		[InlineData(1, 9, 21)]
		[InlineData(2, 11, 23)]
		[InlineData(3, 13, 21)]
		[InlineData(4, 10, 20)]
		public void AguaDeLaRefineriaPorVariante(int v, int ex, int ey) =>
			Assert.Equal((ex, ey), Reunion.Agua(TipoReunion.Refineria, 10, 20, v));

		[Theory]
		[InlineData(0, 276, 504)]
		[InlineData(1, 264, 516)]
		[InlineData(2, 276, 528)]
		[InlineData(3, 288, 516)]
		public void AnclaRefineria(int v, int ex, int ey) => Assert.Equal((ex, ey), Colocacion.AnclaRefineria(10, 20, v));

		[Fact]
		public void AnclaConVarianteInvalidaNoCambia() => Assert.Null(Colocacion.AnclaRefineria(10, 20, 4));
	}
}
