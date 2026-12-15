using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Los 27 camiones de la partida 04 juntos (choques, empuje, apartarse, ocio), con sus enlaces 8/10, sobre la rejilla de ocupación del
	// archivo (edificios y demás unidades quietos): registro de metal por dueño (el del archivo + lo abonado − lo que cobra la producción, recortado al tope del recuento) tras 1500 ticks igual que el exe
	// (diferencial/prueba_partida_todos.py, tick por tick).
	public class PartidaTests
	{
		[ConRecursosFact]
		public void CamionesDeLaPartidaJuntosComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var p = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")),
				new[] { Camion.RolMina, Camion.RolFundicion });
			Assert.Equal(27, p.Camiones.Count);
			for (var t = 0; t < 1500; t++)
				p.Tick();
			Assert.Equal(new[] { 20000, 20000, 288108, 114838, 20000, 112952, 113920, 113840 }, p.Metal);   // con la producción de los aeródromos, los astilleros y los búnkeres (igual al exe: prueba_partida_todos.py EXE 1500)
		}

		// LA UNIDAD PRODUCIDA (FUN_0040b0e8 → FUN_0041adfe → FUN_0042da50; revisión adentro FUN_004191f2; salida FUN_0040b19e → FUN_0042dc77 →
		// FUN_0042db96): las tres entregas de la partida 04 tras 1500 ticks con el estado que deja el exe (diferencial/prueba_partida_todos.py):
		// id del contador del archivo, celda de entrada del edificio, píxeles tras la salida, vida y combustible de la tabla, nombre sorteado,
		// +0x30 = ocioso, enlace 4 a su edificio y su lugar en la lista de tierra (la cola FUN_004560c6 la sacó al entrar; la salida la agrega); y
		// las que el archivo trae adentro que liberan su edificio y salen (FUN_0040b33c / FUN_0040b3c2).
		[ConRecursosFact]
		public void EntregasDeLaPartidaComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			for (var t = 0; t < 1500; t++)
				p.Tick();
			var u = p.Unidades.Where(x => x.Id >= p.PrimerIdCreado).OrderBy(x => x.Id).Select(x => (x.Id, x.Tipo, x.Movil.Celda, x.Movil.Px, x.Movil.Py, x.Vida, x.Movil.Combustible,
				x.Nombre, (int)x.Movil.Banderas, x.Trabajos.Enlace<Unidades.Edificio>(4)?.Id ?? 0u,
				string.Join(",", Enumerable.Range(0, p.Tierra.Count).Where(i => p.Tierra[i] == x)))).ToArray();
			Assert.Equal(new[]
			{
				(2463u, 11, 0x88f0, 5772, 3276, 160, 2000, 429, (int)Movil.Estado.Ocioso, 1030u, "10"),   // en el ocio (0x47c): +0x33 |= 2
				(2464u, 34, 0x9e65, 2436, 3804, 60, 1000, 127, (int)Movil.Estado.Ocioso, 1519u, "9"),   // el avión que entrega el aeródromo 1519 (0x2e4): sale posado
				(2465u, 10, 0xdd2e, 1116, 5316, 120, 1000, 114, (int)Movil.Estado.Ocioso, 922u, "8"),
				(2466u, 0, 0x92b9, 4452, 3516, 75, 5000, 355, (int)Movil.Estado.Ocioso, 844u, "6"),   // el bulldozer: 0x480 → +0x33 |= 2
				(2467u, 32, 0xc7c2, 4668, 4788, 50, 800, 38, 32896, 0u, ""),   // el avión de un aeródromo de la CPU: enlace 7 a su base (1295), fuera de la lista de tierra
			}, u);
			// de las 49 que el archivo trae adentro, salen las liberadas tras su reparación (tanques y barcos, también el Transport);
			// fuera quedan también los submarinos del archivo, que corren, salvo el 2234, que entró a su edificio
			Assert.Equal(41, p.Adentro.Count);
			Assert.Contains(p.Adentro, x => x.Id == 2234);
			Assert.Equal(new uint[] { 1131, 1190, 1349, 1425, 1487, 1500, 1574, 1588, 1668, 1753, 1786, 1823, 1996, 2007, 2023, 2157, 2193, 2271, 2286, 2412, 2432, 2449 },
				p.Unidades.Where(x => x.Id < p.PrimerIdCreado && !p.Adentro.Contains(x)).Select(x => x.Id).OrderBy(x => x));
		}

		// TIRO DE LA TORRETA SIN BLANCO al final del tick de tierra (0x31c = FUN_004710ff = Logica.ArmaTorreta.Tick): recarga − 1 cada tick; con
		// espera, solo la descuenta; si no, la torreta da un paso hacia el rumbo del casco y espera 2.
		[ConRecursosFact]
		public void TorretaSinBlancoVuelveAlCasco()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var p = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")));
			var u = ((IPartidaFabrica)p).CrearUnidad(10, 3, 3, 0x1010, 10);
			(u.Torreta, u.EsperaTorreta, u.Recarga) = (3, 0, 5);
			p.Tick();
			Assert.Equal((4, 2, 4), (u.Torreta, u.EsperaTorreta, u.Recarga));
			p.Tick();
			Assert.Equal((4, 1, 3), (u.Torreta, u.EsperaTorreta, u.Recarga));
		}

		// TERRITORIO AL CARGAR (FUN_0040a9d0), medido en el exe (diferencial/prueba_territorio.py, 57 escenarios iguales): contadores de los 8
		// dueños y la palabra de una celda del borde superior que el reparto alcanza ENVOLVIENDO el mapa (dueño 5 con vecinos N, S y E).
		[ConRecursosFact]
		public void TerritorioAlCargarComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var p = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")));
			Assert.Equal(new[] { 0, 0, 5981, 3081, 0, 2439, 3162, 3004 }, Enumerable.Range(0, 8).Select(p.Territorio.Cuenta));
			Assert.Equal(0xd05, p.Territorio.Capa(49, 0));
		}

		// DESTRUCCIÓN de un edificio (FUN_0040baae + 0x32c + cola + 0x240), medida en el exe (diferencial/prueba_destruccion.py, 10 tipos ×
		// 150 ticks iguales): la casa 2354 del dueño 7 golpeada antes del tick 5 sale del juego, deja libres sus celdas de ocupación, su
		// territorio se re-inunda (el dueño 7 baja de 3004 a 2974 celdas) y quedan en vuelo sus 20 fragmentos (8 del arma 0x32 y 12 de la 0x33).
		[ConRecursosFact]
		public void CasaDestruidaComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var p = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")),
				new[] { Camion.RolMina, Camion.RolFundicion });
			var casa = p.EdificiosPorId[2354];
			for (var t = 0; t < 5; t++)
				p.Tick();
			var antesP = p.Proyectiles.Select(d => d.Arma).ToList();
			p.GolpearEdificio(2354, 60000);
			p.Tick();
			Assert.False(p.EdificiosPorId.ContainsKey(2354) || p.Edificios.Contains(casa));
			Assert.Equal(2974, p.Territorio.Cuenta(7));
			Assert.DoesNotContain(p.Ocupacion.Todas(), x => x.Objeto == casa.Objeto);
			Assert.Equal(0, p.FronteraCombate);
			Assert.Empty(antesP.Where(a => a is 0x32 or 0x33));   // los misiles del archivo en vuelo no son fragmentos
			Assert.Equal((8, 12), (p.Proyectiles.Count(d => d.Arma == 0x32), p.Proyectiles.Count(d => d.Arma == 0x33)));   // los 20 fragmentos del exe
		}

		// MINA DESTRUIDA (FUN_0040e109 = FUN_0040baae + FUN_0043d369), medida en el exe (prueba_destruccion.py, 150 ticks iguales): la mina 15 en
		// (79, 135) sale del juego, su huella queda en el tile 0xcf y la restauración de la zona recalcula la erosión 0x400 y el construible
		// 0x800 (23 celdas cambian), sin destruir a nadie más.
		[ConRecursosFact]
		public void MinaDestruidaComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var p = new Partida(Escenario.Leer(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")),
				new[] { Camion.RolMina, Camion.RolFundicion });
			var antes = p.Mundo.Celdas.ToArray();
			var edificios = p.Edificios.Count;
			for (var t = 0; t < 5; t++)
				p.Tick();
			p.GolpearEdificio(15, 60000);
			p.Tick();
			Assert.Equal(edificios - 1, p.Edificios.Count);
			Assert.False(p.EdificiosPorId.ContainsKey(15));
			Assert.Equal(23, Enumerable.Range(0, antes.Length).Count(i => antes[i] != p.Mundo.Celdas[i]));
			Assert.Equal((0xcf, 0x4cf, 0xccf, 0x4ce, 0xcc1), (p.Mundo.Celda(79, 135), p.Mundo.Celda(80, 135), p.Mundo.Celda(81, 135),
				p.Mundo.Celda(80, 134), p.Mundo.Celda(81, 139)));
			Assert.Equal(0, p.FronteraCombate);
		}
	}
}
