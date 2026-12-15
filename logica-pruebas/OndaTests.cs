using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class OndaTests
	{
		sealed class Lista : IAzar
		{
			readonly Queue<int> q;
			public readonly List<int> Pedidos = new List<int>();
			public Lista(params int[] v) { q = new Queue<int>(v); }
			public int Siguiente(int max) { Pedidos.Add(max); return q.Count > 0 ? q.Dequeue() : 0; }
		}

		[Fact]
		public void AnilloDeLaOnda()
		{
			Assert.Empty(Onda.Anillo(144, 144, 500, 600, new Lista()));
			var az = new Lista(7, 0);
			var p = Onda.Anillo(144, 96, 500, 600, az);   // r = 48, paso = 720 / 48 = 15° → 24 puntos
			Assert.Equal(24, p.Count);
			Assert.Equal((Trig.Seno(90, 48) + 7 + 500 - 4, (short)(Trig.Seno(0, 48) * 7 / 10) + 600 - 4 + 0), p[0]);
			Assert.Equal((Trig.Seno(105, 48) + 500 - 4, (short)(Trig.Seno(15, 48) * 7 / 10) + 600 - 4), p[1]);
			Assert.All(az.Pedidos, m => Assert.Equal(8, m));
			Assert.Equal(48, az.Pedidos.Count);
			Assert.Equal(72, Onda.Anillo(144, 0, 0, 0, new Lista()).Count);   // r = 144, paso 5 → 72 puntos
		}

		[Fact]
		public void AnilloPasoEntero()
		{
			Assert.Equal(360 / (100 * 5 / 7), Onda.Anillo(100, 93, 0, 0, new Lista()).Count);
		}
	}
}
