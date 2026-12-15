using OpenArsenal.Logica.Economia;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class RotondaSalidaRampaTests
	{
		[Fact]
		public void RotondaTomaElRumboDeLaDefensaODelEfecto()
		{
			int enc = 43, desaloja = 0, quita = 0, pedido = -1;
			Assert.Equal(5, Encargo.EntregaRotonda(true, 0x105, () => desaloja++, 9, () => quita++, r => { pedido = r; return true; }, ref enc));
			Assert.Equal((1, 0, 5, 0xff), (desaloja, quita, pedido, enc));
			enc = 43;
			Assert.Equal(9, Encargo.EntregaRotonda(false, 3, () => desaloja++, 9, () => quita++, r => true, ref enc));
			Assert.Equal((1, 1), (desaloja, quita));
			Assert.Equal(0, Encargo.EntregaRotonda(false, 3, () => desaloja++, null, () => quita++, r => true, ref enc));
			enc = 43;
			Assert.Null(Encargo.EntregaRotonda(false, 3, () => { }, null, () => { }, r => false, ref enc));
			Assert.Equal(43, enc);
		}

		static (Transporte.TickTransporte, int b30, int b32, int esp, int cuadro, int sprite, int rumbo) T(int b33, int b30, int esp, int cuadro)
		{
			int b32 = 0x321, sprite = 7, rumbo = 3;
			var r = Transporte.Tick(b33, ref b30, ref b32, ref esp, ref cuadro, 500, ref sprite, 12, ref rumbo);
			return (r, b30, b32, esp, cuadro, sprite, rumbo);
		}

		[Fact]
		public void RampaSeAbreYSeCierraCadaTresTicks()
		{
			Assert.Equal((Transporte.TickTransporte.Terrestre, 8, 0x321, 0, 0, 7, 3), T(0x3f, 8, 0, 0));
			Assert.Equal((Transporte.TickTransporte.Rampa, 8, 0x1, 2, 1, 7, 3), T(0x40, 8, 0, 0));
			Assert.Equal((Transporte.TickTransporte.Rampa, 8, 0x1, 1, 0, 7, 3), T(0x80, 8, 2, 0));
			Assert.Equal((Transporte.TickTransporte.Rampa, 0, 0x1, 0, 7, 7, 3), T(0x40, 8, 0, 7));
			Assert.Equal((Transporte.TickTransporte.Rampa, unchecked((int)0x80000008), 0x1, 2, 6, 7, 3), T(0x40, unchecked((int)0x80000008), 0, 7));
			Assert.Equal((Transporte.TickTransporte.Rampa, 0x10, 0x1, 0, 0, 500, 12), T(0x40, unchecked((int)0xc0000118), 0, 0));
			Assert.Equal((Transporte.TickTransporte.Rampa, 0x10, 0x1, 0, 0, 7, 3), T(0x40, 0x10, 0, 0));
		}
	}
}
