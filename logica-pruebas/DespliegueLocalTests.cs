using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class DespliegueLocalTests
	{
		[Fact]
		public void RepartePorLaEspiralEnCeldasTransitablesYLibres()
		{
			var r = EjercitoInicial.Repartir(new[] { 7, 7, 9 }, k => (k, 0), (x, y) => x != 1, (x, y) => x != 2);
			Assert.Equal(new[] { (7, 0, 0), (7, 3, 0), (9, 4, 0) }, r);
		}

		[Fact]
		public void LasQueNoCabenSePierdenYLaEspiralTieneTope()
		{
			var vistas = 0;
			var r = EjercitoInicial.Repartir(new[] { 1, 2 }, k => { vistas++; return (k, k); }, (x, y) => x == 0x3c0 || x == 0x3c1, (x, y) => true);
			Assert.Equal(new[] { (1, 0x3c0, 0x3c0) }, r);
			Assert.Equal(0x3c1, vistas);
		}

		[Fact]
		public void UnaCeldaNoRecibeDosUnidades()
		{
			var r = EjercitoInicial.Repartir(new[] { 1, 2 }, k => (0, 0), (x, y) => true, (x, y) => true);
			Assert.Single(r);
		}
	}
}
