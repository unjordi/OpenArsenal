using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class CruceTests
	{
		[Fact]
		public void EligeLaRutaDeMenorCostoYElSentido()
		{
			// isla izquierda (x < 10) e isla derecha (x > 20); tierra = |dx| si del mismo lado; mar = |dx|
			bool Lado(int p) => p < 10;
			bool Conecta(int a, int b) => Lado(a) == Lado(b);
			int? Tierra(int a, int b) => Lado(a) == Lado(b) ? System.Math.Abs(a - b) : null;
			int? Mar(int a, int b) => System.Math.Abs(a - b);
			var rutas = new[] { (9, 21), (25, 5), (8, 40) };
			var r = Cruce.Mejor(rutas, 2, 30, Conecta, Tierra, Mar);
			// (9,21): 7 + 12 + 9 = 28 · (25,5): sube por 5 (sentido 0): 3 + 20 + 5 = 28 (no es menor) · (8,40): 6 + 32 + 10 = 48
			Assert.Equal((9, 21, true), r);
			Assert.Null(Cruce.Mejor(new[] { (30, 40) }, 2, 35, Conecta, Tierra, Mar));
		}
	}
}
