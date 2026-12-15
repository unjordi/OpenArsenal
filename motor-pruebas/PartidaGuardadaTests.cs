using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Partida guardada propia (JSON): guardar en el tick N, cargar y seguir M ticks = correr N + M de corrido; y guardar lo cargado da el
	// mismo JSON (también con unidades producidas, su id siguiente, el azar y las bolsas de nombres).
	public class PartidaGuardadaTests
	{
		static string Gam()
		{
			var d = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (d != null && !File.Exists(Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				d = d.Parent;
			Assert.NotNull(d);
			return Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam");
		}

		static Logica.Unidades.Nombres Nombres() => BasesNombres.Leer(Path.Combine(Path.GetDirectoryName(Gam()), "..", "datos", "nombres"));

		static string Estado(Partida p) => string.Join("|", p.Camiones.Select(c =>
			string.Join(",", c.Movil.Exportar()) + ";" + string.Join(",", c.Movil.Puntos) + ";" + c.BaseSprite + ";" + string.Join(",", c.Trabajos.Pila())
			+ ";" + string.Join(",", c.Trabajos.Variables()))) + "|" + string.Join(",", p.Metal) + "|" +
			string.Join(",", p.EfectosGlobales.Select(e => System.Convert.ToHexString(e.Escribir()))) + "|" +
			string.Join(",", p.Edificios.SelectMany(e => e.Partes).Select(e => System.Convert.ToHexString(e.Escribir()))) + "|" +
			string.Join(",", p.Edificios.Select(e => $"{string.Join("/", e.Trabajos.Pila())};{string.Join("/", e.Trabajos.Variables())};" +
				$"{e.Encargo};{e.Cantidad};{e.Banderas};{e.Palabra20};{e.Palabra22};{e.Frontera}")) + "|" + string.Join(",", p.Finanzas.Concat(p.Combustible)) + "|" +
			string.Join(",", p.Unidades.Select(u => $"{u.Id}:{u.Tipo}:{string.Join("/", u.Movil.Exportar())}:{u.Vida}:{u.Sprite}:{u.Nombre}:" +
				$"{u.Torreta}:{u.Xp.NivelDef}/{u.Xp.XpDef}/{u.Xp.NivelOf}/{u.Xp.XpOf}:{string.Join("/", u.Trabajos.Pila())}:{string.Join("/", u.Trabajos.Variables())}:" +
				string.Join("/", u.Trabajos.Enlaces().Select(e => e.Rol + "=" + (e.Objeto as Unidades.Edificio)?.Id)))) +
			$"|{string.Join(",", p.Tierra.Select(o => o is Unidad u ? u.Id : 0))}|{string.Join(",", p.Adentro.Select(u => u.Id))}|{p.SiguienteId}|" +
			string.Join(",", p.Azar.Estado());

		[ConRecursosTheory]
		[InlineData(20)]    // con efectos vivos
		[InlineData(600)]   // con dos unidades producidas adentro y otra entrega por venir (t701)
		[InlineData(635)]   // con una saliendo de su edificio (t623–647)
		[InlineData(700)]
		public void GuardarCargarYSeguirEsComoCorrerDeCorrido(int guardarEn)
		{
			var roles = new[] { Camion.RolMina, Camion.RolFundicion };
			var corrida = new Partida(Escenario.Leer(Gam()), roles, Nombres());
			var partida = new Partida(Escenario.Leer(Gam()), roles, Nombres());
			for (var t = 0; t < guardarEn; t++)
			{
				corrida.Tick();
				partida.Tick();
			}

			var json = PartidaGuardada.Desde(partida, "partidas/partida04-unjordi.gam").Json();
			var cargada = PartidaGuardada.DeJson(json).Cargar(Escenario.Leer(Gam()), Nombres());
			Assert.Equal(json, PartidaGuardada.Desde(cargada, "partidas/partida04-unjordi.gam").Json());
			Assert.Equal(guardarEn, cargada.Ticks);
			for (var t = 0; t < 1300; t++)
			{
				corrida.Tick();
				cargada.Tick();
				Assert.Equal(Estado(corrida), Estado(cargada));
			}
		}

		// el Truck producido por la fábrica 2434 (encargo 1; sale hacia t700) es un camión creado: se guarda y se carga como tal
		[ConRecursosTheory]
		[InlineData(690)]
		[InlineData(800)]
		public void GuardarConUnCamionProducidoEsComoCorrerDeCorrido(int guardarEn)
		{
			var roles = new[] { Camion.RolMina, Camion.RolFundicion };
			var corrida = new Partida(Escenario.Leer(Gam()), roles, Nombres());
			var partida = new Partida(Escenario.Leer(Gam()), roles, Nombres());
			corrida.EdificiosPorId[2434].Encargo = partida.EdificiosPorId[2434].Encargo = 1;
			for (var t = 0; t < guardarEn; t++)
			{
				corrida.Tick();
				partida.Tick();
			}

			var json = PartidaGuardada.Desde(partida, "partidas/partida04-unjordi.gam").Json();
			var cargada = PartidaGuardada.DeJson(json).Cargar(Escenario.Leer(Gam()), Nombres());
			Assert.Equal(json, PartidaGuardada.Desde(cargada, "partidas/partida04-unjordi.gam").Json());
			for (var t = 0; t < 300; t++)
			{
				corrida.Tick();
				cargada.Tick();
				Assert.Equal(Estado(corrida), Estado(cargada));
			}

			Assert.Single(cargada.Tierra.OfType<Camion>(), c => c.Id == 2466);
		}

		// EN COMBATE: el duelo de DueloTests (Tank 9 contra Medium Tank 8) y la casa 2354 destruida antes del tick 5; guardar con fragmentos y
		// proyectiles en vuelo, con el edificio ya fuera, con el cráter y el territorio re-inundado, y antes y después de la muerte del Tank
		// (t392); cargar y seguir da la MISMA partida guardada que correr de corrido.
		[ConRecursosTheory]
		[InlineData(8)]
		[InlineData(148)]
		[InlineData(300)]
		public void GuardarEnCombateEsComoCorrerDeCorrido(int guardarEn)
		{
			Partida Nueva()
			{
				var p = new Partida(Escenario.Leer(Gam()), new[] { Camion.RolMina, Camion.RolFundicion }, Nombres());
				var a = ((IPartidaFabrica)p).CrearUnidad(9, 4, 4, 13 | 8 << 8, 0);   // el duelo de DueloTests
				var b = ((IPartidaFabrica)p).CrearUnidad(8, 3, 3, 15 | 8 << 8, 0);
				p.Diplomacia[3 * 8 + 4] |= 2;
				p.Diplomacia[4 * 8 + 3] |= 2;
				a.Trabajos.Enlazar(0, b.Movil);
				b.Trabajos.Enlazar(0, a.Movil);
				return p;
			}

			var corrida = Nueva();
			var partida = Nueva();
			for (var t = 0; t < guardarEn; t++)
			{
				if (t == 5)
				{
					corrida.GolpearEdificio(2354, 60000);
					partida.GolpearEdificio(2354, 60000);
				}
				corrida.Tick();
				partida.Tick();
			}

			var json = PartidaGuardada.Desde(partida, "partidas/partida04-unjordi.gam").Json();
			var cargada = PartidaGuardada.DeJson(json).Cargar(Escenario.Leer(Gam()), Nombres());
			Assert.Equal(json, PartidaGuardada.Desde(cargada, "partidas/partida04-unjordi.gam").Json());
			for (var t = guardarEn; t < 600; t++)   // el Medium Tank vuelve a la base en el tick 150 y muere antes del 600 (DueloTests)
			{
				corrida.Tick();
				cargada.Tick();
			}

			Assert.Equal(PartidaGuardada.Desde(corrida, "x").Json(), PartidaGuardada.Desde(cargada, "x").Json());
			Assert.Equal(0, cargada.FronteraCombate);
		}
	}
}
