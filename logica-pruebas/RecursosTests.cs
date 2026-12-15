using OpenArsenal.Logica.Economia;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class RecursosTests
	{

		[Fact]
		public void CasaEntregaCadaIntervaloMasUnoConLosCivilesDeAntesDeCrecer()
		{
			var p = new Productor(100, 3, civilesIniciales: 2, civilesMax: 3, porCivil: 50);
			Assert.False(p.Tick()); Assert.False(p.Tick()); Assert.False(p.Tick()); Assert.True(p.Tick());
			Assert.False(p.Tick()); Assert.False(p.Tick()); Assert.False(p.Tick()); Assert.True(p.Tick());
			Assert.Equal(100, p.Entregar());   // 2 × 50, luego 3
			Assert.Equal(150, p.Entregar());   // 3 × 50, ya en el máximo
			Assert.Equal(3, p.Civiles);
			Assert.Equal(100, new Productor(100, 50).Entregar());
		}

		[Fact]
		public void CasaContaminadaPierdeSusCivilesYPausaSuCiclo()
		{
			var casa = new Productor(0, 10, civilesIniciales: 2);
			for (var i = 0; i < 10; i++)
				Assert.False(casa.Tick());
			Assert.True(casa.Tick());
			Assert.Equal(100, casa.Entregar());  // un ciclo: entrega 2 × 50 y crece a 3 civiles
			Assert.Equal(3, casa.Civiles);
			Assert.Equal(3, casa.Contaminar(60));
			Assert.Equal(0, casa.Civiles);
			for (var i = 0; i < 60; i++)
				Assert.False(casa.Tick());   // 60 recuentos sin entregar
			Assert.True(casa.Tick());
			Assert.Equal(0, casa.Contaminar(60));  // sin civiles no hay víctimas
		}
	}
}
