using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using Xunit;
using Xunit.Abstractions;

namespace OpenArsenal.Motor.Tests
{
	public class DemolerTests
	{
		readonly ITestOutputHelper o;
		public DemolerTests(ITestOutputHelper o) => this.o = o;

		static string V2()
		{
			var d = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (d != null && !Directory.Exists(Path.Combine(d.FullName, "recursos", "V2", "mapas")))
				d = d.Parent;
			return d == null ? null : Path.Combine(d.FullName, "recursos", "V2");
		}

		/// <summary>La orden «Destroy it!» sobre cada edificio del jugador local lo saca del juego.</summary>
		[Fact]
		public void DemolerUnEdificioPropioLoElimina()
		{
			var v2 = V2();
			if (v2 == null)
				return;
			var malos = 0;
			var tipos = new System.Collections.Generic.HashSet<int>();
			foreach (var id in new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam"))).Edificios.Where(b => (b.Dueno == 2 || b.Dueno == 7) && b.Tipo <= 12).Select(b => b.Id).ToList())
			{
				var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")));
				var e = p.EdificiosPorId[id];
				if (!tipos.Add(e.Tipo * 100 + e.Dueno))
					continue;
				var sonidos = 0;
				p.OrdenDestruirOcupante(e.Objeto);
				for (var t = 0; t < 120; t++)
					p.Tick();
				var sigue = p.Edificios.Contains(e);
				o.WriteLine($"tipo {e.Tipo} id {id} en {e.X},{e.Y} dueño {e.Dueno}: {(sigue ? "SIGUE" : "eliminado")} (frontera combate {p.FronteraCombate})");
				if (sigue)
					malos++;
			}
			Assert.Equal(0, malos);
		}

		/// <summary>«Destroy it!» sobre el arma montada de un búnker: su esquina (la celda que el ratón resuelve a un objeto) vuelve a ser del
		/// búnker, que así se puede volver a elegir.</summary>
		[Fact]
		public void DemolerLaBateriaDevuelveElBunker()
		{
			var v2 = V2();
			if (v2 == null)
				return;
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")));
			var bunkers = p.Edificios.Where(b => b.Tipo == 6 && p.Ocupacion.En(b.X | b.Y << 8) is { } o && o != ((object)b.Objeto ?? b)).ToList();
			Assert.NotEmpty(bunkers);
			foreach (var b in bunkers)
				p.OrdenDestruirOcupante((Unidades.IOcupante)p.Ocupacion.En(b.X | b.Y << 8));
			for (var t = 0; t < 3; t++)
				p.Tick();
			var malos = bunkers.Count(b => p.Ocupacion.En(b.X | b.Y << 8) != ((object)b.Objeto ?? b));
			o.WriteLine($"{bunkers.Count} búnkeres con arma montada, {malos} sin su esquina");
			Assert.Equal(0, malos);
		}
	}
}
