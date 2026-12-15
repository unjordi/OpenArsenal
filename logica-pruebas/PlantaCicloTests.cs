using System.Collections.Generic;
using OpenArsenal.Logica.Terreno;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class PlantaCicloTests
	{
		sealed class Cola : IAzar
		{
			readonly Queue<int> q;
			public readonly List<int> Pedidos = new();
			public Cola(params int[] v) { q = new Queue<int>(v); }
			public int Siguiente(int max) { Pedidos.Add(max); return q.Dequeue(); }
		}

		[Fact]
		public void CrecerRecargaLaEsperaYTalaOSiembraSegunLaEtapa()
		{
			int e = 9, b = 0x0a;
			Assert.Equal(Planta.Paso.Nada, Planta.Crecer(new Cola(5), 100, ref e, 0, ref b));
			Assert.Equal((105, 0x0a), (e, b));
			Assert.Equal(Planta.Paso.Sembrar, Planta.Crecer(new Cola(0), 100, ref e, 1, ref b));
			Assert.Equal(0x09, b);
			b = 0x08;
			Assert.Equal(Planta.Paso.Nada, Planta.Crecer(new Cola(0), 100, ref e, 1, ref b));
			Assert.Equal(Planta.Paso.Talar, Planta.Crecer(new Cola(0), 100, ref e, 3, ref b));
		}

		[Theory]
		[InlineData(0x5f, 2, 0x58)]
		[InlineData(0x9f, 7, 0x9e)]
		[InlineData(0xb8, 0, 0xb0)]
		[InlineData(0x8f, 0, 0x8f)]
		public void Talar(int tile, int azar, int esperado)
		{
			var b = 1;
			Assert.Equal(esperado, Planta.Talar(tile, new Cola(azar), ref b));
			Assert.Equal(9, b);
		}

		[Fact]
		public void SembrarEligeEntreLasCandidatasYTiraLaProbabilidad()
		{
			var tiles = new Dictionary<(int, int), int> { [(11, 10)] = 0x56, [(12, 10)] = 0x98, [(13, 10)] = 0x8f, [(14, 10)] = 0xb3, [(15, 10)] = 0x56 };
			int Tile(int x, int y) => tiles.TryGetValue((x, y), out var t) ? t : 0x8f;
			var a = new Cola(1, 49);
			var r = Planta.Sembrar(10, 10, 0, false, i => (i, 0), Tile, (x, y) => x == 14, (x, y) => x == 16 ? 7 : 4, a);
			Assert.Equal(new[] { 2, 100 }, a.Pedidos);     // candidatas (11,10) y (12,10): la 14 está ocupada y la 15 tiene la vecina en banda 7
			Assert.Equal((12, 10), r);
			Assert.Null(Planta.Sembrar(10, 10, 0, false, i => (i, 0), Tile, (x, y) => x == 14, (x, y) => x == 16 ? 7 : 4, new Cola(0, 50)));
			Assert.Equal((14, 10), Planta.Sembrar(10, 10, 0, true, i => (i, 0), Tile, (x, y) => x == 14, (x, y) => x == 16 ? 7 : 4, new Cola(2, 0)));
			Assert.Null(Planta.Sembrar(10, 10, 0, false, i => (i + 30, 0), Tile, (x, y) => false, (x, y) => 4, new Cola()));
		}
	
		[Fact]
		public void SembrarMiraDeLaUnoALaDiecinueveYLaVecinaDeAbajo()
		{
			var bosque = new HashSet<(int, int)> { (10, 10), (11, 10), (29, 10), (30, 10) };
			var a = new Cola(0, 0);
			var r = Planta.Sembrar(10, 10, 1, false, i => (i, 0), (x, y) => bosque.Contains((x, y)) ? 0x9a : 0x8f, (x, y) => false,
				(x, y) => x == 11 && y == 11 ? 7 : 4, a);
			Assert.Equal(new[] { 1, 100 }, a.Pedidos);   // solo (29, 10): la propia (i = 0) y la 20 no se miran; (11, 10) tiene abajo banda 7
			Assert.Equal((29, 10), r);
		}
		[Fact]
		public void TickMuereEsperaYOscila()
		{
			int vaiven = 0, cuadro = 5, b = 0;
			Assert.Equal(Planta.Tick.Muere, Planta.Latido(false, ref vaiven, ref cuadro, ref b, 5852, 0, 0, false, out var crecer));
			Assert.False(crecer);
			Assert.True(Planta.CeldaDeSemilla(0x9f));
			Assert.False(Planta.CeldaDeSemilla(0x5e));

			vaiven = 2;
			Assert.Equal(Planta.Tick.Espera, Planta.Latido(true, ref vaiven, ref cuadro, ref b, 5852, 0, 0, false, out crecer));
			Assert.Equal(1, vaiven);
			Assert.False(crecer);

			vaiven = 0;
			Assert.Equal(Planta.Tick.Oscila, Planta.Latido(true, ref vaiven, ref cuadro, ref b, 5852, 0, 0, false, out crecer));
			Assert.Equal((2, 4, 0), (vaiven, cuadro, b));
			Assert.True(crecer);

			vaiven = 0; cuadro = 2;
			Planta.Latido(true, ref vaiven, ref cuadro, ref b, 5852, 0, 0, true, out crecer);
			Assert.Equal((2, 4), (cuadro, b));
			Assert.False(crecer);

			vaiven = 0; cuadro = 7; b = 4;
			Planta.Latido(true, ref vaiven, ref cuadro, ref b, 5900, 1, 2, false, out crecer);
			Assert.Equal((8, 4), (cuadro, b));
			vaiven = 0;
			Planta.Latido(true, ref vaiven, ref cuadro, ref b, 5900, 1, 2, false, out crecer);
			Assert.Equal((8, 0), (cuadro, b));
		}
	}
}
