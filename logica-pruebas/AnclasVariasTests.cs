using OpenArsenal.Logica.Construccion;
using OpenArsenal.Logica.Edificios;
using OpenArsenal.Logica.Terreno;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class AnclasVariasTests
	{
		[Fact]
		public void ElPuntoDeUnAerodromoEnPixeles() => Assert.Equal((12, 21), Aerodromo.Punto(10, 20));

		[Theory]
		[InlineData(0x4a, true)]
		[InlineData(0x4d, true)]
		[InlineData(0x50, true)]
		[InlineData(0x53, true)]
		[InlineData(0x4b, false)]
		[InlineData(0x1004a, true)]
		public void EsMuelle(int tile, bool esperado) => Assert.Equal(esperado, Muelle.EsMuelle(tile));
	}
}
