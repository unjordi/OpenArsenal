using System.Collections.Generic;
using System.Linq;
using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Edificio = OpenArsenal.Motor.Unidades.Edificio;

namespace OpenArsenal.Motor.Tests
{
	// Órdenes del jugador (comandos de FUN_004745c6) a los camiones del dueño 2 de la partida 04, al empezar el tick 5 (diferencial:
	// ORDEN=5,0x26,1470,1370;5,0x26,1457,1365;5,0x28,924,34650 y ORDEN=5,0x11,1470,15;5,0x11,1371,15 prueba_partida_todos.py).
	// Valores medidos en el exe con partida_exe.py:
	// · 0x26 (0x2c0): el 1470, sin enlaces, halla la mina 15 y queda con Work, fundición 1370; el 1457 conserva su mina 15 y cambia a la 1365;
	// · 0x28 (0x298): el 924 queda con Rotate y variable 0x1c = 8 (rumbo a (90, 135)) y gira: rumbo 4 en el tick 20, 5 en el 21, 6 en el 25;
	// · 0x11 (0x2c4) sobre la mina 15: el 1470 halla la fundición 1370 del dueño 2;
	// · posados del dueño 2 que corren (CORREN=1302,1203,1285,2171; ORDEN=5,8,1302,23921;5,8,1203,25730 y ORDEN=5,0x13,1285,1519;5,0x13,2171,1495):
	//   8 (0x290) al 1302 a (113, 93), cerca y de su terreno: rueda (GoDest); al 1203 a (130, 100), lejos: despega (variable 2 = la celda con
	//   los bytes cambiados); 0x13 (0x2fc) al 1285 con el aeródromo 1519 al lado: va a repararse rodando; al 2171 con el 1495 lejos: vuela a
	//   posarse en él (0x1c y el despegue).
	public class OrdenesTests
	{
		static Partida Partida04(System.Action<Partida> orden, uint[] corren = null)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), corren);
			var t = 0;
			p.AlEmpezarTick = () =>
			{
				if (t++ == 5)
					orden(p);
			};
			return p;
		}

		static Camion C(Partida p, uint id) => p.Camiones.Find(c => c.Id == id);
		static uint? Enlace(Camion c, int rol) => (c.Trabajos.Enlace<object>(rol) as Edificio)?.Id;

		[ConRecursosFact]
		public void DescargarYGirarComoElExe()
		{
			var p = Partida04(q =>
			{
				q.OrdenDescargar(C(q, 1470), q.EdificiosPorId[1370]);
				q.OrdenDescargar(C(q, 1457), q.EdificiosPorId[1365]);
				q.OrdenGirar(C(q, 924), 90 | 135 << 8);
			});
			for (var t = 0; t < 5; t++)
				p.Tick();
			Assert.Equal((null, null), (Enlace(C(p, 1470), 8), Enlace(C(p, 1470), 10)));
			p.Tick();
			Assert.Equal((15u, 1370u), (Enlace(C(p, 1470), 8), Enlace(C(p, 1470), 10)));
			Assert.Equal((15u, 1365u), (Enlace(C(p, 1457), 8), Enlace(C(p, 1457), 10)));
			var c924 = C(p, 924);
			Assert.Equal(new[] { 0x46 }, c924.Trabajos.Pila());
			Assert.Equal(8, c924.Trabajos.Leer(0x1c));
			for (var t = 6; t < 21; t++)
				p.Tick();
			Assert.Equal(4, c924.Movil.Rumbo);
			p.Tick();
			Assert.Equal(5, c924.Movil.Rumbo);
			for (var t = 22; t < 26; t++)
				p.Tick();
			Assert.Equal(6, c924.Movil.Rumbo);
			Assert.Equal(0, p.FronteraOrdenes);
		}

		[ConRecursosFact]
		public void OrdenesAlPosadoComoElExe()
		{
			var p = Partida04(q =>
			{
				q.OrdenMover(q.PorId(1302), 113 | 93 << 8);
				q.OrdenMover(q.PorId(1203), 130 | 100 << 8);
				q.OrdenIrA(q.PorId(1285), q.PorId(1519));
				q.OrdenIrA(q.PorId(2171), q.PorId(1495));
			}, new uint[] { 1302, 1203, 1285, 2171 });
			OpenArsenal.Motor.Unidades.Unidad U(uint id) => p.Unidades.Find(x => x.Id == id);
			for (var t = 0; t < 6; t++)
				p.Tick();
			Assert.Equal(new[] { 1 }, U(1302).Trabajos.Pila());
			Assert.Equal(113 | 93 << 8, U(1302).Movil.Destino);
			Assert.Equal(new[] { 1, 0x14, 0x12, 0x13, 0x15, 1 }, U(1203).Trabajos.Pila());
			Assert.Equal(33380, U(1203).Trabajos.Leer(2));
			Assert.Equal(new[] { 1, 0x40, 0x41, 0x44 }, U(1285).Trabajos.Pila());
			Assert.Equal(new[] { 0x14, 0x12, 0x13, 0x15, 0x1c }, U(2171).Trabajos.Pila());
			Assert.Equal(0, p.FronteraOrdenes);
		}

		// Órdenes sobre un objeto (diferencial: CORREN=1135,1067,2428,1285 ORDEN=5,0x12,1470,759;5,0x13,1457,1370;5,0x14,1135,1067;
		// 5,0x24,2428,1370;5,0xe,1285,1519): el camión 1470 va a la refinería 759 (enlace 9); el 1457 a repararse en 1370 (GoDest, IniRepai,
		// GoRepair, AlignRep, enlace 4); el Gas Truck 1135 reabastece al 1067 (FuelAtak, enlace 3); el posado 1285 aterriza volando en 1519.
		[ConRecursosFact]
		public void OrdenesSobreUnObjetoComoElExe()
		{
			var p = Partida04(q =>
			{
				q.OrdenSobre(0x12, q.PorId(1470), q.PorId(759));
				q.OrdenIrA(q.PorId(1457), q.PorId(1370));
				q.OrdenSobre(0x14, q.PorId(1135), q.PorId(1067));
				q.OrdenSobre(0x24, q.PorId(2428), q.PorId(1370));
				q.OrdenSobre(0xe, q.PorId(1285), q.PorId(1519));
			}, new uint[] { 1135, 1067, 2428, 1285 });
			OpenArsenal.Motor.Unidades.Unidad U(uint id) => p.Unidades.Find(x => x.Id == id) ?? C(p, id)?.Cuerpo;
			for (var t = 0; t < 6; t++)
				p.Tick();
			Assert.Same(p.EdificiosPorId[759], U(1470).Trabajos.Enlace<object>(9));
			Assert.Equal(new[] { 1, 0x40, 0x41, 0x44 }, U(1457).Trabajos.Pila());
			Assert.Same(p.EdificiosPorId[1370], U(1457).Trabajos.Enlace<object>(4));
			Assert.Equal(new[] { 0x27 }, U(1135).Trabajos.Pila());
			Assert.Equal(new[] { 1, 0x14, 0x12, 0x13, 0x15, 0x1c }, U(1285).Trabajos.Pila());
			Assert.Equal(0, p.FronteraOrdenes);
		}

		// FUN_00473824 (FUN_0045609a al salir del juego): los búnkeres 2326 y 2076 de la partida 04 se destruyen en los ticks 51 y 363 (como el
		// exe, ver FuegoTests) y la partida lista sus ids ese tick para que la selección del jugador los quite; nadie más sale antes.
		[ConRecursosFact]
		public void LosObjetosQueSalenDelJuegoSeListanParaLaSeleccion()
		{
			var p = Partida04(_ => { }, new uint[] { 1135, 1067, 2428, 1285 });
			var salidas = new List<(int Tick, uint Id)>();
			for (var t = 0; t < 400; t++)
			{
				p.Tick();
				salidas.AddRange(p.SalenDeLaSeleccion.Select(id => (t, id)));
			}

			Assert.Equal((51, 2326u), salidas.First());
			Assert.Contains(salidas, x => x.Id == 2076 && x.Tick == 363);
			Assert.DoesNotContain(salidas, x => x.Id == 1470);   // la que sigue en juego no sale
		}

		// Atacar (7 → 0x2f8; diferencial: CORREN=1144,1604,2386,2243 ORDEN=5,7,1144,1147;5,7,1604,1147;5,7,2386,986;5,7,2243,986): los tanques
		// 1144 y 1604 quedan con Attack (8, enlace 3 = la casa 1147; el trabajo lo despacha el frente de combate); el posado 2386 (alcance 0x32
		// desde su base) despega a atacar el búnker 986; el 2243 (alcance 0x19) lo tiene lejos: aviso 0x368 del jugador local. Se mide justo
		// después de las órdenes (tras 5 ticks), antes de que corra el Attack.
		[ConRecursosFact]
		public void AtacarComoElExe()
		{
			var p = Partida04(_ => { }, new uint[] { 1144, 1604, 2386, 2243 });
			OpenArsenal.Motor.Unidades.Unidad U(uint id) => p.Unidades.Find(x => x.Id == id);
			for (var t = 0; t < 5; t++)
				p.Tick();
			p.AvisosDelTick.Clear();
			foreach (var (u, b) in new (uint, uint)[] { (1144, 1147), (1604, 1147), (2386, 986), (2243, 986) })
				p.OrdenAtacar(p.PorId(u), p.PorId(b));
			foreach (var id in new uint[] { 1144, 1604 })
			{
				Assert.Equal(new[] { 8 }, U(id).Trabajos.Pila());
				Assert.Same(p.EdificiosPorId[1147], U(id).Trabajos.Enlace<object>(3));
			}

			Assert.Equal(new[] { 1, 0x14, 0x12, 0x13, 0x15, 8 }, U(2386).Trabajos.Pila());
			Assert.Equal(new[] { (0x368, 2, 10, 43340, 0) }, p.AvisosDelTick);
			Assert.Empty(U(2243).Trabajos.Pila());
		}

		// Orden de atacar de las defensas y los submarinos (CORREN=2460,1499 ORDEN=5,7,2460,1147;5,7,1499,1147;5,7,1190,2011;5,7,1131,1147;
		// 5,7,2432,2053): las defensas 2460 y 1499 del dueño local (2) no tienen al 1147 a tiro → aviso 0x368 con vida 3 en su celda, sin
		// trabajo ni enlace (FUN_00416b4c); el submarino 1190 sobre el destructor 2011 (del dueño local, con +0x30 & 0x4000: su acuse 0x280
		// da el aviso 0x367, vida 5, en su celda) y el sumergido 2432 sobre el crucero 2053 empujan el
		// Attack con el blanco en el enlace 3; el 1131 contra un edificio no hace nada (FUN_00470194: solo barcos 19–27).
		[ConRecursosFact]
		public void AtacarDefensasYSubmarinosComoElExe()
		{
			var p = Partida04(_ => { }, new uint[] { 2460, 1499 });
			OpenArsenal.Motor.Unidades.Unidad U(uint id) => p.Unidades.Find(x => x.Id == id);
			for (var t = 0; t < 5; t++)
				p.Tick();
			p.AvisosDelTick.Clear();
			var pila1131 = U(1131).Trabajos.Pila();
			foreach (var (u, b) in new (uint, uint)[] { (2460, 1147), (1499, 1147), (1190, 2011), (1131, 1147), (2432, 2053) })
				p.OrdenAtacar(p.PorId(u), p.PorId(b));
			Assert.Equal(new[] { (0x368, 2, 3, 15741, 0), (0x368, 2, 3, 18283, 0), (0x367, 2, 5, 17775, 0) }, p.AvisosDelTick);
			foreach (var id in new uint[] { 2460, 1499 })
			{
				Assert.Empty(U(id).Trabajos.Pila());
				Assert.Null(U(id).Trabajos.Enlace<object>(0));
				Assert.Equal(0, U(id).Movil.Destino);   // la defensa no tiene vehículo: su +0x5e es 0 en el exe
			}
			foreach (var (id, b) in new (uint, uint)[] { (1190, 2011), (2432, 2053) })
			{
				Assert.Equal(new[] { 8 }, U(id).Trabajos.Pila());
				Assert.Same(p.PorId(b), U(id).Trabajos.Enlace<object>(3));
			}
			Assert.Equal(pila1131, U(1131).Trabajos.Pila());
		}

		[ConRecursosFact]
		public void AbordarComoElExe()
		{
			var p = Partida04(q =>
			{
				q.OrdenAbordar(q.PorId(1479), q.PorId(2162));
				q.OrdenAbordar(q.PorId(701), q.PorId(2162));
			}, new uint[] { 2162, 1479, 701 });
			OpenArsenal.Motor.Unidades.Unidad U(uint id) => p.Unidades.Find(x => x.Id == id);
			for (var t = 0; t < 6; t++)
				p.Tick();
			Assert.Equal(new[] { 0x1c, 0x1e, 0x24, 0x1d }, U(2162).Trabajos.Pila());
			Assert.Equal((25240, 0x20000000), (U(2162).Trabajos.Leer(1), (int)U(2162).Movil.Banderas & 0x20000000));
			Assert.Equal(new[] { 0x1c, 0x1e, 0x1d }, U(1479).Trabajos.Pila());
			Assert.Equal(new[] { 0x1c, 0x1e, 0x1d }, U(701).Trabajos.Pila());
			Assert.Same(p.PorId(2162), U(1479).Trabajos.Enlace<object>(7));
			Assert.Equal(0, p.FronteraOrdenes);
		}

		[ConRecursosFact]
		public void ExplotarComoElExe()
		{
			var p = Partida04(q => q.OrdenExplotar(C(q, 1470), q.EdificiosPorId[15]));
			for (var t = 0; t < 6; t++)
				p.Tick();
			Assert.Equal((15u, 1370u), (Enlace(C(p, 1470), 8), Enlace(C(p, 1470), 10)));
		}

		// La vista manda la orden de grupo con el objeto bajo el ratón, que para un edificio del archivo es su Quieto (Partida.Objetos): el
		// paquete del exe lleva el id del objeto y el comando 0x11 enlaza la mina igual que con el edificio. Valores del exe (ExplotarComoElExe).
		[ConRecursosFact]
		public void ExplotarConElQuietoDeLaMinaComoElExe()
		{
			var p = Partida04(q =>
			{
				Assert.IsType<Quieto>(q.Objetos[15]);
				q.OrdenDeGrupo(0x11, 0, q.Objetos[15], new object[] { C(q, 1470) });
			});
			for (var t = 0; t < 6; t++)
				p.Tick();
			Assert.Equal((15u, 1370u), (Enlace(C(p, 1470), 8), Enlace(C(p, 1470), 10)));
		}

		// El tanquero 2340 (dueño 2) mandado a la plataforma 27 con su Quieto, como la manda la vista: enlaza la plataforma y la refinería 2339
		// igual que con el Edificio y arma el viaje (cargar 0x2a, GoGoal, descargar 0x2c, trabajar 0x29); con el Quieto sin resolver aborta.
		[ConRecursosFact]
		public void ElTanqueroConElQuietoDeLaPlataformaArmaElViajeComoConElEdificio()
		{
			Partida Con(System.Func<Partida, object> plataforma) =>
				Partida04(q => q.OrdenDeGrupo(0x11, 0, plataforma(q), new[] { q.PorId(2340) }), new uint[] { 2340 });
			var conQuieto = Con(q => { Assert.IsType<Quieto>(q.Objetos[27]); return q.Objetos[27]; });
			var conEdificio = Con(q => q.EdificiosPorId[27]);
			for (var t = 0; t < 8; t++)
			{
				conQuieto.Tick();
				conEdificio.Tick();
			}

			OpenArsenal.Motor.Unidades.Unidad T(Partida p) => p.Unidades.Find(x => x.Id == 2340);
			Assert.Same(conQuieto.EdificiosPorId[27], T(conQuieto).Trabajos.Enlace<object>(8));
			Assert.Same(conQuieto.EdificiosPorId[2339], T(conQuieto).Trabajos.Enlace<object>(10));
			Assert.Equal(new[] { 1, 0x2a, 0x1a, 0x2c, 0x29 }, T(conQuieto).Trabajos.Pila());
			Assert.Equal(T(conEdificio).Trabajos.Pila(), T(conQuieto).Trabajos.Pila());
			Assert.Equal(T(conEdificio).Movil.Celda, T(conQuieto).Movil.Celda);
		}

		static Edificio GrupoDe(Partida p, uint id)
		{
			var b = p.EdificiosPorId[id];
			return p.Edificios.FirstOrDefault(e => e.Tipo == 14 && e.X == b.X && e.Y == b.Y && e.Dueno == b.Dueno);
		}

		// Punto de reunión (comando de red 0x26 → 0x30c = FUN_0040b937; diferencial ORDEN=5,0x30c,2434,14454;5,0x30c,2161,38500): el
		// jugador fija la reunión de su fábrica 2434, que no tenía grupo, en (118, 56): nace un grupo con el enlace 4 a la fábrica y la ruta
		// de tierra (jeep, paso 6) desde su entrada hasta esa celda. Valores del exe.
		[ConRecursosFact]
		public void LaReunionDeUnaFabricaSinGrupoCreaSuGrupoConLaRuta()
		{
			var antes = Partida04(_ => { });
			var p = Partida04(q => q.OrdenReunion(q.EdificiosPorId[2434], 118 | 56 << 8));
			for (var t = 0; t < 6; t++)
			{
				antes.Tick();
				p.Tick();
			}

			Assert.Null(GrupoDe(antes, 2434));
			var g = GrupoDe(p, 2434);
			Assert.Same(p.EdificiosPorId[2434], g.Trabajos.Enlace<object>(4));
			Assert.Equal((13683, 14454, 14454), ((int)g.Puntos[4], (int)g.Puntos[5], (int)g.Puntos[6]));
			Assert.Equal(new[] { 13683, 14454 }, g.Ruta.Select(c => (int)c));
		}

		// El astillero 2161, que ya tiene el grupo 2224 con la ruta de 7 nodos hacia 42653, recibe la reunión en (100, 150): el mismo grupo
		// rehace la ruta, naval (locomoción 0x13, paso 9), hasta la celda nueva. Valores del exe.
		[ConRecursosFact]
		public void LaReunionDelAstilleroRehaceLaRutaNavalDeSuGrupo()
		{
			var antes = Partida04(_ => { });
			var p = Partida04(q => q.OrdenReunion(q.EdificiosPorId[2161], 100 | 150 << 8));
			for (var t = 0; t < 6; t++)
			{
				antes.Tick();
				p.Tick();
			}

			var g0 = GrupoDe(antes, 2161);
			Assert.Equal((2224u, 7, 42653), (g0.Id, g0.Ruta.Count, (int)g0.Puntos[6]));
			var g = GrupoDe(p, 2161);
			Assert.Equal(2224u, g.Id);
			Assert.Equal(new[] { 40811, 38761, 38500 }, g.Ruta.Select(c => (int)c));
			Assert.Equal((38500, 38500), ((int)g.Puntos[5], (int)g.Puntos[6]));
		}

	}
}
