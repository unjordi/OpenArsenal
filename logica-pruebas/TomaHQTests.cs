using OpenArsenal.Logica.Edificios;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class TomaHQTests
	{
		[Fact]
		public void AliadosNoHacenNadaYElOriginalNoRoba()
		{
			Assert.Equal(TomaHQ.Resultado.SinEfecto, TomaHQ.Resolver(true, false));
			Assert.Equal(TomaHQ.Resultado.SinRobo, TomaHQ.Resolver(false, true));
			Assert.Equal(TomaHQ.Resultado.ConRobo, TomaHQ.Resolver(false, false));
		}
	}
}
