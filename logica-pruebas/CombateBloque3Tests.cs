using System.Collections.Generic;
using OpenArsenal.Logica.Terreno;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class CombateBloque3Tests
	{
		sealed class Cero : IAzar { public int Siguiente(int max) => 0; }

		[Fact]
		public void RacimoDeFragmentosConDatoCadaDos()
		{
			var a = new Proyectil.Arma { Cuadros = 1, VelMax = 2, Alcance = 10 };
			var l = Proyectil.Fragmentos(a, 3, 40, 50, 7, new Cero());
			Assert.Equal(new[] { 7, 9, 11 }, l.ConvertAll(p => p.Dato));
			Assert.All(l, p => Assert.Equal((40, 50), (p.X, p.Y)));
			Assert.Empty(Proyectil.Fragmentos(a, 0, 0, 0, 0, new Cero()));
			Assert.Equal(1, Proyectil.Fragmentos(a, 0x101, 0, 0, 0, new Cero()).Count);   // n es un byte
		}

		[Fact]
		public void RafagaDelKatuchaYDelLanzacohetes()
		{
			var tiros = new List<(int, int, int, int)>();
			var cuenta = 0;
			for (var t = 0; t < 30; t++)
			{
				var r = Rafaga.Katucha.Tiro(100, ref cuenta);
				if (r.Tiro >= 0)
					tiros.Add((t, r.Tiro, r.Y, r.Z));
				cuenta--;
			}

			// cuenta arranca en la recarga (100): sale en transcurrido 0, 5 y 10, la boca baja 5 por tiro
			Assert.Equal(new[] { (0, 0, -5, -14), (5, 1, 0, -14), (10, 2, 5, -14) }, tiros);
			cuenta = 100 - 5;
			var rl = Rafaga.RocketLauncher.Tiro(100, ref cuenta);
			Assert.Equal((1, (sbyte)8, (sbyte)0, (sbyte)-6), rl);
			cuenta = 100 - 10;
			Assert.Equal(-1, Rafaga.RocketLauncher.Tiro(100, ref cuenta).Tiro);   // solo 2 tiros
			cuenta = 100 - 6;
			Assert.Equal(-1, Rafaga.Katucha.Tiro(100, ref cuenta).Tiro);           // entre tiros
		}

		[Fact]
		public void BuscarFuegoHaciaDentroDeLaEspiral()
		{
			var fuego = new HashSet<(int, int)> { (10 + Espiral.Celdas[3].X, 20 + Espiral.Celdas[3].Y), (10, 20) };
			var i = 8;
			Assert.True(Espiral.BuscarHaciaDentro(10, 20, ref i, (x, y) => fuego.Contains((x, y))));
			Assert.Equal(3, i);
			i = 2;
			Assert.True(Espiral.BuscarHaciaDentro(10, 20, ref i, (x, y) => fuego.Contains((x, y))));
			Assert.Equal(0, i);
			i = 8;
			Assert.False(Espiral.BuscarHaciaDentro(10, 20, ref i, (_, _) => false));
			Assert.Equal(8, i);
		}
	}
}
