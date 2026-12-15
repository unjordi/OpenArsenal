using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class TrigTests
	{
		[Fact]
		public void SenoUsaLaTablaDelExeYNormalizaElAngulo()
		{
			Assert.Equal(512, Trig.Seno(90, 512));          // FUN_00471d5d: tabla del exe (no un sin() de C#: en 90° es 512 exacto)
			Assert.Equal(255, Trig.Seno(30, 512));          // 30°: el exe da 255 = sin()·512 truncado con la FPU de Windows (0x27F)
			Assert.Equal(Trig.Seno(90, 100), Trig.Seno(-270, 100));
			Assert.Equal(Trig.Seno(10, 100), Trig.Seno(370, 100));
			Assert.Equal(0, Trig.Seno(360, 999));
		}
	}
}
