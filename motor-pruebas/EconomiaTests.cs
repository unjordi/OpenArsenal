using System.IO;
using OpenArsenal.Motor.Archivos;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Estado de la investigación por campamento (diferencial/prueba_investigacion.py lo barre contra FUN_004576e0 / FUN_0046115e /
	// FUN_0046113d); aquí los valores del exe de casos fijos y que la partida guardada conserva lo investigable.
	public class EconomiaTests
	{
		static string Gam()
		{
			var d = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (d != null && !File.Exists(Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				d = d.Parent;
			Assert.NotNull(d);
			return Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam");
		}

		static Partida Vacia()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			System.Array.Clear(p.Conjunto(false));
			System.Array.Clear(p.Conjunto(true));
			return p;
		}

		// FUN_004576e0(2, 15) sobre conjuntos vacíos (medido en el exe): 15 y su cadena de prerrequisitos 14 → 13 → 0 y 3 = 0xe009, solo en el 2
		[ConRecursosFact]
		public void HacerInvestigableArrastraLosPrerrequisitos()
		{
			var p = Vacia();
			p.HacerInvestigable(2, 15);
			Assert.Equal(new ulong[] { 0, 0, 0xe009, 0, 0, 0, 0, 0 }, p.Conjunto(false));
			Assert.All(p.Conjunto(true), x => Assert.Equal(0UL, x));
		}

		// FUN_0046115e: las 39 investigadas e investigables en el 0 y los demás las suman; FUN_0046113d vacía solo lo investigable
		[ConRecursosFact]
		public void InvestigarTodoYVaciar()
		{
			var p = Vacia();
			p.Conjunto(false)[5] = 1UL << 45;
			p.InvestigarTodo();
			Assert.Equal((1UL << 39) - 1 | 1UL << 45, p.Conjunto(false)[5]);
			Assert.Equal((1UL << 39) - 1, p.Conjunto(true)[7]);
			p.VaciarInvestigacion();
			Assert.All(p.Conjunto(false), x => Assert.Equal(0UL, x));
			Assert.Equal((1UL << 39) - 1, p.Conjunto(true)[0]);
		}

		// FUN_004432ef al cargar: las bolsas de nombres se rearman aunque las bases vengan de una partida anterior que ya sacó nombres
		// (las entregas de la partida 04 hasta el tick 600)
		[ConRecursosFact]
		public void CargarRearmaLasBolsasDeNombres()
		{
			var bases = Path.Combine(Path.GetDirectoryName(Gam()), "..", "datos", "nombres");
			var usadas = BasesNombres.Leer(bases);
			var anterior = new Partida(Escenario.Leer(Gam()), null, usadas);
			for (var t = 0; t < 600; t++)
				anterior.Tick();
			var nuevas = BasesNombres.Leer(bases);
			_ = new Partida(Escenario.Leer(Gam()), null, nuevas);
			_ = new Partida(Escenario.Leer(Gam()), null, usadas);
			Assert.Equal(nuevas.Bolsas(), usadas.Bolsas());
		}

		// FUN_004610cf guarda los dos conjuntos: lo investigable que cambió el editor sobrevive a guardar y cargar
		[ConRecursosFact]
		public void LaPartidaGuardadaConservaLoInvestigable()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			p.VaciarInvestigacion();
			p.HacerInvestigable(6, 30);
			var esperado = p.Conjunto(false).Clone();
			var cargada = PartidaGuardada.DeJson(PartidaGuardada.Desde(p, "partidas/partida04-unjordi.gam").Json()).Cargar(Escenario.Leer(Gam()));
			Assert.NotEqual(new Partida(Escenario.Leer(Gam())).Conjunto(false)[6], p.Conjunto(false)[6]);
			Assert.Equal(esperado, cargada.Conjunto(false));
		}
	}
}
