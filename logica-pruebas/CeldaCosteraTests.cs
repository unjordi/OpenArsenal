using OpenArsenal.Logica.Construccion;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class CeldaCosteraTests
	{
		static bool Agua(int t) => t == 0x87;

		[Theory]
		[InlineData(0, 2, 0)]
		[InlineData(1, 0, 2)]
		[InlineData(2, 1, 3)]
		[InlineData(3, 3, 1)]
		public void ElLadoDelAguaPideTileDeCostaYElRestoConstruible(int variante, int dx, int dy)
		{
			Assert.True(Colocacion.CeldaCostera(0x87, variante, dx, dy, 3, Agua));
			Assert.False(Colocacion.CeldaCostera(0x800 | 0x10, variante, dx, dy, 3, Agua));   // en el lado del agua no basta el 0x800
			// la celda opuesta: tierra construible
			int ox = variante == 1 ? 3 : variante == 3 ? 0 : dx, oy = variante == 0 ? 3 : variante == 2 ? 0 : dy;
			Assert.True(Colocacion.CeldaCostera(0x800, variante, ox, oy, 3, Agua));
			Assert.False(Colocacion.CeldaCostera(0x87, variante, ox, oy, 3, Agua));
		}

		[Fact]
		public void Ocupada0xf000OVarianteInvalidaNunca()
		{
			Assert.False(Colocacion.CeldaCostera(0x1087, 0, 1, 0, 3, Agua));
			Assert.False(Colocacion.CeldaCostera(0x8800, 0, 1, 1, 3, Agua));
			Assert.False(Colocacion.CeldaCostera(0x800, 4, 1, 1, 3, Agua));
			Assert.True(Colocacion.CeldaCostera(0x200 | 0x87, 0, 1, 0, 3, Agua));   // tile = rejilla & 0x1ff (0x87 + 0x200 → 0x87)
		}
	}
}
