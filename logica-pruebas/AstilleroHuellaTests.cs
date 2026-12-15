using System.Collections.Generic;
using OpenArsenal.Logica.Construccion;
using OpenArsenal.Logica.Edificios;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class AstilleroHuellaTests
	{
		[Theory]
		[InlineData(0, 13, 19)]
		[InlineData(1, 9, 23)]
		[InlineData(2, 10, 24)]
		[InlineData(3, 14, 20)]
		public void Frente(int v, int ex, int ey) => Assert.Equal((ex, ey), Astillero.Frente(v, 10, 20));

		[Fact]
		public void FrenteConVarianteInvalida() => Assert.Null(Astillero.Frente(4, 10, 20));

		static string Celdas(int v, int n)
		{
			var l = new List<string>();
			Astillero.Entorno(v, n, (dx, dy) => { l.Add($"{dx},{dy}"); return true; });
			return $"{l.Count}:{l[0]}:{l[^1]}";
		}

		[Fact]
		public void EntornoRecorreElCuadradoAmpliadoSinElLadoDelAgua()
		{
			Assert.Equal("24:-1,1:4,4", Celdas(0, 4));
			Assert.Equal("24:1,-1:4,4", Celdas(1, 4));
			Assert.Equal("24:-1,-1:4,2", Celdas(2, 4));
			Assert.Equal("24:-1,-1:2,4", Celdas(3, 4));
			Assert.True(Astillero.Entorno(0, 4, (dx, dy) => dy > 0));
			Assert.False(Astillero.Entorno(0, 4, (dx, dy) => !(dx == 3 && dy == 4)));
			Assert.False(Astillero.Entorno(4, 4, (dx, dy) => true));
		}

		[Fact]
		public void MarcarHuellaSaltaLaCostaYLosObjetosDelMapa()
		{
			var marcas = new List<(int, int, bool)>();
			Colocacion.MarcarHuella(false, 2, false, (i, j) => i == 1 && j == 0 ? 0x87 : 0x10, (i, j, l) => marcas.Add((i, j, l)));
			Assert.Equal(new[] { (0, 0, false), (0, 1, false), (1, 1, false) }, marcas);
			marcas.Clear();
			Colocacion.MarcarHuella(false, 1, true, (i, j) => 0x187, (i, j, l) => marcas.Add((i, j, l)));   // tile = byte → 0x87
			Assert.Empty(marcas);
			Colocacion.MarcarHuella(false, 1, true, (i, j) => 0x10, (i, j, l) => marcas.Add((i, j, l)));
			Assert.Equal(new[] { (0, 0, true) }, marcas);
			marcas.Clear();
			Colocacion.MarcarHuella(true, 2, true, (i, j) => 0x10, (i, j, l) => marcas.Add((i, j, l)));
			Assert.Empty(marcas);
		}
	}
}
