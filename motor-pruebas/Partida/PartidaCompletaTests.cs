using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Banco «Partida completa» (motor/Partida): recuento, puntuación y campañas del Motor sobre la partida 04 y los escenarios de campaña (herramientas/cierre-pasos.py --banco partida-completa).
	public class PartidaCompletaTests
	{
		static Partida Partida04()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[PartidaCompleta] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}

		// Partida 04 con todos los tipos corriendo y la IA completa (despachador, grupos y radar en el recuento): ningún contador de frontera del Motor
		// sube; si alguno sube, una función del exe llegó a una pieza sin portar.
		// Los 10 escenarios de Solo Game del cierre de la épica (herramientas/solo-todo-escenario.sh, SOLO_CAMPS=1): los campamentos del mapa (el primero es el local),
		// todos los tipos corriendo y la IA completa; a 3000 ticks los contadores de frontera siguen en 0 (los mismos escenarios, igual al exe, los corre el diferencial).
		[Trait("carril", "partida")]
		[ConRecursosTheory]
		[InlineData("a b c")]
		[InlineData("abitibi triangle")]
		[InlineData("frozen isthmus")]
		[InlineData("hell in a basket")]
		[InlineData("katzar fried turkey")]
		[InlineData("manhatan project")]
		[InlineData("raspberry fields")]
		[InlineData("snow ball party")]
		[InlineData("sherazad cup")]
		[InlineData("the 7 colonels")]
		public void UnEscenarioDeSoloGameConTodoEncendidoNoLlegaANingunaFrontera(string mapa)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !Directory.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "mapas")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[PartidaCompleta] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var esc = Escenario.Leer(Path.Combine(v2, "mapas", mapa + ".agf"));
			var camps = esc.Edificios.Where(e => e.Tipo == 10 && e.Dueno < 8).Select(e => e.Dueno).Distinct().OrderBy(d => d).ToList();
			Assert.NotEmpty(camps);
			var corren = esc.Unidades.Where(u => u.Lista == 0 && u.Tipo != 1).Select(u => u.Id).ToList();
			var p = new Partida(esc, new[] { Camion.RolMina, Camion.RolFundicion }, BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), corren)
			{
				DespachoEnRecuento = true,
				GruposEnRecuento = true,
				RadarEnRecuento = true,
			};
			var local = camps[0];
			p.EmpezarSoloGame(camps.Select(c => new JugadorDeSoloGame
			{
				Campamento = c, Elegido = true, Id = c == local ? 1u : 0u, Color = (byte)c, Nacion = (byte)(c % 5), Comandante = (byte)(c + 4), BaseNombres = (byte)c,
				Altruismo = 1, Cautela = 1, Lealtad = 1, Rango = 5, Ideologia = 1, Umbral = 30, Nombre = $"Jug{c}",
			}).ToList(), local, false, false);
			for (var t = 0; t < 3000; t++)
				p.Tick();
			Assert.Equal((0, 0, 0, 0, 0), (p.FronteraCombate, p.FronteraOrdenes, p.FronteraDespacho, p.FronteraGrupo, p.FronteraFase6));
		}

		// El primer escenario de cada campaña (desertfox01, niklozisland01, tektonfortress01: el .asf que nombra su .acf) tal como lo abre New Campaign: el campamento
		// local es el del escenario, todos los tipos corriendo y la IA completa; a 3000 ticks los contadores de frontera siguen en 0.
		[Trait("carril", "partida")]
		[ConRecursosTheory]
		[InlineData("desertfox01")]
		[InlineData("niklozisland01")]
		[InlineData("tektonfortress01")]
		public void ElPrimerEscenarioDeUnaCampanaConTodoEncendidoNoLlegaANingunaFrontera(string escenario)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !Directory.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "mapas")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[PartidaCompleta] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var esc = Escenario.Leer(Path.Combine(v2, "mapas", escenario + ".asf"));
			var corren = esc.Unidades.Where(u => u.Lista == 0 && u.Tipo != 1).Select(u => u.Id).ToList();
			Assert.True(corren.Count > 5, $"escenario montado: {corren.Count} unidades corren");
			var p = new Partida(esc, new[] { Camion.RolMina, Camion.RolFundicion }, BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), corren)
			{
				DespachoEnRecuento = true,
				GruposEnRecuento = true,
				RadarEnRecuento = true,
			};
			for (var t = 0; t < 3000; t++)
				p.Tick();
			Assert.Equal((0, 0, 0, 0, 0), (p.FronteraCombate, p.FronteraOrdenes, p.FronteraDespacho, p.FronteraGrupo, p.FronteraFase6));
		}

		// Una partida generada (Solo Game → Generate Random Game → PLAY GAME): el mapa completo del generador, sus campamentos y su optimización sobre la base «a b c», guardada como
		// escenario y abierta como Solo Game con los campamentos que trae; a 3000 ticks los contadores de frontera siguen en 0.
		[Trait("carril", "partida")]
		[ConRecursosFact]
		public void UnaPartidaGeneradaConTodoEncendidoNoLlegaANingunaFrontera()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !Directory.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "mapas")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[PartidaCompleta] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var bases = BasesNombres.Leer(Path.Combine(v2, "datos", "nombres"));
			var g = new Partida(Escenario.Leer(Path.Combine(v2, "mapas", "a b c.agf")));
			g.GenerarMapaCompleto(true);
			Assert.True(g.GenerarCampamentosDelGenerador(4, 24, new[] { 0xffff, 0xffff, 0xffff, 0xffff, 0xffff, 0xffff, 0xffff, 0xffff }) > 0);
			g.OptimizarCampamentosDelGenerador(24);
			var esc = g.ComoEscenario();
			var camps = esc.Edificios.Where(e => e.Tipo == 10 && e.Dueno < 8).Select(e => e.Dueno).Distinct().OrderBy(d => d).ToList();
			Assert.True(camps.Count >= 2, $"campamentos generados: {camps.Count}");
			var corren = esc.Unidades.Where(u => u.Lista == 0 && u.Tipo != 1).Select(u => u.Id).ToList();
			var p = new Partida(esc, new[] { Camion.RolMina, Camion.RolFundicion }, bases, corren)
			{
				DespachoEnRecuento = true,
				GruposEnRecuento = true,
				RadarEnRecuento = true,
			};
			var local = camps[0];
			p.EmpezarSoloGame(camps.Select(c => new JugadorDeSoloGame
			{
				Campamento = c, Elegido = true, Id = c == local ? 1u : 0u, Color = (byte)c, Nacion = (byte)(c % 5), Comandante = (byte)(c + 4), BaseNombres = (byte)c,
				Altruismo = 1, Cautela = 1, Lealtad = 1, Rango = 5, Ideologia = 1, Umbral = 30, Nombre = $"Jug{c}",
			}).ToList(), local, false, false);
			Assert.True(p.Edificios.Count > 50, $"escenario montado: {p.Edificios.Count} edificios");
			for (var t = 0; t < 3000; t++)
				p.Tick();
			Assert.Equal((0, 0, 0, 0, 0), (p.FronteraCombate, p.FronteraOrdenes, p.FronteraDespacho, p.FronteraGrupo, p.FronteraFase6));
		}

		[ConRecursosFact]
		[Trait("carril", "partida")]
		public void LaPartida04ConTodoEncendidoNoLlegaANingunaFrontera()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[PartidaCompleta] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var esc = Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam"));
			var corren = esc.Unidades.Where(u => u.Lista == 0 && u.Tipo != 1).Select(u => u.Id).ToList();
			var p = new Partida(esc, new[] { Camion.RolMina, Camion.RolFundicion }, BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), corren)
			{
				DespachoEnRecuento = true,
				GruposEnRecuento = true,
				RadarEnRecuento = true,
			};
			Assert.True(corren.Count > 100, $"escenario montado: {corren.Count} unidades corren");
			for (var t = 0; t < 9000; t++)
				p.Tick();
			Assert.Equal((0, 0, 0, 0, 0), (p.FronteraCombate, p.FronteraOrdenes, p.FronteraDespacho, p.FronteraGrupo, p.FronteraFase6));
		}

		[ConRecursosFact]
		public void ElPrimerRecuentoCuentaElPoderComoElExe()
		{
			var p = Partida04();
			for (var t = 0; t < 26; t++)
				p.Tick();
			Assert.Equal(new uint[] { 0x3fe1, 0x3fe1, 0x7e00, 0x7e00, 0x3fe1, 0x7e10, 0x7e10, 0x7e10 }, p.Registro504);
			Assert.Equal(new[] { 0, 0, 6, 1, 0, 2, 1, 2 }, p.Nivel);
			Assert.Equal(new[] { 6, 7, 2, 3, 8, 5, 1, 4 }, p.Puesto);
			Assert.Equal(new[] { 0, 0, 4279, 4201, 0, 2689, 5311, 3061 }, p.Poder);
			Assert.Equal(new[] { 0, 0, 225, 194, 0, 132, 203, 138 }, p.CuentaUnidades);
			Assert.Equal(new[] { 0, 0, 120, 59, 0, 51, 54, 55 }, p.CuentaEdificios);
			Assert.Equal((4, false), (p.ContadorVictoria, p.Fin));
		}

		// el segundo recuento: el poder del dueño 2 pasa a 4278 y la cuenta de la victoria a 3
		[ConRecursosFact]
		public void ElSegundoRecuentoComoElExe()
		{
			var p = Partida04();
			for (var t = 0; t < 52; t++)
				p.Tick();
			Assert.Equal(new[] { 0, 0, 4278, 4201, 0, 2689, 5311, 3061 }, p.Poder);
			Assert.Equal(3, p.ContadorVictoria);
		}

		// AERÓDROMOS (0x1a8 = FUN_0040dd74: producción, terreno de la salida, blancos 0x160 y la var 0x1d de las plazas): la var 0x1d baja 1 por
		// recuento (1372: 38 → 37 → 36; 2304: 41 → 40) y el 2442, cuyo trabajo se aborta y pierde sus variables, la rearma en 0x3c y reparte plazas
		[ConRecursosFact]
		public void LosAerodromosCuentanSusPlazasComoElExe()
		{
			var p = Partida04();
			OpenArsenal.Motor.Unidades.Edificio a1372 = p.EdificiosPorId[1372], a2304 = p.EdificiosPorId[2304], a2442 = p.EdificiosPorId[2442];
			for (var t = 0; t < 26; t++)
				p.Tick();
			Assert.Equal((37, 40, 52), (a1372.Trabajos.Leer(0x1d), a2304.Trabajos.Leer(0x1d), a2442.Trabajos.Leer(0x1d)));
			for (var t = 26; t < 52; t++)
				p.Tick();
			Assert.Equal((36, 60), (a1372.Trabajos.Leer(0x1d), a2442.Trabajos.Leer(0x1d)));
			Assert.Equal(new[] { 0x25 }, a2442.Trabajos.Pila());
		}
	

		static Partida Duelo()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[PartidaCompleta] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var a = ((IPartidaFabrica)p).CrearUnidad(9, 4, 4, 13 | 8 << 8, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(8, 3, 3, 15 | 8 << 8, 0);
			p.Diplomacia[3 * 8 + 4] |= 2;
			p.Diplomacia[4 * 8 + 3] |= 2;
			a.Trabajos.Enlazar(0, b.Movil);
			b.Trabajos.Enlazar(0, a.Movil);
			return p;
		}

		static string Estado(Partida p) => string.Join(" ", p.Puntos) + " " + p.PuntosPendientes + " " +
			string.Join(" ", Enumerable.Range(0, 8).Select(j => j + ":" + string.Join("/", p.EventosPuntos[j].Select(e => $"{e.Cat}.{e.Sub}.{e.Nivel}.{e.Victima}"))));

		[ConRecursosFact]
		public void ElDueloPuntuaComoElExe()
		{
			var p = Duelo();
			string t51 = null;
			for (var t = 0; t < 600; t++)
			{
				p.Tick();
				if (t == 51)
					t51 = Estado(p) + " " + string.Join(",", p.TextosPuntos.Select(x => $"{x.Puntos}/{x.Base}/{x.Nivel}/{x.Flotante}/{(uint)x.Posicion}"));
			}
			// tick 51: el fuego destruye el búnker 2326 (6) del dueño 7: el 2 (local) suma 10 al pendiente con texto flotante en el búnker, el 7
			// pierde 10 (cat 4)
			Assert.Equal("0 0 0 0 0 0 0 -10 10 0: 1: 2:6.6.3.7 3: 4: 5: 6: 7:4.6.3.255 10/10/3/True/305794949", t51);
			// tick 600: el pendiente del local ya pasó a sus puntos; el 4 mató al Medium Tank con su nivel 6 (8 × 30) y el 3 lo pierde
			Assert.Equal("0 0 -80 -30 240 0 10 -10 0 0: 1: 2:6.6.3.7/2.41.3.255/4.6.3.255 3:2.8.3.255 4:5.8.6.3 5: 6:6.6.3.2 7:4.6.3.255", Estado(p));
		}
	

		sealed class Disco : ISistemaArchivos
		{
			public Dictionary<string, byte[]> Archivos = new();
			public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string dir) => dir == "" ? Archivos.Keys.Select(n => (n, 0x20u)) : null;
			public byte[] Leer(string ruta) => Archivos.TryGetValue(ruta, out var d) ? d : null;
		}

		[ConRecursosFact]
		public void UnaCampanaDelAdfSeLeeComoEnElExe()
		{
			var fs = new Disco();
			var acf = Encoding.Latin1.GetBytes("1234567890123456789012\r\nDesert Fox Desert Fox Desert Fox\r\nm001.asf\r\n");
			fs.Archivos["arsenal2.adf"] = Paquetes.Registro("uno.acf", acf, acf.Length);
			fs.Archivos["suelta.acf"] = acf;   // banderas 2: solo lo del .adf
			var c = Campanas.Leer(fs, "arsenal2.adf").Single();
			// la línea de progreso se corta a 19 caracteres (sus dígitos dan la vuelta en int y luego en byte) y lo que sobra es la línea
			// siguiente; igual el nombre a 29: cada texto se desplaza
			Assert.Equal(unchecked((byte)1234567890123456789L), c.Progreso);
			Assert.Equal(("12", "Desert Fox Desert Fox Desert ", "ox"), (c.Nombre, c.Escenario, c.Imagen));
			Assert.Equal(72, Campanas.Numero("7x2"));
		}
	
	}
}
