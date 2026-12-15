using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// Ferry de la CPU medido en el exe (diferencial: FERRY_CADA=9 DUELO_CELDA=197,135 DUELO_CELDA_B=199,130 DUELO_DUENOS=7,7
	// DUELO_SIN_BLANCO=1 DUELO_VARS_A=5:0xc584,6:0x7944 DUELO_PILA_A=0x2f prueba_duelo.py … 9 25): sobre la partida 04, un Tank (9) del
	// campamento 7 en (197, 135) espera el ferry (SetFerry1, 0x2f) en el muelle (197, 132) de la ruta naval de su campamento a (121, 68) y un
	// Transport (25) del mismo dueño flota en (199, 130). La fase 8 de la IA (FUN_00426528) corre cada 9 ticks antes del tick.
	public class FerryTests
	{
		static (Partida, Unidad, Unidad) Escenario()
		{
			var (p, _, _) = Escenario0();
			var a = ((IPartidaFabrica)p).CrearUnidad(9, 7, 7, 197 | 135 << 8, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(25, 7, 7, 199 | 130 << 8, 0);
			a.Trabajos.Fijar(5, 0xc584);
			a.Trabajos.Fijar(6, 0x7944);
			a.Trabajos.Empujar(0x2f);
			return (p, a, b);
		}

		static (Partida, Unidad, Unidad) Escenario0()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Archivos.Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")),
				new[] { Camion.RolMina, Camion.RolFundicion }, BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			return (p, null, null);
		}

		static void Correr(Partida p, ref int t, int hasta)
		{
			for (; t < hasta; t++)
			{
				if (t % 9 == 0)
					for (var d = 0; d < 8; d++)
						if (p.Avistados.ContainsKey(d))
							p.FaseTransporte(d);
				p.Tick();
			}
		}

		// la fase del tick 9 le da al Tank el transporte creado (el más cercano por mar al frente del muelle; los del archivo 795 y 1536
		// quedan más lejos): el transporte recibe la misión (0x2f, embarcando, GoBoard) y el Tank aborda (GoBoard); sube en el tick 190
		// (+0x30 = 0x400, entrando) y en el 216 ya está adentro, enlazado al transporte; el transporte espera en la parada 1 (0x2f) y en el
		// 217 toma el tramo 0x32 hacia la parada 2, donde en el 218 empieza a desembarcar (GoBoard al frente de (121, 68))
		[ConRecursosFact]
		public void ElTankSubeAlTransporteYZarpaComoElExe()
		{
			var (p, a, b) = Escenario();
			var t = 0;
			Correr(p, ref t, 10);
			Assert.Equal((0x1c, 0x1c, 0x38100040), (a.Trabajos.Actual, b.Trabajos.Actual, (int)b.Movil.Banderas));
			Assert.Same(b, a.Trabajos.Enlace<Unidad>(7));
			Correr(p, ref t, 191);
			Assert.Equal((197 | 132 << 8, 0, 0x400), (a.Movil.Celda, a.Trabajos.Actual, (int)a.Movil.Banderas));
			Correr(p, ref t, 217);
			Assert.Equal(0x80, (int)a.Movil.Banderas);
			Assert.Contains(a, p.Adentro);
			Assert.Same(b, a.Trabajos.Enlace<Unidad>(7));
			Assert.Equal((0x2f, unchecked((int)0xd8000100), 0x100), (b.Trabajos.Actual, (int)b.Movil.Banderas, (int)b.Movil.Palabras.Anterior));
			Correr(p, ref t, 219);
			Assert.Equal((0x1c, unchecked((int)0xc8000100)), (b.Trabajos.Actual, (int)b.Movil.Banderas));
			Assert.Equal(121 | 69 << 8, b.Movil.Destino);
			Assert.Equal(0, p.FronteraCombate);
		}

		// el transporte cruza y llega al frente de (121, 68) en el tick 2436 (AlignBch), abre la rampa y en el 2474 el Tank sale a (121, 68)
		// con GoDest (+0x30 = 0x200, saliendo); en el 2487 el transporte, vacío, espera en la parada 2 (0x30); a los 500 de espera (2987) toma
		// el tramo 0x31 a la parada 1, que lo deja sin trabajo (vacío → 0x1ac) en el 2988, y la fase del tick 2997 se lo vuelve a dar al Tank
		// (que esperaba el ferry de regreso, SetFerry2): AlignBch en el 2997
		[ConRecursosFact]
		public void ElTransporteDescargaYVuelveComoElExe()
		{
			var (p, a, b) = Escenario();
			var t = 0;
			Correr(p, ref t, 2437);
			Assert.Equal((121 | 69 << 8, 0x1e, 0x8000000), (b.Movil.Celda, b.Trabajos.Actual, (int)b.Movil.Banderas));
			Correr(p, ref t, 2475);
			Assert.Equal((121 | 68 << 8, 1, 0x200), (a.Movil.Celda, a.Trabajos.Actual, (int)a.Movil.Banderas));
			Assert.DoesNotContain(a, p.Adentro);
			Assert.Equal((0x20, 0x48000100, 0x140), (b.Trabajos.Actual, (int)b.Movil.Banderas, (int)b.Movil.Palabras.Anterior));
			Correr(p, ref t, 2488);
			Assert.Equal((0x30, unchecked((int)0xc8000140)), (b.Trabajos.Actual, (int)b.Movil.Banderas));
			Correr(p, ref t, 2989);
			Assert.Equal((0, 0x10000040), (b.Trabajos.Actual, (int)b.Movil.Banderas));
			Correr(p, ref t, 2998);
			Assert.Equal((0x1c, 0x1e, 0x28000040), (a.Trabajos.Actual, b.Trabajos.Actual, (int)b.Movil.Banderas));
			Assert.Equal(0, p.FronteraCombate);
		}
	
		// Dos transportes (25) creados sobre la partida 04, A cargado (+0x30 sin 0x40); con guerra, sus dueños en guerra y cada uno con el
		// otro en el enlace 0 (como el duelo del diferencial); A en el grupo de la IA del archivo y con el trabajo dados.
		static (Partida, Unidad) Transporte(int duenoA, int celdaA, int duenoB, int celdaB, bool guerra, uint? grupo, int trabajo)
		{
			var (p, _, _) = Escenario0();
			var a = ((IPartidaFabrica)p).CrearUnidad(25, duenoA, duenoA, celdaA, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(25, duenoB, duenoB, celdaB, 0);
			if (guerra)
			{
				p.Diplomacia[duenoA * 8 + duenoB] |= 2;
				p.Diplomacia[duenoB * 8 + duenoA] |= 2;
				a.Trabajos.Enlazar(0, b.Movil);
				b.Trabajos.Enlazar(0, a.Movil);
			}

			a.Movil.Banderas &= ~(Movil.Estado)0x40;
			if (grupo is uint g)
				a.Trabajos.Enlazar(0x12, p.EdificiosPorId[g]);
			a.Trabajos.Empujar(trabajo);
			return (p, a);
		}

		static void Ticks(Partida p, ref int t, int hasta)
		{
			for (; t < hasta; t++)
				p.Tick();
		}

		// asalto con el grupo 919 del campamento 5 (asaltando, +0x30 & 0x18000000; su punto 3 = el muelle (100, 2)): cargado en 0x36 pasa a
		// 0x37 y, a 4 de ese punto, vuelve a 0x36 y desembarca ahí; el frente (100, 1) lo ocupa un transporte enemigo, así que GoBoard prueba
		// los vecinos del muelle y queda en el último válido, (103, 1); descarga vacía y, ya vacío, va al frente del punto de agua (+0x7c) del
		// grupo hasta que no avanza (+0x30 |= 0x2001000). Diferencial: DUELO_CELDA=102,254 DUELO_CELDA_B=100,1 DUELO_DUENOS=5,3 DUELO_GRUPO=919
		// DUELO_TRABAJO=0x36 DUELO_QUITAR_A=0x40 prueba_duelo.py … 600 25 25
		[ConRecursosFact]
		public void ElTransporteDelGrupoAsaltaYDesembarcaEnElVecinoComoElExe()
		{
			var (p, a) = Transporte(5, 102 | 254 << 8, 3, 100 | 1 << 8, true, 919, 0x36);
			var t = 0;
			Ticks(p, ref t, 1);
			Assert.Equal((0x37, 0x4000000), (a.Trabajos.Actual, (int)a.Movil.Banderas));
			Ticks(p, ref t, 3);
			Assert.Equal((0x1c, 103 | 1 << 8), (a.Trabajos.Actual, a.Movil.Destino));
			Ticks(p, ref t, 50);   // con la re-ruta del bloqueo (marcas 0x100 de la 0x3d0) el submarino 1786 del grupo no se sumerge en estos
			Assert.Equal(21, Assert.Single(p.Unidades, x => x.Id == 1786).Tipo);   // ticks y sigue en la lista +0x4c del grupo (medido con el
			Assert.Equal(new uint[] { 729, 1288, 1304, 1319, 1786, 2391, 2427 }, p.Grupos[919].OrderBy(x => x));   // diferencial del ferry)
			Ticks(p, ref t, 156);
			Assert.Equal((0x36, unchecked((int)0xc0000140), 103 | 1 << 8), (a.Trabajos.Actual, (int)a.Movil.Banderas, a.Movil.Celda));
			Ticks(p, ref t, 488);
			Assert.Equal((0x36, 0x2011040, 94 | 251 << 8), (a.Trabajos.Actual, (int)a.Movil.Banderas, a.Movil.Celda));
			Assert.Equal(0, p.FronteraCombate);
		}

		// la CPU cargada y ociosa (campamento 7, sin grupo) toma la ruta naval de su campamento (FUN_00467162): desembarca en el frente (197,
		// 131) del muelle (197, 132); la descarga sin pasajeros la deja vacía y, sin más trabajos, ociosa. Diferencial: DUELO_CELDA=199,130
		// DUELO_CELDA_B=192,130 DUELO_DUENOS=7,7 DUELO_SIN_BLANCO=1 DUELO_QUITAR_A=0x40 prueba_duelo.py … 400 25 25
		[ConRecursosFact]
		public void LaCpuCargadaVaASuRutaNavalComoElExe()
		{
			var (p, a) = Transporte(7, 199 | 130 << 8, 7, 192 | 130 << 8, false, null, 0);
			var t = 0;
			Ticks(p, ref t, 1);
			Assert.Equal((0x1c, 197 | 131 << 8), (a.Trabajos.Actual, a.Movil.Destino));
			Ticks(p, ref t, 130);
			Assert.Equal((0, unchecked((int)0xc0000140)), (a.Trabajos.Actual, (int)a.Movil.Banderas));
			Ticks(p, ref t, 152);
			Assert.Equal((0, 0x2000040, 197 | 131 << 8), (a.Trabajos.Actual, (int)a.Movil.Banderas, a.Movil.Celda));
			Assert.Equal(0, p.FronteraCombate);
		}

		// con el grupo 817 (sin +0x30 & 0x8000000) el asalto 0x37 sigue al grupo (0x468): hacia su punto 5 (55, 192). Diferencial:
		// DUELO_CELDA=58,202 DUELO_CELDA_B=60,202 DUELO_DUENOS=5,5 DUELO_SIN_BLANCO=1 DUELO_GRUPO=817 DUELO_TRABAJO=0x37 DUELO_QUITAR_A=0x40
		// prueba_duelo.py … 400 25 25
		[ConRecursosFact]
		public void ElAsaltoSigueAlGrupoComoElExe()
		{
			var (p, a) = Transporte(5, 58 | 202 << 8, 5, 60 | 202 << 8, false, 817, 0x37);
			var t = 0;
			Ticks(p, ref t, 1);
			Assert.Equal((0x37, 0x100000, 55 | 192 << 8), (a.Trabajos.Actual, (int)a.Movil.Banderas, a.Movil.Destino));
			Ticks(p, ref t, 400);
			Assert.Equal((0x37, 55 | 192 << 8), (a.Trabajos.Actual, a.Movil.Destino));
			Assert.Equal(0, p.FronteraCombate);
		}
}
}
