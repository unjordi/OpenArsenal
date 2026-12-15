using OpenArsenal.Logica.Edificios;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class AstilleroTests
	{
		[Fact]
		public void LaGruaDependeDeLaVarianteCostera()
		{
			Assert.Equal((5, 0x34, 0x25), Astillero.Grua(1));   // FUN_0040d1e2: variantes 1 y 2
			Assert.Equal((5, 0x34, 0x25), Astillero.Grua(2));
			Assert.Equal((6, 0x27, 0x1a), Astillero.Grua(0));   // el resto
			Assert.Equal((6, 0x27, 0x1a), Astillero.Grua(3));
		}

	}
}
