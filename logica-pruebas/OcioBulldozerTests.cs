using OpenArsenal.Logica.Construccion;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class OcioBulldozerTests
	{
		static (Obra.OcioBulldozer, int, int?, int) O(bool grupo, int b33g, int b30g, bool zona, int? v8, bool sigue)
		{
			var b30 = 0x1001;
			var n = 0;
			var r = Obra.Ocio(ref b30, grupo, b33g, b30g, () => zona, ref v8, () => { n++; return sigue; });
			return (r, b30, v8, n);
		}

		[Fact]
		public void SinGrupoSoloQuitaLaBandera() => Assert.Equal((Obra.OcioBulldozer.Nada, 1, (int?)null, 0), O(false, 2, 0, true, null, true));

		[Fact]
		public void ConElGrupoAtacandoEnSuZonaLoSigue()
		{
			Assert.Equal((Obra.OcioBulldozer.Siguio, 1, (int?)null, 1), O(true, 2, 0, true, null, true));
			Assert.Equal((Obra.OcioBulldozer.Nada, 1, (int?)null, 1), O(true, 2, 0, true, null, false));
			Assert.Equal((Obra.OcioBulldozer.Nada, 1, (int?)249, 0), O(true, 2, 0, false, null, true));   // otra zona: cuenta
		}

		[Fact]
		public void CuentaAtrasDesde250YAlLlegarACeroLoSigueOApila()
		{
			Assert.Equal((Obra.OcioBulldozer.Nada, 1, (int?)249, 0), O(true, 0, 0, true, null, true));
			Assert.Equal((Obra.OcioBulldozer.Nada, 1, (int?)0, 0), O(true, 0, 0, true, 1, true));
			Assert.Equal((Obra.OcioBulldozer.Siguio, 1, (int?)0, 1), O(true, 0, 0, true, 0, true));
			Assert.Equal((Obra.OcioBulldozer.Apilar, 1, (int?)0, 1), O(true, 0, 0x1000, true, 0, false));
			Assert.Equal((Obra.OcioBulldozer.Nada, 1, (int?)0, 1), O(true, 0, 0x800, true, 0, false));
			Assert.Equal((Obra.OcioBulldozer.Siguio, 1, (int?)0x10000, 1), O(true, 0, 0, true, 0x10000, true));   // la cuenta es corta
		}
	}
}
