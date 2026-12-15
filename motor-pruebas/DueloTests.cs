using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// Duelo medido en el exe (diferencial/prueba_duelo.py: 1500 ticks iguales): sobre la partida 04, un Tank (9) del dueño 4 en (13, 8) y un
	// Medium Tank (8) del dueño 3 en (15, 8), creados con FUN_0041adfe, en guerra y cada uno con el otro en el enlace 0. En el ocio
	// (0x398 → 0x47c) cada uno halla al otro (0x48c → 0x484) y lo DEFIENDE (0x488: GoBack + Defend, var 0x18 = 6, ancla = su celda); en el
	// tick 150 el Medium Tank, bajo el umbral de reparación y sin fábrica al alcance, vuelve a su base (0x490 = FUN_0042e923).
	public class DueloTests
	{
		internal static (Partida, Unidad, Unidad) Duelo(int tipoA = 9, int tipoB = 8, int celdaA = 13 | 8 << 8, int duenoA = 4, int duenoB = 3) =>
			PartidasDeUnidades.Duelo(tipoA, tipoB, celdaA, duenoA, duenoB);

		[ConRecursosFact]
		public void AlTickCienSeDefiendenComoElExe()
		{
			var (p, a, b) = Duelo();
			for (var t = 0; t < 100; t++)
				p.Tick();
			Assert.Equal((63, 8, 5, 2, 102, 0, 17), (a.Vida, a.Torreta, a.Recarga, a.Xp.NivelOf, a.Xp.XpOf, a.Xp.NivelDef, a.Xp.XpDef));
			Assert.Equal((40, 21, 0, 5, 0, 20), (b.Vida, b.Recarga, b.Xp.NivelOf, b.Xp.XpOf, b.Xp.NivelDef, b.Xp.XpDef));
			foreach (var (u, otro, celda) in new[] { (a, b, 13 | 8 << 8), (b, a, 15 | 8 << 8) })
			{
				Assert.Equal(new[] { 0xa, 0x1a }, u.Trabajos.Pila());
				Assert.Equal(new[] { (4, celda << 8 & 0xff00 | celda >> 8), (0x18, 6) }, u.Trabajos.Variables());
				Assert.Same(otro.Movil, u.Trabajos.Enlace<object>(3));
				Assert.Equal(Movil.Estado.Ocioso, u.Movil.Banderas);
			}

			Assert.Equal(0, p.FronteraCombate);
		}

		// en el tick 150 el Medium Tank, bajo el umbral de reparación y sin fábrica al alcance, VUELVE A LA BASE (0x490 = FUN_0042e923): sin
		// grupo ni edificio, al punto de base de tierra de su campamento (CiudadPos del dueño 3 = (237, 156)) por la ruta larga, con GoDest;
		// antes del tick 600 el Tank lo alcanza y lo destruye
		[ConRecursosFact]
		public void ElMediumTankVuelveALaBaseEnElTick150()
		{
			var (p, a, b) = Duelo();
			for (var t = 0; t < 146; t++)
				p.Tick();
			Assert.Equal((59, 39, 107, 21), (a.Vida, a.Recarga, a.Xp.XpOf, a.Xp.XpDef));
			Assert.Equal((22, 5, 6, 1, 38), (b.Vida, b.Recarga, b.Xp.XpOf, b.Xp.NivelDef, b.Xp.XpDef));
			for (var t = 146; t < 150; t++)
				p.Tick();
			Assert.Equal(new[] { 1 }, b.Trabajos.Pila());
			Assert.Equal(237 | 156 << 8, b.Movil.Destino);
			for (var t = 150; t < 600; t++)
				p.Tick();
			Assert.DoesNotContain(b, p.Unidades);
			Assert.Equal(0, p.FronteraCombate);
		}

		// JEEP (4) junto a una DCA (prueba_duelo.py 1500 4 5: iguales): su ocio (0x480 → 0x44c = FUN_0042f453) cuenta la var 0x1d desde 500
		// y, con combustible en el campamento, sale a PATRULLAR (trabajo 0x34 = FUN_00473263) hacia un punto del círculo de radio 8 (ángulo
		// al azar en la var 0x13); con el azar que también gastan los submarinos del archivo, a los 600 ticks sigue patrullando.
		[ConRecursosFact]
		public void ElJeepPatrullaComoElExe()
		{
			var (p, a, b) = Duelo(4, 5);
			for (var t = 0; t < 501; t++)
				p.Tick();
			Assert.Equal(new[] { 0x34 }, a.Trabajos.Pila());   // tick 500: la var 0x1d llegó a 0
			p.Tick();
			Assert.Equal(new[] { (0x13, 132) }, a.Trabajos.Variables());   // tick 502: primer punto del círculo
			for (var t = 502; t < 600; t++)
				p.Tick();
			Assert.Empty(a.Trabajos.Pila());   // tick 600: avistó a la DCA (enlace 5) y la patrulla terminó
			Assert.Same(b.Movil, a.Trabajos.Enlace<object>(5));
			Assert.Equal(14 | 14 << 8, a.Movil.Celda);
			Assert.Equal(0, p.FronteraCombate);
		}

		// BULLDOZER en marcha (prueba_duelo.py con DUELO_IR=25,8 … 0 9: 600 ticks iguales, terreno incluido): el 0x31c = FUN_0040f88d
		// rasura cada celda que pisa (FUN_004329fc); sin orden, el ocio 0x480 lo deja ocioso (+0x33 |= 2).
		[ConRecursosFact]
		public void ElBulldozerRasuraLoQuePisa()
		{
			var (p, a, _) = Duelo(0, 9);
			a.Movil.Destino = 25 | 8 << 8;
			a.Trabajos.Empujar(1);
			for (var t = 0; t < 600; t++)
				p.Tick();
			Assert.Equal((1659979477u, 24 | 7 << 8, (int)Movil.Estado.Ocioso), (Suma(p), a.Movil.Celda, (int)a.Movil.Banderas));   // llegó, ocioso
			Assert.Equal(0, p.FronteraCombate);
		}

		// NAPALM (prueba_duelo.py con DUELO_EN=204,189 DUELO_PROYECTIL=41,120,0 … 9 8: 600 ticks iguales): el duelo en el bosque de (204, 189)
		// y un proyectil del arma 0x29 del Tank hacia el Medium Tank + 120 px. Cada paso del vuelo (vslot 0x30 = FUN_00444e51) quema su punto:
		// golpea al de la celda (al lanzador y al blanco), rasura las semillas y enciende fuegos en la banda 4; el paso siguiente espera 2.
		// Valores leídos del exe en el tick 29.
		[ConRecursosFact]
		public void ElNapalmQuemaComoElExe()
		{
			var (p, a, b) = Duelo(9, 8, 204 | 189 << 8);
			p.Lanzar(a, 0x29, a.Movil.Px, a.Movil.Py, b.Movil.Px + 120, b.Movil.Py);
			for (var t = 0; t < 30; t++)
				p.Tick();
			Assert.Equal((68, 35), (a.Vida, b.Vida));
			Assert.Equal(872228363u, Suma(p));
			var n = Assert.Single(p.Proyectiles, d => d.Arma == 0x29);
			Assert.Equal((4968, 4548, 108), (n.P.X, n.P.Y, n.P.Restante));
			Assert.Equal(0, p.FronteraCombate);
		}

		// Armas de SERVICIO (prueba_duelo.py con DUELO_PROYECTIL=arma,0,0,combustible y DUELO_BANDERAS_A=0x4000: 300 ticks iguales): el
		// impacto (FUN_0044546c) no hace daño de área; 0x2d llama al 0x170 del atacante (FUN_00401f71, vacía) y 0x2e–0x31 a su 0x2d0
		// (FUN_0041943c): quita +0x30 &amp; 0x4000 y le suma el u16 +8 del arma al combustible, topado en la capacidad. Valores leídos del exe.
		[ConRecursosTheory]
		[InlineData(0x2e, 0, 0x4000, 8, 200, 0x2000100)]     // Water 200, impacto en el tick 7: de 0 a 200 y sin la bandera (aún inmóvil, 0x100)
		[InlineData(0x31, 100, 0, 36, 1000, 0x2000000)]      // Oil 1000: 100 + 1000 pasa de la capacidad del Tank (1000) → 1000
		[InlineData(0x2d, 100, 0, 36, 100, 0x2000000)]       // Cost: el 0x170 no hace nada
		public void LasArmasDeServicioRecarganAlAtacanteComoElExe(int arma, int combustible, int banderas, int ticks, int esperado, int banderasEsperadas)
		{
			var (p, a, b) = Duelo();
			a.Movil.Combustible = combustible;
			a.Movil.Banderas |= (Movil.Estado)banderas;
			p.Lanzar(a, arma, a.Movil.Px, a.Movil.Py, b.Movil.Px, b.Movil.Py);
			for (var t = 0; t < ticks; t++)
				p.Tick();
			Assert.Equal((esperado, banderasEsperadas), (a.Movil.Combustible, (int)a.Movil.Banderas));
			Assert.Equal(0, p.FronteraCombate);
		}

		static uint Suma(Partida p)
		{
			uint s = 0, i = 0;
			foreach (var x in p.Mundo.Celdas)
				s += ++i * (uint)x;
			return s;
		}

		// MUERTE (0x244 = FUN_0042c17d(1) → FUN_00418b98 → cola DAT_004d3568 → 0x240 en FUN_004560c6) medida contra un camión
		// (prueba_duelo.py con CONTRA_CAMION=585: 900 ticks iguales): un Tank del dueño 0 junto al camión 585 (del dueño 5) con él en el
		// enlace 0. Del archivo mueren la 597 en el tick 368 y la 797 en el 748; al final el Tank tiene 80 de vida y el camión 50.
		[ConRecursosFact]
		public void ContraElCamionMuerenComoEnElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var cam = p.Camiones.Find(c => c.Id == 585);
			var a = ((IPartidaFabrica)p).CrearUnidad(9, 0, 0, 78 | 248 << 8, 0);
			p.Diplomacia[0 * 8 + 5] |= 2;
			p.Diplomacia[5 * 8 + 0] |= 2;
			a.Trabajos.Enlazar(0, cam.Movil);
			bool Vive(uint id) => p.Tierra.Any(o => o is Quieto q && q.Id == id);
			for (var t = 0; t < 900; t++)
			{
				p.Tick();
				Assert.Equal(t + 1 < 367, Vive(597));
				Assert.Equal(t + 1 < 748, Vive(797));
			}

			Assert.Equal((80, 50), (a.Vida, cam.Cuerpo.Vida));
			Assert.Equal(0, p.FronteraCombate);
		}

		// REPOSTAR EN LA REFINERÍA (prueba_duelo.py con DUELO_EN=216,250 DUELO_REFINERIA=806,300 … 4 4: 600 ticks iguales): un jeep del dueño 4
		// en (216, 250) con 300 de combustible va a la refinería 806 (FUN_0042dfd7: GoDest a su entrada (214, 249) y trabajo 0x28). Tras 28 ticks
		// llega; 0x28 (0x444 = FUN_0042e069) cobra 500 de combustible al campamento y lanza el arma 0x30 desde la refinería cada 11 ticks
		// (recarga 10); cada impacto le carga 500 (0x2d0 = FUN_0041943c), el tercero lo deja en el tanque lleno (1000) y, ya lleno, saca el
		// trabajo. Medido en el exe: combustible 284 → 784 → 1000 y el campamento 20000 → 19500 → 19000 → 18500.
		[ConRecursosFact]
		public void ElJeepRepostaEnLaRefineriaComoElExe()
		{
			var (p, a, _) = Duelo(4, 4, 216 | 250 << 8);
			var refineria = p.EdificiosPorId[806];
			a.Movil.Combustible = 300;
			a.IrARefineria(a, refineria);
			for (var t = 0; t < 30; t++)
				p.Tick();
			Assert.Equal((214 | 249 << 8, 284, 0x28, 10, 19500u), (a.Movil.Celda, a.Movil.Combustible, a.Trabajos.Actual, (int)a.Recarga, (uint)p.Combustible[4]));
			Assert.Equal(2, p.Proyectiles.Count);   // el suyo y el torpedo del submarino 2432 del archivo
			for (var t = 30; t < 41; t++)
				p.Tick();
			Assert.Equal((784, 19000u), (a.Movil.Combustible, (uint)p.Combustible[4]));
			for (var t = 41; t < 63; t++)
				p.Tick();
			Assert.Equal((1000, 0, 18500u), (a.Movil.Combustible, a.Trabajos.Actual, (uint)p.Combustible[4]));
			Assert.Same(refineria, a.Trabajos.Enlace<OpenArsenal.Motor.Unidades.Edificio>(9));
			Assert.Equal(5, p.Proyectiles.Count);   // ninguno de la refinería: los 5 fragmentos del búnker 2326 que el fuego destruyó en el tick 51
			Assert.DoesNotContain(p.Proyectiles, d => d.Arma == 0x30);
			Assert.Equal(0, p.FronteraCombate);
		}
	}
}
