using System.Collections.Generic;
using OpenArsenal.Logica;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class ProyectilTests
	{
		sealed class Cola : IAzar
		{
			readonly Queue<int> q;
			public readonly List<int> Pedidos = new();
			public Cola(params int[] v) { q = new Queue<int>(v); }
			public int Siguiente(int max) { Pedidos.Add(max); return q.Count > 0 ? q.Dequeue() : 0; }
		}

		static Proyectil.Arma Recta(int vel = 4) => new() { Cuadros = 1, VelMax = vel, Alcance = 10 };

		[Fact]
		public void OndaYNapalmSustituyenAlVueloNormal()
		{
			var onda = Recta();
			onda.Banderas = 0x100;
			var p = Proyectil.Disparar(onda, 0, 0, 100, 0, new Cola());
			Assert.Equal(Proyectil.Especial.Onda, p.Paso(new Cola()));
			Assert.Equal((0, 96), (p.X, p.Restante));   // descuenta pero no se mueve
			var napalm = Recta();
			napalm.Banderas = 0x80;
			var q = Proyectil.Disparar(napalm, 0, 0, 100, 0, new Cola());
			Assert.Equal(Proyectil.Especial.Napalm, q.Paso(new Cola()));
			Assert.Equal(4, q.X);
		}
	}
}
