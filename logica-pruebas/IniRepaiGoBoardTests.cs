using OpenArsenal.Logica.Economia;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class IniRepaiGoBoardTests
	{
		static (Encargo.IniRepaiEdificio, int b30, int b33, int enc) Ini(int b30, bool viene)
		{
			int b33 = 0x10, enc = 7;
			var r = Encargo.IniRepai(ref b30, viene, ref b33, ref enc, 0x12a);
			return (r, b30, b33, enc);
		}

		[Fact]
		public void LaUnidadYaEntroSacaElTrabajo() =>
			Assert.Equal((Encargo.IniRepaiEdificio.Entro, 0x2000001, 0x10, 7), Ini(0x0e000001, false));

		[Fact]
		public void ConAlguienEnCaminoEspera() =>
			Assert.Equal((Encargo.IniRepaiEdificio.Espera, 1, 0x10, 7), Ini(0x0c000001, true));

		[Fact]
		public void SinNadieYConLaBanderaCuatroMarca() =>
			Assert.Equal((Encargo.IniRepaiEdificio.Marca, 0, 0x18, 7), Ini(0x04000000, false));

		[Fact]
		public void SinNadieYSinLaBanderaAbortaYRestauraElEncargo() =>
			Assert.Equal((Encargo.IniRepaiEdificio.Abortar, 0, 0x10, 0x2a), Ini(0x08000000, false));
	}
}
