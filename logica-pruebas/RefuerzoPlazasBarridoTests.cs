using System.Linq;
using OpenArsenal.Logica.Terreno;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class RefuerzoPlazasBarridoTests
	{
		static string[] Plazas(params (string N, int X, int Y)[] a) => PlazasEn((0, 0), a);

		static string[] PlazasEn((int X, int Y) ancla, params (string N, int X, int Y)[] a) =>
			PlazasAerodromo.Repartir(a, v => 1, v => (v.X, v.Y), ancla).Select(r => r.Avion.N).ToArray();

		// FUN_004227e3: con la misma clave, uno que va después en la lista gana la plaza si NO está más lejos en X ni en Y
		[Fact]
		public void ElMasCercanoEnAmbosEjesGanaLaPlaza()
		{
			// la lista queda (lejos, cerca): cada uno entra antes del primero con clave ≥; plaza 1 = (1, 0)
			Assert.Equal(new[] { "cerca", "lejos" }, Plazas(("cerca", 1, 0), ("lejos", 10, 10)));
		}

		[Fact]
		public void MasCercaEnUnEjeYMasLejosEnOtroNoGana() =>
			Assert.Equal(new[] { "a", "c" }, Plazas(("c", 1, 9), ("a", 3, 0)));

		[Fact]
		public void EmpateEnAmbosEjesGanaElQueSigue() =>
			Assert.Equal(new[] { "d", "a" }, Plazas(("d", 0, 0), ("a", 2, 0)));

		[Fact]
		public void LaDistanciaEsAbsoluta()
		{
			Assert.Equal(new[] { "a", "n" }, Plazas(("n", -5, 0), ("a", 4, 0)));
			// ancla (0, 5): plaza 1 = (1, 5); a 3 en X del lado contrario no gana contra uno a 1
			Assert.Equal(new[] { "m", "x" }, PlazasEn((0, 5), ("x", -2, 5), ("m", 2, 5)));
			Assert.Equal(new[] { "m", "y" }, PlazasEn((0, 5), ("y", 1, -4), ("m", 1, 7)));
		}

		// FUN_0040fb5d/FUN_0040fa3e: hacia afuera hasta 4 destinos; de regreso baja hasta k = 0 (el centro también se revisa) y vuelve a salir
		[Fact]
		public void BarridoSigueLaEspiralDesdeElCentroDeLaHuella()
		{
			var b = new Barrido(10, 20, 3);                     // centro (11, 21)
			var k = Enumerable.Range(0, 11).Select(_ => b.Siguiente((x, y) => true)!.Value).ToArray();
			var esperado = new[] { 1, 2, 3, 4, 3, 2, 1, 0, 1, 2, 3 }.Select(i => (11 + Espiral.Celdas[i].X, 21 + Espiral.Celdas[i].Y)).ToArray();
			Assert.Equal(esperado, k);
		}

		[Fact]
		public void BarridoDeRegresoNoCuentaDestinos()
		{
			var b = new Barrido(0, 0, 2);
			for (var i = 0; i < 4; i++)
				b.Siguiente((x, y) => true);
			var regreso = Enumerable.Range(0, 4).Select(_ => b.Siguiente((x, y) => true)!.Value).ToArray();
			var esperado = new[] { 3, 2, 1, 0 }.Select(i => (1 + Espiral.Celdas[i].X, 1 + Espiral.Celdas[i].Y)).ToArray();
			Assert.Equal(esperado, regreso);
		}

		[Fact]
		public void BarridoSaltaLoNoErodibleYLlegaAlTope()
		{
			var lejos = (Espiral.Celdas[48].X, Espiral.Celdas[48].Y);   // tope de n = 1: 7×7 − 1
			var b = new Barrido(0, 0, 1);
			Assert.Equal(lejos, b.Siguiente((x, y) => (x, y) == lejos));
			Assert.Equal(lejos, b.Siguiente((x, y) => (x, y) == lejos));
		}
	}
}
