using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class AutoapuntadoTests
	{
		sealed class O { public string N; public int D; public bool Armado, Unidad = true, Enemigo = true, Directo = true; public O[] Enlaces = new O[0]; }

		static readonly Autoapuntado.Predicados<O> P = new() { Distancia = o => o.D, Armado = o => o.Armado, Unidad = o => o.Unidad };

		[Fact]
		public void CadenciaDe51Ticks()
		{
			var c = 0;
			var busquedas = Enumerable.Range(0, 153).Count(_ => Autoapuntado.Toca(ref c));
			Assert.Equal(3, busquedas);   // ticks 0, 51, 102
			Assert.Equal(12 + 5 * 24, Autoapuntado.RadioArma(5));
		}

		[Fact]
		public void CandidatosComoFUN_00454f5e()
		{
			var casa = new O { N = "house", Directo = false };
			var tanque = new O { N = "medium-tank" };
			var lejano = new O { N = "lejano" };
			var amigo = new O { N = "amigo", Enemigo = false, Enlaces = new[] { lejano, tanque } };
			var l = Autoapuntado.Candidatos(new[] { casa, tanque, amigo, tanque }, o => o.Enemigo, o => o.Directo, o => o.Enlaces);
			Assert.Equal("medium-tank,lejano", string.Join(",", l.Select(o => o.N)));   // la casa no es blanco directo; el amigo pasa sus blancos
		}

		[Fact]
		public void ElArmadoMasCercanoGanaAlDesarmado()
		{
			var camion = new O { N = "truck", D = 20 };
			var tanque = new O { N = "medium-tank", D = 60, Armado = true };
			var r = Autoapuntado.Elegir(new List<O> { camion, tanque }, default, 100, P);
			Assert.Same(tanque, r.E0);
			Assert.Same(tanque, r.E5);   // el enlace 5 recibe el mismo blanco que el 0
		}

		[Fact]
		public void SinArmadoLaUnidadAntesQueElEdificio()
		{
			var fabrica = new O { N = "factory", D = 10, Unidad = false };
			var camion = new O { N = "truck", D = 50 };
			Assert.Same(camion, Autoapuntado.Elegir(new List<O> { fabrica, camion }, default, 100, P).E0);
			Assert.Same(fabrica, Autoapuntado.Elegir(new List<O> { fabrica }, default, 100, P).E0);
			// fuera del radio del arma no cuenta
			Assert.Null(Autoapuntado.Elegir(new List<O> { new O { D = 101, Armado = true } }, default, 100, P).E0);
		}

		[Fact]
		public void ArmadoQueNoEsUnidadCedeALaUnidadDesarmada()
		{
			var bunker = new O { N = "bunker", D = 10, Armado = true, Unidad = false };
			var camion = new O { N = "truck", D = 90 };
			// la unidad desarmada solo se anota si está más cerca que el tope del momento: depende del orden de la espiral, como en el exe
			Assert.Same(camion, Autoapuntado.Elegir(new List<O> { camion, bunker }, default, 100, P).E0);
			Assert.Same(bunker, Autoapuntado.Elegir(new List<O> { bunker, camion }, default, 100, P).E0);
		}

		[Fact]
		public void ElBlancoActualSeConservaEnRadio()
		{
			var actual = new O { N = "actual", D = 80, Armado = true };
			var otro = new O { N = "otro", D = 85, Armado = true };
			var cerca = new O { N = "cerca", D = 30, Armado = true };
			Assert.Same(actual, Autoapuntado.Elegir(new List<O> { otro }, (actual, null, null, null), 100, P).E0);  // su distancia es el tope
			Assert.Same(cerca, Autoapuntado.Elegir(new List<O> { cerca }, (actual, null, null, null), 100, P).E0);
			actual.D = 120;   // salió del radio → se suelta
			Assert.Same(otro, Autoapuntado.Elegir(new List<O> { otro }, (actual, null, null, null), 100, P).E0);
		}

		[Fact]
		public void ExploradorComoFUN_004731b5()
		{
			var c = 0;
			Assert.Equal(3, Enumerable.Range(0, 15).Count(_ => Explorador.Toca(ref c)));   // cada 5 ticks
			// el anillo de radio 6 de la espiral es exactamente 121..168
			Assert.All(Enumerable.Range(Explorador.Desde, Explorador.Hasta - Explorador.Desde + 1),
				i => Assert.Equal(6, System.Math.Max(System.Math.Abs(OpenArsenal.Logica.Terreno.Espiral.Celdas[i].X), System.Math.Abs(OpenArsenal.Logica.Terreno.Espiral.Celdas[i].Y))));
			Assert.Equal(5, System.Math.Max(System.Math.Abs(OpenArsenal.Logica.Terreno.Espiral.Celdas[120].X), System.Math.Abs(OpenArsenal.Logica.Terreno.Espiral.Celdas[120].Y)));
			var camion = new O { N = "truck" };
			var tanque = new O { N = "medium-tank", Armado = true };
			var mio = new O { N = "mio", Armado = true, Enemigo = false };
			var objs = new Dictionary<int, O> { [121] = camion, [122] = mio, [130] = tanque };
			Assert.Same(tanque, Explorador.Avistar(i => objs.TryGetValue(i, out var o) ? o : null, o => o.Enemigo, o => o.Armado));
		}
	}
}
