using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class BlancoEnRadioTests
	{
		sealed class O { public bool Guerra = true, Unidad, Armado = true, Atacable = true; public int B30, Dist; public string N; }

		static string B(bool editor, params O[] e)
		{
			var r = Autoapuntado.BlancoEnRadio(editor, e.Length - 1, i => e[i], o => o.Guerra, o => o.Unidad, o => o.Armado, o => o.B30,
				o => o.Atacable, o => o.Dist);
			return r?.N;
		}

		[Fact]
		public void EnElEditorNada() => Assert.Null(B(true, null, new O { N = "a", Dist = 1 }));

		[Fact]
		public void EdificioMasCercanoEstrictoYSoloEnGuerraYAtacableConDistanciaDeUnByte() =>
			Assert.Equal("lejos", B(false, new O { N = "cero", Dist = 0 }, new O { N = "a", Dist = 5 }, new O { N = "b", Dist = 3 },
				new O { N = "c", Dist = 3 }, new O { N = "paz", Guerra = false, Dist = 1 }, new O { N = "no", Atacable = false, Dist = 1 },
				new O { N = "lejos", Dist = 0x102 }));

		[Fact]
		public void UnidadArmadaQuietaOConBanderaGanaEnElActo()
		{
			Assert.Equal("u", B(false, null, new O { N = "a", Dist = 1 }, new O { N = "u", Unidad = true, Dist = 9 }));
			Assert.Equal("u", B(false, null, new O { N = "u", Unidad = true, B30 = 0x10100 }));
			Assert.Equal("u", B(false, null, new O { N = "u", Unidad = true, B30 = 0x20004000 | 0x10000 }));
			Assert.Equal("a", B(false, null, new O { N = "m", Unidad = true, B30 = 0x10000 }, new O { N = "a", Dist = 4 }));
			Assert.Equal("a", B(false, null, new O { N = "d", Unidad = true, Armado = false }, new O { N = "a", Dist = 4 }));
			Assert.Equal("a", B(false, null, new O { N = "m", Unidad = true, B30 = 0x20000 }, new O { N = "a", Dist = 4 }));
			Assert.Equal("b", B(false, null, new O { N = "a", Dist = 5 }, new O { N = "b", Dist = 3 }, new O { N = "c", Dist = 3 }));
		}
	}
}
