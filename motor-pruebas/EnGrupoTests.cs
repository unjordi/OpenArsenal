using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// Trabajo 0x36 (0x450 = FUN_0042f375) de un Fire Boat (20) del campamento 6 en el grupo naval 1008 de la partida 04 (+0x30 con 0x1000 y
	// en asalto, +0x33 & 0x10; categoría 3, así que su 0x468 = FUN_004734ad sigue al punto 1, (191, 12)). Diferencial: DUELO_SIN_BLANCO=1
	// DUELO_CELDA=<celda> DUELO_CELDA_B=177,24 DUELO_DUENOS=6,6 DUELO_GRUPO=1008 DUELO_TRABAJO=0x36 prueba_duelo.py … 300 20 25
	public class EnGrupoTests
	{
		static (Partida, Unidad) BoteEnGrupo(int celda)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")),
				new[] { Camion.RolMina, Camion.RolFundicion }, BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var g = p.EdificiosPorId[1008];
			Assert.Equal((0x1000, 0x10, 3), ((int)g.Banderas & 0x1000, g.Banderas33 & 0x10, g.Encargo & 0xff));   // el escenario: grupo con 0x1000, en asalto, naval
			var a = ((IPartidaFabrica)p).CrearUnidad(20, 6, 6, celda, 0);
			a.Trabajos.Enlazar(0x12, g);
			a.Trabajos.Empujar(0x36);
			return (p, a);
		}

		// lejos del punto (12 celdas): el bombero sigue al grupo hasta 7 de su punto 1 y sigue en 0x36
		[ConRecursosFact]
		public void ElBomberoDelGrupoLoSigueHastaSuPunto()
		{
			var (p, a) = BoteEnGrupo(179 | 12 << 8);
			p.Tick();
			Assert.Equal((0x36, 191 | 12 << 8, 0), (a.Trabajos.Actual, a.Movil.Destino, p.FronteraCombate));
		}

		// a 4 del punto: no tiene a quién seguir y, con el grupo en asalto y en su zona, pasa al asalto (0x37) con +0x33 |= 4
		[ConRecursosFact]
		public void ElBomberoJuntoAlPuntoPasaAlAsalto()
		{
			var (p, a) = BoteEnGrupo(187 | 12 << 8);
			p.Tick();
			Assert.Equal((0x37, 0x4000000, 0), (a.Trabajos.Actual, (int)a.Movil.Banderas & 0x4000000, p.FronteraCombate));
		}

		// Super Tank (12) del campamento 5 en (100, 3), en el grupo terrestre 925 (con 0x1000, sin asalto) junto a su punto 5 (100, 2), con la
		// variable 0x1c = 8: sin nada que seguir, |= 0x1000 y su 0x388 (FUN_004712c9: sin enlace 0xf, el paso de giro) gira un rumbo y deja la
		// espera del giro. Diferencial: DUELO_SIN_BLANCO=1 DUELO_CELDA=100,3 DUELO_CELDA_B=97,5 DUELO_DUENOS=5,5 DUELO_GRUPO=925
		// DUELO_TRABAJO=0x36 DUELO_VARS_A=0x1c:8 prueba_duelo.py … 300 12 9
		[ConRecursosFact]
		public void ElSuperTankDelGrupoGiraAlRumboDeSuVariable()
		{
			var p = BoteEnGrupo(179 | 12 << 8).Item1;
			var g = p.EdificiosPorId[925];
			Assert.Equal((0x1000, 0), ((int)g.Banderas & 0x1000, g.Banderas33 & 0x10));   // el escenario: con 0x1000 y sin asalto
			var a = ((IPartidaFabrica)p).CrearUnidad(12, 5, 5, 100 | 3 << 8, 0);
			a.Trabajos.Enlazar(0x12, g);
			a.Trabajos.Fijar(0x1c, 8);
			a.Trabajos.Empujar(0x36);
			p.Tick();
			Assert.Equal((0x36, 1, 7, 0x1000, 0), (a.Trabajos.Actual, a.Movil.Rumbo, a.Movil.EsperaGiro, (int)a.Movil.Banderas & 0x1000, p.FronteraCombate));
		}
	}
}
