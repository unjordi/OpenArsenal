using System.Collections.Generic;
using OpenArsenal.Logica.Edificios;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class GraficosPiezasTests
	{
		[Theory]
		[InlineData(0, 0, 8)]
		[InlineData(5, 5, 13)]
		[InlineData(12, 12, 4)]
		[InlineData(0x10f, 15, 7)]
		public void TorretaYPopa(int rumbo, int torreta, int popa) => Assert.Equal((torreta, popa), TorretaPopa.Fijar(rumbo));

		[Fact]
		public void LaDefensaTiraBuscaYMarca()
		{
			var log = new List<string>();
			ArmaTorreta.TickDefensa(() => log.Add("tira"), () => log.Add("busca"), m => log.Add($"marca {m:x}"));
			Assert.Equal(new[] { "tira", "busca", "marca 100" }, log);
		}
	}
}
