using OpenArsenal.Logica.Edificios;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class Construccion5Tests
	{
		[Fact]
		public void RotondaYCentro()
		{
			Assert.Equal(9, ArmaMontada.RumboDeSuDefensa(true, true, 0x109));
			Assert.Null(ArmaMontada.RumboDeSuDefensa(true, false, 9));
			Assert.Null(ArmaMontada.RumboDeSuDefensa(false, true, 9));
			Assert.Equal((11, 21), ArmaMontada.CentroHuella(10, 20, 3, x => x, y => y));
			Assert.Equal((11, 21), ArmaMontada.CentroHuella(10, 20, 4, x => x, y => y));   // (4 − 1) / 2 = 1
			Assert.Equal((12, 22), ArmaMontada.CentroHuella(10, 20, 5, x => x, y => y));
			Assert.Equal((0, 1), ArmaMontada.CentroHuella(127, 0, 3, x => x % 128, y => y + 0));
		}
	}
}
