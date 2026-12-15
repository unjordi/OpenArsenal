using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class DefensaAerodromoTests
	{
		sealed class U { public U Also(System.Action<U> a) { a(this); return this; } public string N; public int D; public bool Aire; public bool Apoyo; public bool Armado = true; public bool Comun = true; public override string ToString() => N; }

		static List<U> B(DefensaAerodromo.Enlaces<U> e, bool cpu, params U[] us) =>
			DefensaAerodromo.Blancos(us, e, cpu, u => u.D, u => u.Aire, u => u.Apoyo);

		[Fact]
		public void BlancosDelAerodromo()
		{
			var lejos = new U { N = "lejos", D = 30, Aire = true };
			var apoyo = new U { N = "apoyo", D = 40, Aire = true, Apoyo = true };     // ataca algo nuestro cerca: cuenta hasta 50
			var tanque = new U { N = "medium-tank", D = 20 };
			var e = new DefensaAerodromo.Enlaces<U>();
			var salen = B(e, false, lejos, apoyo, tanque);
			Assert.Same(apoyo, e.E10);
			Assert.Null(e.E0);                         // humano: tierra a < 15
			Assert.Equal(new[] { apoyo }, salen);
			var e2 = new DefensaAerodromo.Enlaces<U>();
			B(e2, true, tanque);                       // CPU: tierra a < 30
			Assert.Same(tanque, e2.E0);
			// sin candidatos: suelta el 0x10 a más de 25, el 0 a más de 15/30 y el 0x17 a más de 15
			var e3 = new DefensaAerodromo.Enlaces<U> { E10 = lejos, E0 = tanque, E17 = new U { N = "a17", D = 16 } };
			Assert.Empty(B(e3, false));
			Assert.Null(e3.E10);
			Assert.Null(e3.E0);
			Assert.Null(e3.E17);
			var e4 = new DefensaAerodromo.Enlaces<U> { E10 = new U { D = 25, Aire = true }, E17 = new U { D = 15 } };
			B(e4, false);
			Assert.NotNull(e4.E10);                    // a 25 se queda
			Assert.NotNull(e4.E17);
		}

		[Fact]
		public void ElMasCercanoYElApoyoTardioSobrescribe()
		{
			var a = new U { N = "a", D = 10, Aire = true };
			var b = new U { N = "b", D = 45, Aire = true, Apoyo = true };  // después y más lejos, pero cumple el apoyo → se queda
			var e = new DefensaAerodromo.Enlaces<U>();
			B(e, false, a, b);
			Assert.Same(b, e.E10);
		}

		[Fact]
		public void CazaYTactico_OrdenDePrioridad()
		{
			var x10 = new U { N = "x10", D = 40 }; var x17 = new U { N = "x17", D = 14 }; var x0 = new U { N = "x0", D = 14 };
			var p17 = new U { N = "p17", D = 14 }; var p5 = new U { N = "p5", D = 9 };
			int D(U u) => u.D;
			var af = new DefensaAerodromo.Enlaces<U> { E10 = x10, E17 = x17, E0 = x0 };
			var yo = new DefensaAerodromo.Enlaces<U> { E17 = p17, E5 = p5 };
			Assert.Same(x10, DefensaAerodromo.Caza(af, yo, D, D));    // el 0x10 sin tope
			af.E10 = null;
			Assert.Same(x17, DefensaAerodromo.Caza(af, yo, D, D));
			af.E17 = null;
			Assert.Same(p17, DefensaAerodromo.Caza(af, yo, D, D));
			yo.E17 = null;
			Assert.Same(x0, DefensaAerodromo.Caza(af, yo, D, D));
			af.E0 = null;
			Assert.Same(p5, DefensaAerodromo.Caza(af, yo, D, D));
			p5.D = 10;
			Assert.Null(DefensaAerodromo.Caza(af, yo, D, D));
			var t0 = new U { D = 99 };
			Assert.Same(t0, DefensaAerodromo.Tactico(new DefensaAerodromo.Enlaces<U> { E0 = t0, E10 = x10 }, yo, D, D));  // el 0 sin tope
			Assert.Same(p5, DefensaAerodromo.Tactico(new DefensaAerodromo.Enlaces<U>(), yo, D, D));                          // 5 propio < 15
		}

		[Fact]
		public void AutoapuntadoDeAvion_SoloArmadosYDosEnlaces()
		{
			var desarmado = new U { N = "truck", D = 10, Armado = false };
			var tanque = new U { N = "medium-tank", D = 200 };
			var cerca = new U { N = "cerca", D = 100 };
			var avion = new U { N = "avion", D = 300, Comun = false, Aire = true };
			var p = new Autoapuntado.Predicados<U> { Distancia = u => u.D, Armado = u => u.Armado, Unidad = _ => true, Comun = u => u.Comun, Enlace17 = u => u.Aire };
			var (e5, e17) = Autoapuntado.ElegirAvion(new List<U> { desarmado, tanque, cerca, avion }, (null, null), p);
			Assert.Same(cerca, e5);
			Assert.Same(avion, e17);
			var lejano = new U { D = 240 };
			var (f5, _) = Autoapuntado.ElegirAvion(new List<U> { lejano }, (null, null), p);
			Assert.Null(f5);                                                   // tierra a < 240 px
		}

		[Fact]
		public void Submarino_TorpedoSoloABarcosYMarcaDeBajar()
		{
			var tanque = new U { N = "medium-tank", D = 100 };                       // de tierra armado: enlace 5 + avistado + baja
			var pegado = new U { N = "pegado", D = 20, Aire = true /* barco */ };
			var barco = new U { N = "barco", D = 60, Aire = true };
			var lejos = new U { N = "lejos", D = 200, Aire = true };           // más allá del torpedo
			var vistos = new List<U>();
			var p = new Autoapuntado.Predicados<U> { Distancia = u => u.D, Armado = u => u.Armado, Unidad = _ => true };
			var r = Autoapuntado.ElegirSubmarino(new List<U> { tanque, pegado, barco, lejos }, (null, null, null, null), 5 * 24 + 12, p, u => u.Aire, vistos.Add);
			Assert.Same(barco, r.E0);          // < 24 px no; el de 60 sí; el de 200 fuera del alcance (132)
			Assert.Same(barco, r.E5);          // con torpedo, el 5 = el 0
			Assert.True(r.Baja);
			Assert.Equal(4, vistos.Count);
			var sinNada = Autoapuntado.ElegirSubmarino(new List<U> { new U { D = 400 } }, (null, null, null, null), 132, p, _ => false, _ => { });
			Assert.False(sinNada.Baja);        // a 400 px (> 360) no
			Assert.Null(sinNada.E0);
		}

		[Fact]
		public void TorpedoDeProa_SoloAlFrenteYPrefiereArmados()
		{
			// (distancia px, rumbo hacia, armado, barco)
			var atras = new U { N = "atras", D = 50 };
			var frente = new U { N = "frente", D = 90 };
			var desarmado = new U { N = "desarmado", D = 40, Armado = false };
			var cerca = new U { N = "cerca", D = 20 };
			var rumbo = new Dictionary<U, int> { [atras] = 0, [frente] = 8, [desarmado] = 8, [cerca] = 8 };
			U T(params U[] us) => Autoapuntado.TorpedoProa(us, 8, 5, u => u.D, _ => true, u => u.Armado, u => rumbo[u]);
			Assert.Same(frente, T(atras, frente, cerca));         // el de atrás no (rumbo 0); el pegado (< 24 px) no
			Assert.Same(frente, T(frente, desarmado));            // el desarmado no desplaza al armado
			Assert.Same(frente, T(desarmado, frente));            // el armado sí desplaza al desarmado
			Assert.Null(T(new U { D = 121 }.Also(u => rumbo[u] = 8)));   // alcance 5 → < 121 px
		}
	}
}
