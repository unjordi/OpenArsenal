using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Archivos;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Las partidas de los bancos de unidad: la partida 04 del jugador (recursos/V2) tal como la lee el exe, con o sin unidades del archivo
	/// corriendo, y el duelo de dos unidades enemigas en un claro. Quien las usa lleva [ConRecursosFact]: sin el submódulo se omite.</summary>
	public static class PartidasDeUnidades
	{
		static string V2()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !Directory.Exists(Path.Combine(raiz.FullName, "recursos", "V2")))
				raiz = raiz.Parent;
			return Path.Combine(raiz!.FullName, "recursos", "V2");
		}

		/// <summary>La partida 04 con las unidades del archivo en los trabajos que trae.</summary>
		public static Partida Partida() => PartidaQueCorre(System.Array.Empty<uint>());

		/// <summary>La partida 04 con esas unidades de tierra del archivo corriendo (CORREN de la sonda y del arnés).</summary>
		public static Partida PartidaQueCorre(uint[] corren)
		{
			var v2 = V2();
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), corren.Length == 0 ? null : corren);
		}

		/// <summary>La partida del duelo de prueba_duelo.py … 0 0: dos bulldozers enemigos (dueños 4 y 3, en guerra, cada uno con el otro en el
		/// enlace 0) en el claro de la partida 04 (celdas 2061 y 2063), antes del avión o la unidad que el caso añada.</summary>
		public static Partida PartidaDelDuelo(params uint[] corren)
		{
			var p = corren.Length == 0 ? Partida() : PartidaQueCorre(corren);
			p.ConPlantas = true;
			var ua = ((IPartidaFabrica)p).CrearUnidad(0, 4, 4, 2061, 0);
			var ub = ((IPartidaFabrica)p).CrearUnidad(0, 3, 3, 2063, 0);
			p.Diplomacia[4 * 8 + 3] |= 2;
			p.Diplomacia[3 * 8 + 4] |= 2;
			ua.Trabajos.Enlazar(0, ub.Movil);
			ub.Trabajos.Enlazar(0, ua.Movil);
			return p;
		}

		/// <summary>El duelo de prueba_duelo.py: la unidad A (tipo, dueño) y la B dos celdas a su derecha, en guerra mutua y cada una con la otra
		/// en el enlace 0, sobre la partida 04.</summary>
		public static (Partida, Unidad, Unidad) Duelo(int tipoA = 9, int tipoB = 8, int celdaA = 13 | 8 << 8, int duenoA = 4, int duenoB = 3)
		{
			var p = Partida();
			var a = ((IPartidaFabrica)p).CrearUnidad(tipoA, duenoA, duenoA, celdaA, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(tipoB, duenoB, duenoB, celdaA + 2, 0);
			p.Diplomacia[duenoB * 8 + duenoA] |= 2;
			p.Diplomacia[duenoA * 8 + duenoB] |= 2;
			a.Trabajos.Enlazar(0, b.Movil);
			b.Trabajos.Enlazar(0, a.Movil);
			return (p, a, b);
		}

		sealed record CasoAire(int tick, string[] aviones);

		/// <summary>El avión de un caso del exe (motor-pruebas/datos/aire-&lt;banco&gt;.json, que vuelca <c>VOLCAR=… VOLCAR_TICKS=… diferencial/prueba_partida_todos.py</c>):
		/// el Fighter estacionado 1787 de la partida 04 sembrado como ese tipo, corriendo, con la orden de atacar la fábrica 1021 en el tick 5; en cada tick
		/// capturado la fila de los aviones en vuelo del Motor (<see cref="Avion.Fila"/>) es la del exe, y el Motor no llega a ninguna frontera.</summary>
		public static void AvionComoElExe(string banco, int tipo, uint id = 1787, uint blanco = 1021, int tickOrden = 5)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "motor-pruebas", "datos", $"aire-{banco}.json")))
				raiz = raiz.Parent;
			var casos = JsonSerializer.Deserialize<CasoAire[]>(File.ReadAllText(Path.Combine(raiz!.FullName, "motor-pruebas", "datos", $"aire-{banco}.json")));
			var v2 = V2();
			var esc = Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam"));
			esc.Unidades.First(x => x.Id == id).Tipo = tipo;
			var p = new Partida(esc, new[] { Camion.RolMina, Camion.RolFundicion }, BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), new[] { id });
			var n = 0;
			p.AlEmpezarTick = () =>
			{
				if (n++ == tickOrden)
					p.OrdenAtacar(p.PorId(id), p.PorId(blanco));
			};
			var hechos = 0;
			foreach (var c in casos)
			{
				for (; hechos <= c.tick; hechos++)
					p.Tick();
				var motor = string.Join(",", p.Vuelo.OfType<Avion>().Where(a => !a.DeCaida).OrderBy(a => a.Id).Select(a => a.Fila()));
				Assert.True(string.Join(",", c.aviones) == motor, $"tick {c.tick}\n exe   {string.Join(",", c.aviones)}\n motor {motor}");
			}

			Assert.Equal(0, p.FronteraCombate);
		}
	}
}
