using System.Collections.Generic;
using OpenArsenal.Logica.Construccion;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class IncendioHuellaTests
	{
		sealed class O { public bool Aliado = true, Edificio = true, Zona = true; public int B32 = 0x80; }

		static (O, int cuenta, int vistos) B(int fondos, int cuenta, params O[] espiral)
		{
			var vistos = 0;
			var r = TrabajosCombate.BuscarIncendio(fondos, ref cuenta, espiral.Length - 1, i => { vistos++; return espiral[i]; },
				o => o.Aliado, o => o.Edificio, o => o.B32, o => o.Zona);
			return (r, cuenta, vistos);
		}

		[Fact]
		public void SinFondosNoBusca() => Assert.Equal((null, 0, 0), B(4999, 7, new O()));

		[Fact]
		public void ConCuentaEnMarchaSoloBaja() => Assert.Equal((null, 6, 0), B(5000, 7, new O()));

		[Fact]
		public void HallaElPrimerEdificioAliadoQueArdeEnSuZona()
		{
			var bueno = new O();
			var r = B(5000, 0, null, new O { Aliado = false }, new O { Edificio = false }, new O { B32 = 0x40 }, new O { Zona = false }, bueno, new O());
			Assert.Equal((bueno, 0, 6), r);
			Assert.NotNull(B(5000, 0, new O { B32 = 0x100 }).Item1);
		}

		[Fact]
		public void SinHallazgoEsperaCincuenta() => Assert.Equal((null, 50, 3), B(5000, 0, null, new O { Aliado = false }, new O { B32 = 0 }));

		[Fact]
		public void OcuparHuellaApartaYOcupaSoloLaMascara()
		{
			var log = new List<string>();
			Colocacion.OcuparHuella<string>(2, (i, j) => !(i == 1 && j == 0), (i, j) => i == 0 && j == 0 ? "tanque" : null,
				(i, j) => i == 1 && j == 1, (i, j) => "llegando", o => log.Add("aparta " + o), (i, j) => log.Add($"ocupa {i},{j}"));
			Assert.Equal(new[] { "aparta tanque", "ocupa 0,0", "ocupa 0,1", "aparta llegando", "ocupa 1,1" }, log);
		}
	}
}
