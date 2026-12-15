using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using EdificioVivo = OpenArsenal.Motor.Unidades.Edificio;

namespace OpenArsenal.Motor.Tests
{
	// Trazas del exe (Truck enlazado a una mina y una fundición en el bucle de objetos, diferencial/camion_exe.py); el
	// diferencial completo es diferencial/prueba_camion.py (30 casos × 4000 ticks iguales, con combustible agotado).
	public class TruckCamionTests
	{
		static Mundo MarketGarden()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var f = Path.Combine(d.FullName, "recursos", "V2", "mapas", "market garden.agf");
				if (File.Exists(f))
					return new Mundo(Escenario.Leer(f));
			}

			Assert.Fail("falta recursos/V2/mapas/market garden.agf (submódulo privado)");
			return null;
		}

		static (Camion C, System.Func<int> Metal) Nuevo(int mx, int my, int fx, int fy, int combustible)
		{
			var metal = 0;
			var c = new Camion(MarketGarden(), new Ocupacion(), 82, 83, 0, combustible) { Abonar = (_, k) => metal += k };
			c.Explotar(new EdificioVivo(12, mx, my), new EdificioVivo(2, fx, fy));
			return (c, () => metal);
		}

		static (int, int, int, int, int, int, int, int, int, int) Estado(Camion c, int metal) =>
			(c.Movil.Celda & 0xff, c.Movil.Celda >> 8, c.Movil.Px, c.Movil.Py, c.Movil.Rumbo, c.Movil.Combustible,
			 (int)c.Movil.Banderas & 0x73412f, c.Trabajos.Actual, c.BaseSprite, metal);

		static void Comprobar(Camion c, System.Func<int> metal, (int T, (int, int, int, int, int, int, int, int, int, int) E)[] traza)
		{
			var k = 0;
			for (var t = 0; t <= traza[^1].T; t++)
			{
				c.Tick();
				if (traza[k].T == t)
					Assert.Equal(traza[k++].E, Estado(c, metal()));
			}
		}

		[ConRecursosFact]
		public void CicloComoElExe()
		{
			var (c, metal) = Nuevo(75, 80, 86, 84, 2000);
			// (tick, (x, y, px, py, rumbo/cuadro, combustible, banderas, trabajo, base de sprite, metal))
			Comprobar(c, metal, new[]
			{
				(0, (82, 83, 1980, 2004, 0, 2000, 0, 5, 0x498, 0)),          // Work armó la vuelta: GoGoal a la mina
				(80, (77, 82, 1860, 1980, 0, 1940, 0x20, 0x1a, 0x4a8, 0)),   // cargado en la mina, GoBack a la fundición
				(311, (88, 86, 2124, 2076, 8, 1808, 0x20020, 0x2d, 0x4a8, 0)), // Supply: gira a rumbo 10
				(320, (88, 86, 2124, 2076, 0, 1808, 8, 0x29, 0x4b8, 0)),     // empieza la descarga
				(332, (88, 86, 2124, 2076, 4, 1808, 8, 0x29, 0x4b8, 1000)),  // cuadro 3: abona 1000 de metal
				(344, (88, 86, 2124, 2076, 10, 1808, 0, 5, 0x498, 1000)),    // fin de la descarga y vuelta siguiente
				(1308, (88, 86, 2124, 2076, 4, 1280, 8, 0x29, 0x4b8, 3000)),
			});
		}

		[ConRecursosFact]
		public void EntradaInalcanzableAbortaYSueltaLosEnlaces()
		{
			var (c, metal) = Nuevo(74, 78, 84, 84, 2000);
			Comprobar(c, metal, new[] { (98, (77, 79, 1860, 1908, 2, 1928, 0, 0, 0x498, 0)) });
			Assert.Null(c.Mina);
			Assert.Null(c.Fundicion);
		}

		[ConRecursosFact]
		public void SinCombustibleQuedaInmovil()
		{
			var (c, metal) = Nuevo(75, 80, 86, 84, 100);
			Comprobar(c, metal, new[]
			{
				(178, (81, 83, 1956, 2004, 8, 0, 0x104020, 0x1, 0x4a8, 0)),
				(179, (81, 83, 1956, 2004, 8, 0, 0x104120, 0x1, 0x4a8, 0)),
			});
			for (var t = 0; t < 500; t++)
				c.Tick();
			Assert.Equal((81, 83, 1956, 2004, 0x104120), (c.Movil.Celda & 0xff, c.Movil.Celda >> 8, c.Movil.Px, c.Movil.Py,
				(int)c.Movil.Banderas & 0x73412f));
		}

		// Partida guardada: el camión 2 de la partida 04 sale a media marcha con GoDest · Exploit · GoBack · Supply · Work y la entrada de su
		// fundición en la variable 4 (traza del exe sembrado campo por campo, diferencial/prueba_partida.py: 26/26 iguales).
		[ConRecursosFact]
		public void CamionDeLaPartidaSigueComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var esc = Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam"));
			var edificios = new System.Collections.Generic.Dictionary<uint, Archivos.Edificio>();
			foreach (var b in esc.Edificios)
				edificios.TryAdd(b.Id, b);
			var u = System.Linq.Enumerable.ElementAt(System.Linq.Enumerable.Where(esc.Unidades, x => x.Tipo == 1), 2);
			u.Enlaces.RemoveAll(x => x.Rol != Camion.RolMina && x.Rol != Camion.RolFundicion);
			var metal = 0;
			var c = Camion.Restaurar(new Mundo(esc), new Ocupacion(), u,
				id => edificios.TryGetValue(id, out var b) ? new EdificioVivo(b.Tipo, b.X, b.Y) : null);
			c.Abonar = (_, k) => metal += k;
			Comprobar(c, () => metal, new[]
			{
				(0, (85, 140, 2052, 3372, 0, 1316, 0x110000, 1, 0x498, 0)),
				(78, (81, 137, 1956, 3300, 4, 1256, 0x20, 0x1a, 0x4a8, 0)),
				(206, (85, 140, 2052, 3372, 4, 1184, 8, 0x29, 0x4b8, 1000)),
				(938, (85, 140, 2052, 3372, 4, 788, 8, 0x29, 0x4b8, 4000)),
			});
		}
	}
}
