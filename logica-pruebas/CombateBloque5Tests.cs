using System.Collections.Generic;
using OpenArsenal.Logica.Economia;
using OpenArsenal.Logica.Edificios;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class CombateBloque5Tests
	{

		[Fact]
		public void InicioDeLaCapturaDelHQ()
		{
			Assert.Equal((9, 19), TomaHQ.IniciarCaptura(true, true, 10, 20, x => x, y => y));
			Assert.Equal((127, 0), TomaHQ.IniciarCaptura(true, true, 0, 1, x => x < 0 ? x + 128 : x, y => y));
			Assert.Null(TomaHQ.IniciarCaptura(true, false, 10, 20, x => x, y => y));
			Assert.Null(TomaHQ.IniciarCaptura(false, true, 10, 20, x => x, y => y));
		}

		[Fact]
		public void IniRepai()
		{
			int b33 = 0, e33 = 0, e30 = 0x8000001, ocupado = 0;
			Assert.Equal(TrabajosCombate.InicioReparacion.Entra, TrabajosCombate.IniRepai(ref b33, true, true, ref e33, ref e30, () => ocupado++));
			Assert.Equal((0, 4, 1, 1), (b33, e33, e30, ocupado));
			b33 = 0; e33 = 0; e30 = 1;
			Assert.Equal(TrabajosCombate.InicioReparacion.Espera, TrabajosCombate.IniRepai(ref b33, true, true, ref e33, ref e30, () => ocupado++));
			Assert.Equal((2, 4, 1, 1), (b33, e33, e30, ocupado));
			b33 = 0; e33 = 0;
			Assert.Equal(TrabajosCombate.InicioReparacion.Abortar, TrabajosCombate.IniRepai(ref b33, false, true, ref e33, ref e30, () => ocupado++));
			Assert.Equal((2, 0), (b33, e33));
			Assert.Equal(TrabajosCombate.InicioReparacion.Abortar, TrabajosCombate.IniRepai(ref b33, true, false, ref e33, ref e30, () => ocupado++));
			Assert.Equal(0, e33);
		}

		[Fact]
		public void AtaqueDelPortaaviones()
		{
			Assert.Equal(TrabajosCombate.AtaquePortaaviones.Disparar, TrabajosCombate.Portaaviones(true, 0, true, () => false));
			Assert.Equal(TrabajosCombate.AtaquePortaaviones.Acercarse, TrabajosCombate.Portaaviones(true, 0, false, () => true));
			Assert.Equal(TrabajosCombate.AtaquePortaaviones.Detener, TrabajosCombate.Portaaviones(true, 0, false, () => false));
			Assert.Equal(TrabajosCombate.AtaquePortaaviones.Detener, TrabajosCombate.Portaaviones(true, 0x40, true, () => true));
			Assert.Equal(TrabajosCombate.AtaquePortaaviones.Detener, TrabajosCombate.Portaaviones(false, 0, true, () => true));
		}

		[Fact]
		public void DestructorPrefiereAlCandidatoDelSonar()
		{
			var log = new List<string>();
			int radioPedido = -1;
			bool Ruta(string c, int max) { radioPedido = max; return c == "sub"; }
			Assert.Equal("sub", Destructor.Buscar("sub", 6, Ruta, () => log.Add("soltar"), r => "otro"));
			Assert.Equal(12, radioPedido);
			Assert.Empty(log);
			Assert.Equal("otro", Destructor.Buscar("lejos", 6, Ruta, () => log.Add("soltar"), r => "otro"));
			Assert.Equal(new[] { "soltar" }, log);
			log.Clear();
			Assert.Equal("g4", Destructor.Buscar<string>(null, 4, Ruta, () => log.Add("soltar"), r => $"g{r}"));
			Assert.Empty(log);
		}
	}
}
