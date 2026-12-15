using System.Collections.Generic;
using OpenArsenal.Logica.Economia;
using OpenArsenal.Logica.Edificios;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class PegamentoCombateTests
	{

		[Fact]
		public void BomberosSeAcercanASieteDeLaCeldaDelObjeto()
		{
			(int, string) llamada = default;
			TrabajosCombate.AcercarseBomberos("c12", (d, c) => llamada = (d, c));
			Assert.Equal((7, "c12"), llamada);
		}

		sealed class Camion : ITrabajosCamion
		{
			public bool TieneMina { get; set; }
			public int Banderas30 { get; set; }
			public int Campo14 { get; set; }
			public int Campo4c { get; set; }
			public readonly List<string> Pila = new();
			public void Reemplazar(int t) => Pila.Add($"r{t:x}");
			public void Sacar() => Pila.Add("sacar");
		}

		[Fact]
		public void TrabajosDelCamion()
		{
			var c = new Camion { TieneMina = true };
			TrabajosCamion.IrALaMina(c);
			Assert.Equal(new[] { "r2b" }, c.Pila);
			var s = new Camion();
			TrabajosCamion.IrALaMina(s);
			Assert.Equal(new[] { "sacar" }, s.Pila);

			var p = new Camion { Banderas30 = 1 };
			TrabajosCamion.Paso49c(p);
			Assert.Equal((0x21, 0x4a8), (p.Banderas30, p.Campo14));
			Assert.Equal(new[] { "sacar" }, p.Pila);

			var q = new Camion { Banderas30 = 4 };
			TrabajosCamion.Paso4a0(q);
			Assert.Equal((0x20004, 10), (q.Banderas30, q.Campo4c));
			Assert.Equal(new[] { "r2d" }, q.Pila);
			foreach (var b in new[] { 0x10000, 0x100000 })
			{
				var r = new Camion { Banderas30 = b };
				TrabajosCamion.Paso4a0(r);
				Assert.Equal((b, 0), (r.Banderas30, r.Campo4c));
				Assert.Empty(r.Pila);
			}
		}

		[Fact]
		public void AlMorirElArmaElEdificioRetomaSuHuella()
		{
			var celdas = new Dictionary<(int, int), string>();
			for (var y = 10; y < 13; y++)
				for (var x = 20; x < 23; x++)
					celdas[(x, y)] = "arma";
			celdas[(22, 12)] = "tanque";                 // otra cosa en la huella: no se toca
			celdas[(23, 10)] = "arma";                   // fuera del lado 3: no se toca
			celdas[(21, 13)] = "arma";
			var muertas = new List<string>();
			ArmaMontada.AlMorir("arma", muertas.Add,
				() => ArmaMontada.RetomarHuella(20, 10, 3, (x, y) => celdas.TryGetValue((x, y), out var o) ? o : null,
					(x, y, o) => celdas[(x, y)] = o, "bunker"));
			Assert.Equal(new[] { "arma" }, muertas);
			Assert.Equal(8, CuentaDe(celdas, "bunker"));
			Assert.Equal("tanque", celdas[(22, 12)]);
			Assert.Equal("arma", celdas[(23, 10)]);
			Assert.Equal("arma", celdas[(21, 13)]);
			var nada = false;
			ArmaMontada.AlMorir<string>(null, _ => nada = true, () => nada = true);
			Assert.False(nada);
		}

		static int CuentaDe(Dictionary<(int, int), string> c, string v)
		{
			var n = 0;
			foreach (var o in c.Values)
				if (o == v)
					n++;
			return n;
		}
	}
}
