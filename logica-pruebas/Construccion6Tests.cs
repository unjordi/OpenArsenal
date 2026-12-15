using System.Collections.Generic;
using OpenArsenal.Logica.Economia;
using OpenArsenal.Logica.Edificios;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class Construccion6Tests
	{
		sealed class Camion : ITrabajosCamion
		{
			public bool TieneMina { get; set; }
			public int Banderas30 { get; set; }
			public int Campo14 { get; set; }
			public int Campo4c { get; set; }
			public readonly List<string> Log = new();
			public void Reemplazar(int t) => Log.Add($"r{t:x}");
			public void Sacar() => Log.Add("sacar");
		}

		[Fact]
		public void LlegarALaFundicion()
		{
			var c = new Camion { Banderas30 = 0x21 };
			int e = 9, r = 5;
			Assert.True(TrabajosCamion.LlegarAFundicion(c, true, ref e, ref r));
			Assert.Equal((0x4b8, 2, 0, 9), (c.Campo14, e, r, c.Banderas30));
			Assert.Equal(new[] { "sacar" }, c.Log);
			var s = new Camion { Banderas30 = 0x21 };
			Assert.False(TrabajosCamion.LlegarAFundicion(s, false, ref e, ref r));
			Assert.Equal(new[] { "sacar" }, s.Log);
			Assert.Equal(0x21, s.Banderas30);
			var d = new Camion { Banderas30 = 0x20000 };
			Assert.False(TrabajosCamion.LlegarAFundicion(d, true, ref e, ref r));
			Assert.Empty(d.Log);
		}
	}
}
