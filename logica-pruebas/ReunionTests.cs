using OpenArsenal.Logica.Campamento;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class ReunionTests
	{
		[Fact]
		public void PuntosDeReunionPorTipo()
		{
			Assert.Equal((12, 22), Reunion.Punto(2, TipoReunion.Normal, 10, 20, 3, 0));        // fábrica: esquina inferior derecha (FUN_0040a30c)
			Assert.Equal((13, 22), Reunion.Punto(4, TipoReunion.Aerodromo, 10, 20, 4, 0));     // FUN_0040d92d
			Assert.Equal((10, 19), Reunion.Punto(3, TipoReunion.Astillero, 10, 20, 4, 0));     // naval → agua (FUN_0040d0f7)
			Assert.Equal((14, 23), Reunion.Punto(3, TipoReunion.Astillero, 10, 20, 4, 3));
			Assert.Equal((12, 22), Reunion.Punto(6, TipoReunion.Plataforma, 10, 20, 2, 0));    // FUN_0040deb2
			Assert.Equal((13, 23), Reunion.Tierra(TipoReunion.Astillero, 10, 20, 4, 1));       // FUN_0040d0a8
			Assert.True(Reunion.Naval(6));                                                     // FUN_00426b37
			Assert.False(Reunion.Naval(5));
		}
	}
}
