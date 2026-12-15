using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edificio = OpenArsenal.Motor.Unidades.Edificio;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Banco «IA del campamento»: fases 0–8 del consejero, grupos, radar y diplomacia de la CPU sobre la partida 04 del jugador (necesita recursos/V2; sin él se omiten). Oráculos: prueba_partida_todos.py, prueba_diplo_hecho.py, prueba_duelo.py, prueba_avisos.py y prueba_validar_campamento.py (`herramientas/cierre-pasos.py --banco modulo-motor/ia-del-campamento`).
	public class IaDelCampamentoTests
	{
		[ConRecursosFact]
		public void ElTemporizadorDeLaIncursionComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var camps = p.Edificios.Where(e => e.Tipo == 13).OrderBy(e => e.Dueno).ToList();
			foreach (var c in camps)
				c.Trabajos.Borrar(0x1f);
			foreach (var c in camps)
				p.Fase6(c.Dueno);
			Assert.Equal(new[] { (2, -1), (3, 257), (5, 768), (6, 417), (7, 666) },
				camps.Select(c => (c.Dueno, c.Trabajos.TryLeer(0x1f, out var v) ? v : -1)));
			Assert.Equal(0, p.FronteraFase6);
			// la incursión (FUN_00423973 + FUN_00423701) de los grupos de aeródromo, por id: (enlace 0, enlace 3), medidos en el exe
			Assert.Equal(new (uint, uint, uint)[] { (939, 1890, 2442), (1120, 0, 2429), (1161, 0, 2434), (1201, 0, 951), (1212, 0, 1428),
					(1230, 0, 1202), (1237, 0, 2442), (1240, 0, 1372), (1277, 0, 1495), (1298, 0, 2161) },
				p.Edificios.Where(e => e.Tipo == 14 && (e.Encargo & 0xff) == 4).OrderBy(e => e.Id)
					.Select(e => (e.Id, IdDe(e.Trabajos.Enlace<object>(0)), IdDe(e.Trabajos.Enlace<object>(3)))).ToArray());
		}

		// FUN_00423e47 desde la fase 6 del dueño 3 (rama del ataque: el campamento trae su 0x1f y tiene enemigos): reparte en ronda sus grupos
		// terrestres/navales 1058, 1032, 896, 879, 790 (todos traen la marca +0x30 & 0x80000000 del archivo; 896 tiene enlace 3). Valores del exe
		// con llamadas seguidas: la primera solo borra las marcas; luego elige 1058, 1032, 879 (896 se marca y se salta) y 790.
		[ConRecursosFact]
		public void ElRepartoDeGruposDeAtaqueComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var grupos = new uint[] { 1058, 1032, 896, 879, 790 }.Select(id => p.EdificiosPorId[id]).ToList();
			int[] Marcas() => grupos.Select(g => (int)(g.Banderas >> 31)).ToArray();
			var esperado = new[] { new[] { 0, 0, 0, 0, 0 }, new[] { 1, 0, 0, 0, 0 }, new[] { 1, 1, 0, 0, 0 }, new[] { 1, 1, 1, 1, 0 }, new[] { 1, 1, 1, 1, 1 } };
			for (var k = 0; k < 5; k++)
			{
				p.Fase6(3);
				Assert.Equal(esperado[k], Marcas());
				Assert.Equal(0, p.FronteraFase6);   // el ataque de grupos (FUN_00427cd6 / FUN_0042803c) ya no es frontera
			}
		}

		[ConRecursosFact]
		public void ElAtaqueTerrestreComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var grupos = new uint[] { 1032, 879, 790 }.Select(id => p.EdificiosPorId[id]).ToList();
			// por grupo: enlace 3, enlace 0x13, variable 0x15, punto +0x84, +0x30 — tras cada llamada de FUN_00423f06 del dueño 3 en el exe
			(uint, uint, int, int, uint)[][] esperado =
			{
				new[] { (0u, 1058u, 2, 612, 0x34001000u), (0u, 1058u, 2, 612, 0x34001000u), (0u, 0u, 7, 39911, 0u) },
				new[] { (0u, 1058u, 2, 612, 0x34001000u), (0u, 1058u, 2, 612, 0x34001000u), (0u, 0u, 7, 39911, 0u) },
				new[] { (1876u, 1058u, 2, 4952, 0xa0001000u), (0u, 1058u, 2, 612, 0x34001000u), (0u, 0u, 7, 39911, 0u) },
				new[] { (1876u, 1058u, 2, 4952, 0xa0001000u), (1822u, 1058u, 2, 8538, 0xa0001000u), (0u, 0u, 7, 39911, 0u) },
				new[] { (1876u, 1058u, 2, 4952, 0xa0001000u), (1822u, 1058u, 2, 8538, 0xa0001000u), (0u, 0u, 7, 39911, 0x80000000u) },
			};
			for (var k = 0; k < 5; k++)
			{
				p.Fase6(3);
				Assert.Equal(esperado[k], grupos.Select(g => (g.Trabajos.Enlace<Unidades.Edificio>(3)?.Id ?? 0, g.Trabajos.Enlace<Unidades.Edificio>(0x13)?.Id ?? 0,
					g.Trabajos.TryLeer(0x15, out var v) ? v : -1, (int)g.Puntos[6], g.Banderas)).ToArray());
			}
		}

		[ConRecursosFact]
		public void ElGrupoDeTierraSeUneAUnTransporteComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			// el grupo naval 896 pasa a llevar tropa (+0x30 |= 0x20000000), igual en el exe: en la 5.ª llamada el 790 (tierra, sin blanco) lo toma
			var (g790, g896) = (p.EdificiosPorId[790], p.EdificiosPorId[896]);
			g896.Banderas |= 0x20000000;
			for (var k = 0; k < 5; k++)
				p.Fase6(3);
			Assert.Equal(896u, g790.Trabajos.Enlace<Unidades.Edificio>(0x13)?.Id);
			Assert.Equal(790u, g896.Trabajos.Enlace<Unidades.Edificio>(0x15)?.Id);
			Assert.Null(g896.Trabajos.Enlace<object>(0x16));
			Assert.Equal(new ushort[] { 39911, 39140, 35819, 35819, 35819, 35819, 35819 }, g790.Puntos);
			Assert.Equal(0xa0001000u, g790.Banderas);
			Assert.Equal(0xb4001000u, g896.Banderas);
		}

		[ConRecursosFact]
		public void ElAtaqueNavalConTropaComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			// el naval 919 del dueño 5 lleva tropa (+0x30 & 0x28000000); con su punto 3 en una celda que no es muelle (39911, igual en el exe), la
			// 2.ª llamada lo elige (FUN_0042803c): punto 4 = el frente de muelle del 3 (la misma celda) y ningún blanco a menos de 0x20
			var g = p.EdificiosPorId[919];
			g.Puntos[3] = 39911;
			p.Fase6(5);
			p.Fase6(5);
			Assert.Equal(new ushort[] { 68, 1095, 63320, 39911, 39911, 356, 356 }, g.Puntos);
			Assert.Equal(0xbc801000u, g.Banderas);
			Assert.Null(g.Trabajos.Enlace<object>(3));
			Assert.Equal(0, p.FronteraFase6);
		}

		[ConRecursosFact]
		public void ElDespachadorDeLaIaComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var camp = p.Edificios.Single(e => e.Tipo == 13 && e.Dueno == 3);
			// FUN_00426757 del campamento 3, 10 veces seguidas en el exe: (ronda +0x48, variable 0x1f); la 0x1d no la trae
			var esperado = new[] { (4, 172), (5, 171), (6, 170), (7, 169), (8, 168), (0, 167), (1, 166), (2, 165), (3, 164), (4, 163) };
			Assert.Equal(3, camp.Encargo);
			foreach (var (ronda, v1f) in esperado)
			{
				p.DespacharIA(3);
				Assert.Equal((ronda, v1f, false), (camp.Encargo, camp.Trabajos.TryLeer(0x1f, out var v) ? v : -1, camp.Trabajos.TryLeer(0x1d, out _)));
			}

			Assert.Equal(0, p.FronteraDespacho);   // las rondas 0–8 están portadas
		}

		[ConRecursosFact]
		public void LaEvaluacionDeFuerzaComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			// FUN_004232ba de cada campamento (0–7) una vez en el exe: el bit «listo» (+0x30 & 0x10000000) de los grupos que evalúa
			for (var d = 0; d < 8; d++)
				p.EvaluarFuerza(d);
			Assert.Equal(new (uint, uint)[] { (730, 0), (748, 1), (796, 1), (817, 1), (849, 1), (852, 1), (879, 1), (896, 1), (919, 1), (925, 1),
					(1008, 1), (1032, 1), (1058, 1) },
				new uint[] { 730, 748, 796, 817, 849, 852, 879, 896, 919, 925, 1008, 1032, 1058 }.Select(id => (id, p.EdificiosPorId[id].Banderas >> 28 & 1)).ToArray());
		}

		[ConRecursosFact]
		public void ElReabastecimientoComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			// FUN_00424d00 de los campamentos 2 y 3 en el exe: el 2 (jugador local) avisa 0xf9 y 0x360; el 3 manda al Gas Truck 2323 (del
			// archivo, no corre) a reabastecer a 1857: FuelAtak 0x27 con enlace 3, +0x30 en 0 y la palabra 0x200 en el necesitado
			p.Reabastecimiento(2);
			Assert.Equal(new[] { (249, 2, 60, 43932, 0), (864, 2, 80, 41333, 0) }, p.AvisosDelTick.ToArray());
			p.AvisosDelTick.Clear();
			p.Reabastecimiento(3);
			Assert.Empty(p.AvisosDelTick);
			var r = p.Cuerpo(2323);
			Assert.Equal(0x27, r.Trabajos.Pila().First());
			Assert.Equal(1857u, IdDe(r.Trabajos.Enlace<object>(3)));
			Assert.Equal(0x200, p.Cuerpo(1857).Movil.Palabras.Anterior & 0x200);
		}

		// La 0x9c de las defensas 39–43 es 0 (medido con tabla-vslots: nunca les falta combustible) y la de las demás unidades FUN_00419369.
		// Con todas las defensas del dueño 3 sin combustible, su Gas Truck 2323 sigue yendo a 1857 como en el exe; con 1857 lleno, no va a
		// ninguna defensa.
		[ConRecursosFact]
		public void LasDefensasNoPidenCombustible()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var defensas = p.Tierra.OfType<Quieto>().Where(q => q.EsUnidad && q.Dueno == 3 && q.Tipo is >= 39 and <= 43).ToList();
			Assert.NotEmpty(defensas);
			foreach (var q in defensas)
				q.Combustible = 0;
			p.Reabastecimiento(3);
			Assert.Equal(1857u, IdDe(p.Cuerpo(2323).Trabajos.Enlace<object>(3)));

			var q2 = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			foreach (var q in q2.Tierra.OfType<Quieto>().Where(q => q.EsUnidad && q.Dueno == 3 && q.Tipo is >= 39 and <= 43))
				q.Combustible = 0;
			q2.Cuerpo(1857).Movil.Combustible = 5000;
			q2.Reabastecimiento(3);
			Assert.Null(q2.Cuerpo(2323).Trabajos.Enlace<object>(3));
		}

		static uint IdDe(object o) => o switch { OpenArsenal.Motor.Unidades.Edificio b => b.Id, Quieto q => q.Id, Movil m => m.IdObjeto, Camion c => c.Id, _ => 0u };
	

		static Partida Cargar()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}

		[ConRecursosFact]
		public void ElJugadorLocalRecibeElAvisoDeRefineriaComoEnElExe()
		{
			var p = Cargar();
			p.FaseLogistica(2);
			Assert.Equal(new[] { (864, 2, 60, 46203, 0) }, p.AvisosDelTick.ToArray());
			p.AvisosDelTick.Clear();
			p.FaseLogistica(3);
			Assert.Empty(p.AvisosDelTick);
		}

		[ConRecursosFact]
		public void LosCamionesLibresVuelvenASuFundicionComoEnElExe()
		{
			var p = Cargar();
			var c785 = p.Camiones.Find(c => c.Id == 785);
			var c831 = p.Camiones.Find(c => c.Id == 831);
			c785.Abortar();
			c831.Abortar();
			p.AlEmpezarTick = () =>
			{
				for (var d = 0; d < 8; d++)
					if (p.Avistados.ContainsKey(d))
						p.DespacharIA(d);
			};
			p.Tick();
			Assert.Contains(0x29, c785.Trabajos.Pila());   // la unidad corre tras el despachador: Work ya empujó su paso encima
			Assert.Equal(784u, c785.Trabajos.Enlace<Edificio>(10).Id);
			Assert.Equal(16u, c785.Trabajos.Enlace<Edificio>(8).Id);
			for (var t = 1; t < 8; t++)
				p.Tick();
			Assert.Null(c831.Trabajos.Enlace<Edificio>(10));
			p.Tick();
			Assert.Contains(0x29, c831.Trabajos.Pila());
			Assert.Equal(830u, c831.Trabajos.Enlace<Edificio>(10).Id);
			Assert.Equal(1u, c831.Trabajos.Enlace<Edificio>(8).Id);
		}
	

		static Partida PartidaCuatro()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}

		static void Correr(Partida p, int ticks)
		{
			for (var t = 0; t < ticks; t++)
			{
				for (var d = 0; d < 8; d++)
					if (p.Avistados.ContainsKey(d))
						p.DespacharIA(d);
				p.Tick();
			}
		}

		[ConRecursosFact]
		public void ElBulldozerDeLaCpuRecibeLaObraComoEnElExe()
		{
			var p = PartidaCuatro();
			var b = p.Cuerpo(2438);
			Assert.NotNull(b);
			Correr(p, 53);
			Assert.False(b.Trabajos.TryLeer(0xb, out _));   // hasta el tick 52, sin obra
			var finanzas = p.Finanzas[7];
			for (var d = 0; d < 8; d++)   // los despachos del tick 53
				if (p.Avistados.ContainsKey(d))
					p.DespacharIA(d);
			Assert.Equal(6, b.Trabajos.Leer(0xb));
			Assert.Equal(165 | 194 << 8, GroundObj.Intercambiar(b.Trabajos.Leer(1)));
			Assert.Equal(0xe, b.Trabajos.Actual);
			Assert.Equal(finanzas - Datos.Edificios.Costo[6], p.Finanzas[7]);
		}

		// FASE2_HQ=178,2 del diferencial: el HQ 178 (campamento original 7) en manos del 2, en guerra con el 7. En el exe la fase 2 del 7 manda
		// a retomarlo a un bulldozer libre por llamada: en el tick 8 el 1200 (del archivo); en el 758 el 2469, recién salido de la fábrica 844,
		// que tras su TskAbort (FUN_00455d68 da de alta 4, 0x12 y 7 al frente) queda con los enlaces 7 = 844, 0x12 = el grupo 751 (la fase 0 lo
		// repartió ahí) y 4 = el HQ, en ese orden.
		[ConRecursosFact]
		public void ElBulldozerDeLaCpuRetomaSuHqComoEnElExe()
		{
			var p = PartidaCuatro();
			var hq = p.EdificiosPorId[178];
			hq.Dueno = 2;
			hq.Objeto.Dueno = 2;
			var b = p.Cuerpo(1200);
			Correr(p, 8);
			Assert.NotSame(hq, b.Trabajos.Enlace<object>(4));   // hasta el tick 7, su enlace 4 es su fábrica
			for (var d = 0; d < 8; d++)   // los despachos del tick 8
				if (p.Avistados.ContainsKey(d))
					p.DespacharIA(d);
			Assert.Same(hq, b.Trabajos.Enlace<object>(4));
			Assert.Equal(new[] { 1, 0x3f, 0x3c, 0x3e, 0x3d }, b.Trabajos.Pila());
			Assert.Equal(hq.Entrada(p.Mundo), b.Movil.Destino);
			p.Tick();
			Correr(p, 758 - 9);
			for (var d = 0; d < 8; d++)   // los despachos del tick 758
				if (p.Avistados.ContainsKey(d))
					p.DespacharIA(d);
			var u = p.Cuerpo(2469);
			Assert.Equal(new[] { 1, 0x3f, 0x3c, 0x3e, 0x3d }, u.Trabajos.Pila());
			Assert.Equal(new[] { (7, 844u), (0x12, 751u), (4, 178u) }, u.Trabajos.Enlaces().Select(e => (e.Rol, e.Objeto is Unidades.Edificio ed ? ed.Id : 0u)).ToArray());
		}
	

		static Partida Partida04(int? pobre)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			if (pobre is int d)
				(p.Finanzas[d], p.Metal[d], p.Combustible[d]) = (3000, 3000, 3000);
			p.AlEmpezarTick = () =>
			{
				for (var j = 0; j < 8; j++)
					if (p.Avistados.ContainsKey(j))
						p.DespacharIA(j);
			};
			return p;
		}

		[ConRecursosFact]
		public void LaFase1EligeLaProduccionComoElExe()
		{
			var p = Partida04(null);
			for (var t = 0; t < 6; t++)
				p.Tick();
			Assert.Equal(0xff, p.EdificiosPorId[2462].Encargo);
			p.Tick();
			Assert.Equal(15, p.EdificiosPorId[2462].Encargo);
			Assert.Equal((11, 36), (p.EdificiosPorId[1030].Encargo, p.EdificiosPorId[1209].Encargo));
		}

		[ConRecursosFact]
		public void LaFase1CancelaConPocosRecursosComoElExe()
		{
			var p = Partida04(3);
			for (var t = 0; t < 6; t++)
				p.Tick();
			Assert.Equal((11, 36), (p.EdificiosPorId[1030].Encargo, p.EdificiosPorId[1209].Encargo));
			p.Tick();
			Assert.Equal((0xff, 0xff, 0xff), (p.EdificiosPorId[1030].Encargo, p.EdificiosPorId[1209].Encargo, p.EdificiosPorId[2462].Encargo));
			for (var t = 7; t < 129; t++)
				p.Tick();
			Assert.DoesNotContain(p.AvisosDelTick, x => x.Id == 0xfe);
			p.Tick();
			Assert.Contains((0xfe, 6, 0x28, 0xffff, 0), p.AvisosDelTick);   // la revisión adentro de la 1425 sin finanzas (0x11c de FUN_004191f2)
		}
	

		[ConRecursosFact]
		public void LaFase5AvisaYAsignaBomberosComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			p.AlEmpezarTick = () =>
			{
				for (var d = 0; d < 8; d++)
					if (p.Avistados.ContainsKey(d))
						p.DespacharIA(d);
			};
			p.Tick();
			Assert.DoesNotContain(p.AvisosDelTick, x => x.Id == 0x361);
			p.Tick();
			Assert.Contains((0x361, 2, 0x28, 17021, 0), p.AvisosDelTick);
			Assert.DoesNotContain(p.Unidades, u => u.Id == 2428);   // del archivo, no corre: la orden queda en su cuerpo
			for (var t = 2; t < 55; t++)
				p.Tick();
			Assert.Equal(Trabajos.NoJob, p.Cuerpo(2428).Trabajos.Actual);
			p.Tick();
			var fe = p.Cuerpo(2428);
			Assert.Equal(new[] { Unidad.TrabajoApagar }, fe.Trabajos.Pila());
			Assert.Same(p.EdificiosPorId[953], fe.Trabajos.Enlace<object>(3));
		}

		// La 0x68 de los edificios (en agua) vale 1 en el astillero, la refinería y la plataforma (3, 5, 11; medido en el exe): un astillero del
		// jugador local que arde sin bombero libre da 0x362 (vida 0x3c) con el registro & 0x2000, y no el 0x361 de tierra aunque el registro traiga
		// también 0x800; una casa en las mismas condiciones da el 0x361 (vida 0x28). La fase 5 sola (ronda 5 del despachador), sin tick.
		[ConRecursosTheory]
		[InlineData(3, 0x362, 0x3c, 0x361)]
		[InlineData(0, 0x361, 0x28, 0x362)]
		public void ElAvisoDeIncendioDistingueLosEdificiosEnAgua(int tipo, int aviso, int vida, int otro)
		{
			var p = CargarFaseIncendios();
			var e = p.Edificios.Find(x => x.Tipo == tipo && x.Dueno == 2);
			e.Vida = 1;
			e.Banderas |= 0x800000;   // +0x32 & 0x80: arde
			p.Registro504[2] = 0x2800;
			foreach (var q in p.Objetos.Values)   // sin bomberos libres (+0x30 & 0x4000): el incendio queda sin atender
				if (q is Quieto { EsUnidad: true, Dueno: 2, Tipo: 3 or 0x14 } b)
					b.BanderasObjeto |= 0x4000;
			p.Edificios.Find(x => x.Tipo == 13 && x.Dueno == 2).Encargo = 4;   // la siguiente ronda es la 5
			p.DespacharIA(2);
			Assert.Contains((aviso, 2, vida, e.Centro(p.Mundo), 0), p.AvisosDelTick);
			Assert.DoesNotContain(p.AvisosDelTick, x => x.Id == otro && x.Lugar == e.Centro(p.Mundo));
		}

		static Partida CargarFaseIncendios()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}
	

		// Un grupo de la CPU con la espera (variable 8) vencida elige de líder al miembro más fuerte disponible y le suma +0x31 & 0x20 sin
		// tocar sus otras banderas; uno con la espera corriendo solo la baja y conserva su líder.
		[ConRecursosFact]
		public void ElGrupoEligeLiderAlVencerSuEsperaYSiNoSoloLaCuenta()
		{
			var p = CargarTickGrupo(true);
			for (var t = 0; t <= 25; t++)
				p.Tick();
			foreach (var (grupo, lider, banderas) in new[] { (939u, 2222u, 0x200a000), (1298u, 2450u, 0x2002000) })
			{
				var g = Grupo(p, grupo);
				Assert.Equal(10, g.Trabajos.Leer(8));
				Assert.Equal(lider, Id(g.Trabajos.Enlace<object>(0x11)));
				Assert.Equal(banderas, Banderas(p.PorId(lider)));
			}

			var hq = Grupo(p, 708);
			Assert.Equal(7, hq.Trabajos.Leer(8));
			Assert.Equal(1707u, Id(hq.Trabajos.Enlace<object>(0x11)));
		}

		// El astillero 1008 avanza su punto 5 por la ruta +0x88 hasta el nodo 18048 y, sin fuerza propia suficiente, en el recuento del
		// tick 363 vuelve al anterior (16009).
		[ConRecursosFact]
		public void ElGrupoAvanzaPorSuRutaYRetrocedeSinFuerza()
		{
			var p = CargarTickGrupo(true);
			for (var t = 0; t <= 363; t++)
			{
				p.Tick();
				if (t == 362)
					Assert.Equal(18048, Grupo(p, 1008).Puntos[5]);
			}

			Assert.Equal(16009, Grupo(p, 1008).Puntos[5]);
		}

		// Con un aliado fijo a 5 de lo que le queda de ruta, el astillero 896 avanza al nodo siguiente de su ruta (tick 441); sin el montaje
		// su punto 5 no se mueve.
		[ConRecursosFact]
		public void ElGrupoAvanzaAlNodoSiguienteConUnAliadoFijoEnSuRuta()
		{
			var p = Montaje();
			var antes = 0;
			for (var t = 0; t <= 441; t++)
			{
				p.Tick();
				if (t == 440)
					antes = Grupo(p, 896).Puntos[5];
			}

			var g = Grupo(p, 896);
			var k = g.Ruta.IndexOf((ushort)antes);
			Assert.True(k >= 0 && k + 1 < g.Ruta.Count);
			Assert.Equal(g.Ruta[k + 1], g.Puntos[5]);
			var q = CargarTickGrupo(true);
			for (var t = 0; t <= 441; t++)
				q.Tick();
			Assert.Equal(21107, Grupo(q, 896).Puntos[5]);
		}

		// Con la ruta acabando en su punto 5 y la espera 0x1d cumplida, el astillero 919 suelta a los miembros sin sobrante en el cupo
		// (FUN_00426ef0: 7 → 5 en el tick 103); sin el montaje conserva los 7.
		[ConRecursosFact]
		public void ElGrupoSueltaSobrantesAlCumplirSuEspera()
		{
			var p = Montaje();
			for (var t = 0; t <= 103; t++)
			{
				p.Tick();
				if (t == 102)
					Assert.Equal(7, p.Grupos[919].Count);
			}

			Assert.Equal(5, p.Grupos[919].Count);
			var q = CargarTickGrupo(true);
			for (var t = 0; t <= 103; t++)
				q.Tick();
			Assert.Equal(7, q.Grupos[919].Count);
		}

		// La fábrica 1032 con una ruta que cruza terreno que el bulldozer pasa y la tierra no (FUN_0045c2b2) marca +0x33 |= 2 en el tick
		// 389; sin el montaje, no.
		[ConRecursosFact]
		public void LaFabricaMarcaObraSoloSiSuRutaLaPide()
		{
			var p = Montaje();
			for (var t = 0; t <= 389; t++)
			{
				p.Tick();
				if (t == 388)
					Assert.Equal(0u, Grupo(p, 1032).Banderas & 0x02000000);
			}

			Assert.NotEqual(0u, Grupo(p, 1032).Banderas & 0x02000000);
			var q = CargarTickGrupo(true);
			for (var t = 0; t <= 389; t++)
				q.Tick();
			Assert.Equal(0u, Grupo(q, 1032).Banderas & 0x02000000);
		}

		// FUN_004285a3 con obra en la ruta, +0x30 & 0x10000000 y sin líder: la fábrica 1032 sin su enlace 0x11, con los puntos 4 y 5 en
		// (244, 206) y la ruta 52980 → 52984 → 52988 (GRUPO_SUELTA=1032,17 GRUPO_PUNTO="1032,4,244,206;1032,5,244,206;1032,6,252,206"
		// GRUPO_RUTA=1032,52980:52984:52988, 1500 iguales) busca el nodo siguiente desde la celda de la obra (FUN_0045c2b2), que queda más
		// cerca de 52984: en el tick 103 salta a 52988; desde el nodo cercano habría tomado 52984.
		[ConRecursosFact]
		public void SinLiderElGrupoSigueSuRutaDesdeLaObra()
		{
			var p = CargarTickGrupo(true);
			var g = Grupo(p, 1032);
			g.Trabajos.Desenlazar(0x11);
			g.Puntos[4] = g.Puntos[5] = 52980;
			g.Puntos[6] = 52988;
			g.Ruta.Clear();
			g.Ruta.AddRange(new ushort[] { 52980, 52984, 52988 });
			for (var t = 0; t <= 103; t++)
			{
				p.Tick();
				if (t == 102)
					Assert.Equal(52980, g.Puntos[5]);
			}

			Assert.Equal(52988, g.Puntos[5]);
		}

		// FUN_00427bbf: la fábrica por mar 849 suelta su blanco naval (enlace 0) en el recuento del tick 129 si su ruta no pasa a tiro de
		// ningún avistado, y con la ruta (85, 136) → (105, 136) (GRUPO_RUTA="849,34901:34921", 600 iguales) toma al avistado 1607 con ese
		// nodo de punto 6.
		[ConRecursosFact]
		public void LaFabricaPorMarTomaElBlancoDeSuRutaOLoSuelta()
		{
			var p = CargarTickGrupo(true);
			for (var t = 0; t <= 129; t++)
			{
				p.Tick();
				if (t == 128)
					Assert.NotNull(Grupo(p, 849).Trabajos.Enlace<object>(0));
			}

			Assert.Null(Grupo(p, 849).Trabajos.Enlace<object>(0));
			var q = CargarTickGrupo(true);
			var g = Grupo(q, 849);
			g.Ruta.Clear();
			g.Ruta.AddRange(new ushort[] { 34901, 34921 });
			for (var t = 0; t <= 129; t++)
				q.Tick();
			Assert.Equal(1607u, Id(g.Trabajos.Enlace<object>(0)));
			Assert.Equal(34901, g.Puntos[6]);
		}

		// FUN_00427283: un astillero con portaaviones (896, uno) pide cazas y bombarderos navales (alto 4, mínimo 2) al vencer su espera; uno
		// sin portaaviones (1058) no los pide. Los cupos se borran antes para que se vea quién los escribe.
		[ConRecursosFact]
		public void ElAstilleroPideAvionesNavalesSoloConPortaaviones()
		{
			var p = CargarTickGrupo(true);
			foreach (var id in new uint[] { 896, 1058 })
			{
				var c = Grupo(p, id).Cupo;
				foreach (var k in Enumerable.Range(0, 10).Where(k => c[k * 4] is 0x1f or 0x21))
					c[k * 4 + 1] = c[k * 4 + 2] = 0;
			}

			for (var t = 0; t <= 155; t++)
				p.Tick();
			foreach (var (id, alto, minimo) in new[] { (896u, 4, 2), (1058u, 0, 0) })
			{
				var c = Grupo(p, id).Cupo;
				var ks = Enumerable.Range(0, 10).Where(k => c[k * 4] is 0x1f or 0x21).ToList();
				Assert.Equal(2, ks.Count);
				foreach (var k in ks)
					Assert.Equal((alto, minimo), ((int)c[k * 4 + 1], (int)c[k * 4 + 2]));
			}
		}

		// FUN_00427f83 → FUN_00427f25: el astillero 919 con su muelle (punto 3) junto al astillero enemigo 953 (GRUPO_PUNTO="919,3,111,79",
		// 600 iguales) vuelve en el tick 103 y pierde +0x30 & 0x800000; con su muelle libre lo conserva.
		[ConRecursosFact]
		public void ElAstilleroVuelveSiSuMuelleEstaTomado()
		{
			foreach (var tomado in new[] { true, false })
			{
				var p = CargarTickGrupo(true);
				var g = Grupo(p, 919);
				if (tomado)
					g.Puntos[3] = 111 | 79 << 8;
				for (var t = 0; t <= 103; t++)
				{
					p.Tick();
					if (t == 102)
						Assert.NotEqual(0u, g.Banderas & 0x800000);
				}

				Assert.Equal(tomado ? 0u : 0x800000u, g.Banderas & 0x800000);
			}
		}

		// La orden de formación a un miembro de la CPU que no corre (1233 del grupo 1032) solo le da su puesto (variables 2 y 0x1c): conserva
		// sus banderas y las variables de su trabajo (5 y 6), como el exe en el tick 129.
		[ConRecursosFact]
		public void ElMiembroDeLaCpuSoloRecibeSuPuestoAlFormar()
		{
			var p = CargarTickGrupo(true);
			for (var t = 0; t <= 129; t++)
				p.Tick();
			Assert.Equal(0x0a000000, ((Quieto)p.PorId(1233)).BanderasObjeto);
			var c = p.Cuerpo(1233);
			Assert.Equal((25859, 9, 57999, 33818), (c.Trabajos.Leer(2), c.Trabajos.Leer(0x1c), c.Trabajos.Leer(5), c.Trabajos.Leer(6)));
		}

		// FUN_00426f57: el transporte del astillero 1058 que espera (+0x31 & 0x10, el 1596) embarca en el muelle en el tick 207 (+0x33 |=
		// 0x20, pierde 0x1000); el que no espera (1655) no cambia.
		[ConRecursosFact]
		public void ElTransporteQueEsperaEmbarcaEnElMuelle()
		{
			var p = CargarTickGrupo(true);
			for (var t = 0; t <= 207; t++)
			{
				p.Tick();
				if (t == 206)
				{
					Assert.Equal(0x2001040, Banderas(p.PorId(1596)));
					Assert.Equal(0x20110040, Banderas(p.PorId(1655)));
				}
			}

			Assert.Equal(0x22000040, Banderas(p.PorId(1596)));
			Assert.Equal(0x20110040, Banderas(p.PorId(1655)));
		}

		// Sin el interruptor, el recuento no corre la 0x1a8 de los grupos: la espera del HQ 708 sigue en 8.
		[ConRecursosFact]
		public void SinElInterruptorElRecuentoNoLoCorre()
		{
			var p = CargarTickGrupo(false);
			for (var t = 0; t <= 25; t++)
				p.Tick();
			Assert.Equal(8, Grupo(p, 708).Trabajos.Leer(8));
		}

		// El escenario del arnés: GRUPO_PUNTO="896,4,232,135;896,5,232,135;896,6,16,135;1032,4,240,136;1032,5,240,136;1032,6,24,136;919,5,72,4"
		// GRUPO_RUTA="919,1095:1096" GRUPO_VAR="919,0x1d,1".
		static Partida Montaje()
		{
			var p = CargarTickGrupo(true);
			var a = Grupo(p, 896);
			a.Puntos[4] = a.Puntos[5] = 232 | 135 << 8;
			a.Puntos[6] = 16 | 135 << 8;
			a.Ruta.Clear();
			var b = Grupo(p, 1032);
			b.Puntos[4] = b.Puntos[5] = 240 | 136 << 8;
			b.Puntos[6] = 24 | 136 << 8;
			b.Ruta.Clear();
			var c = Grupo(p, 919);
			c.Puntos[5] = 1096;
			c.Ruta.Clear();
			c.Ruta.AddRange(new ushort[] { 1095, 1096 });
			c.Trabajos.Fijar(0x1d, 1);
			return p;
		}

		static Edificio Grupo(Partida p, uint id) => p.Edificios.First(e => e.Tipo == 14 && e.Id == id);

		static uint Id(object o) => o switch { Edificio b => b.Id, Quieto q => q.Id, Unidad u => u.Id, Movil m => m.IdObjeto, Camion c => c.Id, Avion a => a.Id, _ => 0u };

		static int Banderas(object o) => o switch { Quieto q => q.BanderasObjeto, Unidad u => (int)u.Movil.Banderas, Camion c => (int)c.Movil.Banderas, _ => -1 };

		static Partida CargarTickGrupo(bool grupos)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres"))) { DespachoEnRecuento = true, GruposEnRecuento = grupos };
		}
	

		static Partida CargarGuarniciones(System.Action<Escenario> cambiar = null)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var esc = Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam"));
			cambiar?.Invoke(esc);
			return new Partida(esc, new[] { Camion.RolMina, Camion.RolFundicion }, BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}

		static (int, int, string, int, uint, int) Estado(Partida p, uint id)
		{
			var g = p.EdificiosPorId[id];
			var e4 = g.Trabajos.Enlace<object>(4) switch { OpenArsenal.Motor.Unidades.Edificio b => b.Id, Quieto q => q.Id, _ => 0u };
			return (g.Dueno, p.Grupos[id].Count, System.Convert.ToHexString(g.Cupo).ToLowerInvariant(), g.Fuerza86, e4, g.Encargo & 0xff);
		}

		[ConRecursosFact]
		public void LosGruposSeRearmanComoElExe()
		{
			var p = CargarGuarniciones();
			var antes = p.Edificios.Count(e => e.Tipo == 14);
			foreach (var d in new[] { 3, 5, 6, 7 })
				p.FaseGuarniciones(d);
			Assert.Equal(antes, p.Edificios.Count(e => e.Tipo == 14));   // ningún grupo nuevo
			Assert.Equal((7, 9, "08040204020404020301010004020101060201020000000000000000000000000000000000000000", 0, 16u, 5), Estado(p, 743));
			Assert.Equal((6, 11, "08040204020404020301010104020102060201020000000000000000000000000000000000000000", 0, 3u, 5), Estado(p, 757));
			Assert.Equal((5, 10, "08040203020404020301010104020102060201020000000000000000000000000000000000000000", 0, 10u, 5), Estado(p, 776));
			Assert.Equal((3, 11, "08040204020404020301010104020102060201020000000000000000000000000000000000000000", 0, 1u, 5), Estado(p, 832));
			Assert.Equal((3, 19, "09040203080603060704020405010101030101010102020206020102150000000a02010000000000", 0, 876u, 2), Estado(p, 879));
			Assert.Equal((6, 9, "22040303200302031e0202021d010001230201001402010000000000000000000000000000000000", 0, 1117u, 4), Estado(p, 1120));
			Assert.Equal((7, 5, "22040302200302001e0202021d010001230201001402010000000000000000000000000000000000", 6, 2304u, 4), Estado(p, 1201));
		}

		// La clase de una unidad (0x254 = FUN_00418360) es el byte +2 de su fila en la tabla de unidades (DAT_004b91e4) para los 55 tipos:
		// el Jet Fighter (54) en vuelo del dueño 7, con el grupo 1201 en su enlace 0x12 (el 2388 del archivo con su tipo cambiado a 54, como
		// la perilla TIPO), vuelve a su grupo por la entrada de su clase (0x1e); si el cupo no tiene esa clase, no entra.
		[ConRecursosFact]
		public void ElJetFighterEnVueloVuelveASuGrupoPorSuClase()
		{
			var p = CargarGuarniciones(e => e.Unidades.First(u => u.Id == 2388).Tipo = 54);
			p.FaseGuarniciones(7);
			Assert.Contains(2388u, p.Grupos[1201]);
			Assert.Equal((7, 5, "22040302200302001e0202021d010001230201001402010000000000000000000000000000000000", 6, 2304u, 4), Estado(p, 1201));

			var q = CargarGuarniciones(e => e.Unidades.First(u => u.Id == 2388).Tipo = 54);
			q.EdificiosPorId[1201].Cupo[8] = 0x7f;   // la entrada de la clase 0x1e pasa a otra clase
			q.FaseGuarniciones(7);
			Assert.DoesNotContain(2388u, q.Grupos[1201]);
		}
	

		[ConRecursosFact]
		public void ElRecuentoCorreElDespachadorDeCadaCampamentoComoElExe()
		{
			var p = CargarDespachoEnRecuento(true);
			var rondas = new Dictionary<int, int[]> { [24] = new[] { 3, 3, 4, 5, 2 }, [25] = new[] { 4, 4, 5, 6, 3 }, [50] = new[] { 4, 4, 5, 6, 3 },
				[51] = new[] { 5, 5, 6, 7, 4 }, [77] = new[] { 6, 6, 7, 8, 5 } };
			for (var t = 0; t <= 77; t++)
			{
				p.Tick();
				if (rondas.TryGetValue(t, out var r))
					Assert.Equal(r, Rondas(p));
			}
		}

		[ConRecursosFact]
		public void SinElInterruptorElRecuentoNoLoCorreDespachoEnRecuento()
		{
			var p = CargarDespachoEnRecuento(false);
			for (var t = 0; t <= 25; t++)
				p.Tick();
			Assert.Equal(new[] { 3, 3, 4, 5, 2 }, Rondas(p));
		}

		static int[] Rondas(Partida p) => new[] { 2, 3, 5, 6, 7 }.Select(d => (int)p.Edificios.First(e => e.Tipo == 13 && e.Dueno == d).Encargo).ToArray();

		static Partida CargarDespachoEnRecuento(bool despacho)
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres"))) { DespachoEnRecuento = despacho };
		}
	

		static Partida Partida04Investigacion()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}

		static void CorrerInvestigacion(Partida p, int desde, int hasta)
		{
			for (var t = desde; t < hasta; t++)
				p.Tick();
		}

		[ConRecursosFact]
		public void CadaRecuentoCobraUnPasoComoElExe()
		{
			var p = Partida04Investigacion();
			OpenArsenal.Motor.Unidades.Edificio hq103 = p.EdificiosPorId[103], hq118 = p.EdificiosPorId[118];
			CorrerInvestigacion(p, 0, 26);
			Assert.Equal((484, 1500), (hq103.Trabajos.Leer(9), hq103.Trabajos.Leer(0xf)));
			Assert.Equal((18, 3100), (hq118.Trabajos.Leer(9), hq118.Trabajos.Leer(0xf)));
			CorrerInvestigacion(p, 26, 78);
			Assert.Equal((482, 1700), (hq103.Trabajos.Leer(9), hq103.Trabajos.Leer(0xf)));
			Assert.Equal((16, 3300), (hq118.Trabajos.Leer(9), hq118.Trabajos.Leer(0xf)));
			foreach (var id in new uint[] { 148, 163, 178 })
			{
				var e = p.EdificiosPorId[id];
				Assert.Equal(0xff, e.Encargo);
				Assert.Empty(e.Trabajos.Pila());
				Assert.Empty(e.Trabajos.Variables());
			}
		}

		// la 20 se completa en el recuento del tick 519 (bit 20 de lo investigado del dueño 3, +0x48 = 0xff, pila vacía) y en el siguiente la
		// CPU elige la 37 al azar de su lista (FUN_00454340 con FUN_00471b0f) y arranca: 9 = 10 = 100, 0xf = 0, 0xd = 37 y el trabajo 0x21
		[ConRecursosFact]
		public void LaCpuTerminaYEligeLaSiguienteComoElExe()
		{
			var p = Partida04Investigacion();
			var hq = p.EdificiosPorId[118];
			CorrerInvestigacion(p, 0, 494);
			Assert.Equal((0, 4900), (hq.Trabajos.Leer(9), hq.Trabajos.Leer(0xf)));
			Assert.False(((IPartidaFabrica)p).Investigado(3, 20));
			CorrerInvestigacion(p, 494, 520);
			Assert.True(((IPartidaFabrica)p).Investigado(3, 20));
			Assert.Equal(0xff, hq.Encargo);
			Assert.Empty(hq.Trabajos.Pila());
			CorrerInvestigacion(p, 520, 546);
			Assert.Equal(37, hq.Encargo);
			Assert.Equal(new[] { 0x21 }, hq.Trabajos.Pila());
			Assert.Equal((100, 100, 0, 37), (hq.Trabajos.Leer(9), hq.Trabajos.Leer(10), hq.Trabajos.Leer(0xf), hq.Trabajos.Leer(0xd)));
		}
	

		[ConRecursosFact]
		public void LaRotondaApuntaComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var f = (IPartidaFabrica)p;
			uint Blanco() => !f.Enlace(p.PorId(1765), 0, out var x) ? 0 : x switch
			{
				Quieto q => q.Id, Movil m => m.IdObjeto, Unidad u => u.Id, OpenArsenal.Motor.Unidades.Edificio e => e.Id, _ => 1,
			};

			p.ApuntarRotonda(7);
			Assert.Equal(0u, Blanco());
			p.Tick();
			p.Diplomacia[7 * 8 + 3] |= 2;
			p.Diplomacia[3 * 8 + 7] |= 2;
			var ids = new System.Collections.Generic.List<uint>();
			foreach (var celda in new[] { 210 | 175 << 8, 216 | 175 << 8 })
				ids.Add(f.CrearUnidad(9, 3, 3, celda, 0).Id);   // FUN_00422fa2(7, tanque): vivo y sin repetir → al final de los avistados
			Assert.Equal(new uint[] { 2463, 2464 }, ids);
			p.Avistados[7].AddRange(ids);
			p.ApuntarRotonda(7);
			Assert.Equal(1273u, Blanco());
			for (var t = 1; t < 300; t++)
				p.Tick();
			p.ApuntarRotonda(7);
			Assert.Equal(1273u, Blanco());
		}

		// FUN_00423b32 mide entre los 0xbc de arma y blanco: el de un edificio es su centro, no su esquina. La Super Gun 1765 está en
		// (207, 176); los dos edificios de tipo 2 del dueño 3 (lista B) quedan a 22 celdas de su centro: 888 (esquina a 23) y 830 (esquina a
		// 21). Con el empate se queda el primero de la lista (888); por la esquina ganaría 830.
		[ConRecursosFact]
		public void LaRotondaMideHastaElCentroDelEdificio()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var f = (IPartidaFabrica)p;
			var b830 = p.PorId(830);
			var b888 = p.PorId(888);
			Assert.Equal(2, ((OpenArsenal.Motor.Unidades.Edificio)b830).Tipo);
			Assert.Equal(2, ((OpenArsenal.Motor.Unidades.Edificio)b888).Tipo);
			p.ApuntarRotonda(new object[] { p.PorId(1710) }, new[] { b888, b830 });
			Assert.True(f.Enlace(p.PorId(1765), 0, out var blanco));
			Assert.Same(b888, blanco);
		}

		// La 0xb0 por clase que usa la 0x168 de una unidad quieta (Unidad.Arma), medida en las vtables: tanques 8–10 = FUN_004711a8
		// (mejorado, +0x30 & 0x8000 → arma 9; si no, la de la tabla), crucero 23 = FUN_0046841f (mejorado → 0x18), las demás, defensas
		// incluidas, FUN_00419e4a (la de la tabla aun mejoradas). Armas de la tabla (0x4b920a + tipo·0x54) leídas del exe: 9 → 8, 23 → 14, 42 → 16.
		[Theory]
		[InlineData(9, 0x8000, 9)]
		[InlineData(9, 0, 8)]
		[InlineData(23, 0x8000, 0x18)]
		[InlineData(23, 0, 14)]
		[InlineData(42, 0x8000, 16)]
		public void LaArmaDeCadaClaseEsLaDeSuVtable(int tipo, int banderas, int arma)
		{
			Assert.Equal(arma, Unidad.Arma(tipo, banderas));
		}
	

		static Partida Partida04Diplomacia()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			if (raiz == null)
				throw new FileNotFoundException("[IaDelCampamento] falta recursos/V2 (submódulo privado)");
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
		}

		static void CorrerDiplomacia(Partida p, int desde, int hasta)
		{
			for (var t = desde; t < hasta; t++)
			{
				if (t % 26 == 0)
					for (var c = 0; c < 8; c++)
						if (p.Diplo.Vivo(c) && ((IPartidaInvestigacion)p).Cpu(c))
							p.Diplo.Periodica(c);
				p.Tick();
			}
		}

		static string Cola(Partida p) => string.Join("/", p.Diplo.Cola.Select(m => $"{m.Tipo},{m.De},{m.A},{m.Param},{m.Id},{m.Retardo}"));

		static string Historial(Partida p) => string.Join("/", p.Diplo.Historial.Select(e => $"{e.Tipo},{e.De},{e.A},{e.Param},{e.Veces},{e.Id},{e.Minuto}"));

		// la CPU 5 está en guerra con el humano (2) y le ofrece alto el fuego (tipo 2, 0x17e); al humano no le contesta nadie (su panel es
		// interfaz): en el recuento del tick 25 sale de la cola y queda en el historial
		[ConRecursosFact]
		public void LaOfertaAlHumanoSaleEnElRecuentoYQuedaEnElHistorial()
		{
			var p = Partida04Diplomacia();
			var paneles = new System.Collections.Generic.List<DiplomaciaCpu.Mensaje>();
			p.Diplo.Textos = i => $"T{i}";
			p.Diplo.AlLocal = paneles.Add;
			CorrerDiplomacia(p, 0, 1);
			Assert.Equal("2,5,2,255,382,0", Cola(p));
			Assert.Equal("2,5,2,255,382,0", Cola(p));
			Assert.Equal(new byte[] { 255, 255, 255, 6, 255, 2, 2, 2 }, p.Diplo.Ronda);
			Assert.Empty(paneles);
			CorrerDiplomacia(p, 1, 26);
			Assert.Equal("", Cola(p));
			Assert.Equal("2,5,2,255,1,382,0", Historial(p));
			// el humano es el local: la oferta le llega como carta (~FUN_00411d13) con el texto que armó la CPU (T(0x22a + rand(4)), T(0x188))
			var carta = Assert.Single(paneles);
			Assert.Equal((2, 5, 2, 0x17e), (carta.Tipo, carta.De, carta.A, carta.Id));
			Assert.EndsWith(", T392", carta.Texto);
		}

		// el humano (2, local) le pide alto el fuego a la CPU 5 desde su panel: el recuento del tick 25 lo saca de la cola con el comando 0xb
		// (FUN_0041626f) y la bomba de la sesión local lo entrega al empezar el tick 26 (FUN_00416029 → FUN_00415bbd): queda en el historial y
		// la 5 contesta (FUN_004149c5) con retardo 3
		[ConRecursosFact]
		public void LaCpuContestaLoQueLeMandaElHumano()
		{
			var p = Partida04Diplomacia();
			Assert.Equal(2, p.Humano);
			p.EnviarDelJugador(0x17e, 5, 0xff);
			for (var t = 0; t < 26; t++)
				p.Tick();
			Assert.Equal("2,2,5,255,382,0", string.Join("/", p.Diplo.Salientes.Select(m => $"{m.Tipo},{m.De},{m.A},{m.Param},{m.Id},{m.Retardo}")));
			Assert.DoesNotContain(p.Diplo.Historial, e => e.De == 2);
			p.Tick();
			Assert.Empty(p.Diplo.Salientes);
			Assert.Contains(p.Diplo.Historial, e => (e.Tipo, e.De, e.A, e.Id) == (2, 2, 5, 0x17e));
			Assert.Contains(p.Diplo.Cola, m => (m.De, m.A, m.Id, m.Retardo) == (5, 2, 0x17e, 3) && m.Tipo <= 1);
		}

		// la 3 y la 7 son aliadas sin lealtad que se tienen mala opinión: en el tick 26 cada una rompe la alianza (tipo 1, 0x180) y avisa a
		// sus aliadas 5 y 6 con retardo 2 y 3; en el recuento del tick 51 los dos hechos rompen la alianza ([3][7] 1 → 0, [7][3] 129 → 128)
		[ConRecursosFact]
		public void DosAliadasRompenLaAlianzaComoElExe()
		{
			var p = Partida04Diplomacia();
			CorrerDiplomacia(p, 0, 27);
			Assert.Equal("1,3,7,255,384,0/5,3,5,7,384,2/5,3,6,7,384,3/1,7,3,255,384,0/5,7,5,3,384,2/5,7,6,3,384,3", Cola(p));
			Assert.Equal((1, 129), (p.Diplomacia[3 * 8 + 7], p.Diplomacia[7 * 8 + 3]));
			CorrerDiplomacia(p, 27, 52);
			Assert.Equal("5,3,5,7,384,1/5,3,6,7,384,2/5,7,5,3,384,1/5,7,6,3,384,2", Cola(p));
			Assert.Equal("1,7,3,255,1,384,0/1,3,7,255,1,384,0/2,5,2,255,1,382,0", Historial(p));
			Assert.Equal((0, 128), (p.Diplomacia[3 * 8 + 7], p.Diplomacia[7 * 8 + 3]));
		}
	
	}
}
