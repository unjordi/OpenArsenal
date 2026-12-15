using OpenArsenal.Logica.Economia;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class CamionTests
	{
		[Fact]
		public void ClicSobreFundicionAjenaNoCuenta()
		{
			Assert.Equal(Camion.Clic.DestinoPropio, Camion.Clasificar(false, true, true));
			Assert.Equal(Camion.Clic.Nada, Camion.Clasificar(false, true, false));
			Assert.Equal(Camion.Clic.Origen, Camion.Clasificar(true, false, false));
		}

		[Fact]
		public void MasCercanoRespetaTopeYSinRuta()
		{
			Assert.Equal("b", Camion.MasCercano(new[] { ("a", 30, false), ("b", 12, false), ("c", 0, false) }));
			Assert.Null(Camion.MasCercano(new[] { ("a", 51, false) }));
			Assert.Equal("x", Camion.MasCercano(new[] { ("x", 0, true) }));
			Assert.Equal("a", Camion.MasCercano(new[] { ("a", 12, false), ("b", 12, false) }));   // empate: el primero
		}
	}
}
