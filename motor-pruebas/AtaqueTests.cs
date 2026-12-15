using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// Attack (trabajo 8, 0x40c = FUN_0042eb5c) medido en el exe con prueba_duelo.py (DUELO_ENLACE_AB=3 DUELO_PILA_A=8 DUELO_CELDA=13,8
	// DUELO_CELDA_B=x,8 … 600 9 9: 600 ticks iguales): sobre la partida 04, un Tank (9) del dueño 4 (CPU) en (13, 8) con el trabajo 8 y
	// el blanco en el enlace 3, y otro Tank del dueño 3 en (x, 8), en guerra y cada uno con el otro en el enlace 0.
	public class AtaqueTests
	{
		static (Partida, Unidad, Unidad) Duelo(int xB, int var18)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var a = ((IPartidaFabrica)p).CrearUnidad(9, 4, 4, 13 | 8 << 8, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(9, 3, 3, xB | 8 << 8, 0);
			p.Diplomacia[3 * 8 + 4] |= 2;
			p.Diplomacia[4 * 8 + 3] |= 2;
			a.Trabajos.Enlazar(0, b.Movil);
			b.Trabajos.Enlazar(0, a.Movil);
			if (var18 != 0)
				a.Trabajos.Fijar(0x18, var18);
			a.Trabajos.Empujar(8);
			a.Trabajos.Enlazar(3, b.Movil);
			return (p, a, b);
		}

		// B en (15, 8): en el tick 1 A lo tiene a tiro (0x168), para, lo pone en el enlace 0 y +0x33 |= 2; B se retira a su base (GoDest) y
		// en el tick 45 sale de tiro: A suelta el enlace 0 y la meta pasa a la celda de B (estaba a más de 3); desde el tick 80 A avanza y lo
		// persigue por el toroide, rehaciendo la meta cada vez que B se aleja más de 3 de ella
		[ConRecursosFact]
		public void ElTanquePersigueAlBlancoComoElExe()
		{
			var (p, a, b) = Duelo(15, 0);
			p.Tick();
			Assert.Equal(new[] { 8 }, a.Trabajos.Pila());
			Assert.Same(b.Movil, a.Trabajos.Enlace<object>(0));
			Assert.Equal(Movil.Estado.Ocioso, a.Movil.Banderas & Movil.Estado.Ocioso);
			Assert.Equal((80, 80), (a.Vida, b.Vida));
			for (var t = 1; t < 45; t++)
				p.Tick();
			Assert.Null(a.Trabajos.Enlace<object>(0));
			Assert.Equal((13 | 8 << 8, 17 | 6 << 8, 17 | 6 << 8), (a.Movil.Celda, a.Movil.Destino, b.Movil.Celda));
			for (var t = 45; t < 141; t++)
				p.Tick();
			Assert.Equal((17 | 6 << 8, 21 | 3 << 8, 21 | 2 << 8), (a.Movil.Celda, a.Movil.Destino, b.Movil.Celda));
			for (var t = 141; t < 600; t++)
				p.Tick();
			Assert.Equal((21 | 238 << 8, 20 | 231 << 8, 20 | 231 << 8), (a.Movil.Celda, a.Movil.Destino, b.Movil.Celda));
			Assert.Equal(new[] { 8 }, a.Trabajos.Pila());
			Assert.Same(b.Movil, a.Trabajos.Enlace<object>(3));
			Assert.Equal((74, 70), (a.Vida, b.Vida));
			Assert.Equal(0, p.FronteraCombate);
		}
	}
}
