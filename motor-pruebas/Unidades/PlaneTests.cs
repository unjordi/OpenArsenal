using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Banco Plane (tipo 29, en vuelo 45): la patrulla y el vuelo del Plane del archivo: aproximación a su base, ocio, caída sin base ni combustible, derribo y choque, exploración. Cada caso cita el comando de diferencial/prueba_duelo.py que mide el exe; el Motor lo reproduce tick por tick.
	/// Sin el submódulo recursos/V2 se omite.</summary>
	public class PlaneTests
	{
		// El 1210 (tipo 45, dueño 3) viene del archivo esperando su base (pila 0x1c, 0x16, 3): el plan de aproximación (0x3f8 = FUN_004063e1)
		// lo lleva al punto de entrada, llega a la base (0x16) y se posa, sin fronteras (DUELO_VUELO=1210 … 0 0).
		[ConRecursosFact]
		public void ElAvionQueEsperaSuBaseLlegaPorElPlanDeAproximacion()
		{
			var p = Partida();
			var a = p.ActivarAvion(1210);
			Assert.Equal(new[] { 0x1c, 0x16, 3 }, a.Trabajos.Pila());
			var vio16 = false;
			for (var t = 0; t < 1500 && p.Vuelo.Contains(a); t++)
			{
				p.Tick();
				vio16 |= a.Trabajos.Actual == 0x16;
			}

			Assert.True(vio16);
			Assert.DoesNotContain(a, p.Vuelo);
			Assert.Equal(0, p.FronteraCombate);
		}

		// El 1236 (tipo 45) con la pila vacía (DUELO_VUELO=1236 DUELO_VUELO_OCIO=1): en ocio cuenta la variable 8 desde 250 y vuelve a su
		// base (0x3f0 → 0x2a0 = FUN_004074ff): pila 0x1c, 0x16, 3, enlace 4 = la base, +0x32 &amp; 0x40, punto de entrada con rumbo 0.
		[ConRecursosFact]
		public void EnOcioVuelveASuBaseYAterriza()
		{
			var p = Partida();
			var a = p.ActivarAvion(1236);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			var t = 0;
			for (; t < 1500 && a.Trabajos.Actual == 0; t++)
				p.Tick();
			Assert.Equal(new[] { 0x1c, 0x16, 3 }, a.Trabajos.Pila());
			Assert.True((a.Banderas & 0x400000) != 0);
			Assert.Equal(0, a.RumboMeta);
			var b = Assert.IsType<Unidades.Edificio>(a.Trabajos.Enlace<object>(4));
			Assert.Equal(4, b.Tipo);
			for (; t < 1500 && p.Vuelo.Contains(a); t++)
				p.Tick();
			Assert.DoesNotContain(a, p.Vuelo);
			Assert.Equal(0, p.FronteraCombate);
		}

		// El 1236 sin base y con 0x32 de combustible (DUELO_VUELO=1236 DUELO_VUELO_OCIO=1 DUELO_VUELO_SINBASE=1): al bajar a 0x31 muere
		// (0x244 = FUN_00407b4d: modo 3, cayendo, pila vacía) y al tocar el suelo se estrella (0x39c = FUN_00407ad1): sale de la lista de
		// vuelo por la cola de bajas y deja los 5 fragmentos de 0x264 (2 del arma 0x32 y 3 del 0x34).
		[ConRecursosFact]
		public void SinBaseNiCombustibleCaeYSeEstrella()
		{
			var p = Partida();
			var a = p.ActivarAvion(1236);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			a.Trabajos.Desenlazar(4);
			a.Combustible = 0x32;
			p.Tick();
			Assert.Equal(3, a.Modo);
			Assert.Equal(0x40000000u, a.Banderas & 0x78000000);
			Assert.Equal(0, a.Trabajos.Actual);
			var t = 1;
			var antes = new System.Collections.Generic.List<Partida.Disparo>();
			for (; t < 600 && p.Vuelo.Contains(a); t++)
			{
				antes = p.Proyectiles.ToList();
				p.Tick();
			}

			Assert.DoesNotContain(a, p.Vuelo);
			Assert.False(p.Objetos.ContainsKey(1236));
			Assert.Equal(new[] { 0x32, 0x32, 0x34, 0x34, 0x34 }, p.Proyectiles.Except(antes).Select(d => d.Arma).OrderBy(x => x));
			Assert.Equal(0, p.FronteraCombate);
		}

		// El avión en vuelo que corre y muere (0x244 = FUN_00407b4d) pasa por FUN_00455f2c: la 0x208 de los campamentos (FUN_0042306d) lo saca
		// de sus avistados; lo demás avistado se queda.
		[ConRecursosFact]
		public void ElAvionQueMuereSaleDeLosAvistados()
		{
			var p = Partida();
			var a = p.ActivarAvion(1236);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			a.Trabajos.Desenlazar(4);
			a.Combustible = 0x32;
			var k = a.Dueno == 7 ? 3 : 7;   // un campamento en guerra con su dueño: su despacho conserva lo avistado del otro
			p.Diplomacia[k * 8 + a.Dueno] |= 2;
			p.Diplomacia[a.Dueno * 8 + k] |= 2;
			var l = p.Avistados[k];
			var otro = p.Edificios.Find(e => e.Dueno == a.Dueno && e.Tipo <= 10).Id;
			l.Add(otro);
			l.Add(1236);
			p.Tick();
			Assert.Equal(3, a.Modo);   // murió en este tick
			Assert.DoesNotContain(1236u, l);
			Assert.Contains(otro, l);
		}

		// El 1236 sin vida y derribado (DUELO_VUELO=1236 DUELO_VUELO_DERRIBO=1): cae en el modo 3 echando el humo 0x71 (FUN_00405d94 con
		// rand() del CRT) hasta estrellarse; sin vida el humo sale, con vida no.
		[ConRecursosTheory]
		[InlineData(0, true)]
		[InlineData(1, false)]
		public void DerribadoCaeEchandoHumo(int vida, bool humo)
		{
			var p = Partida();
			var a = p.ActivarAvion(1236);
			a.Vida = vida;
			a.Morir();
			Assert.Equal(3, a.Modo);
			var vio = false;
			for (var t = 0; t < 600 && p.Vuelo.Contains(a); t++)
			{
				var antes = p.EfectosGlobales.Count(e => e.Tipo == 0x71);
				p.Tick();
				vio |= p.EfectosGlobales.Count(e => e.Tipo == 0x71) > antes;
			}

			Assert.Equal(humo, vio);
			Assert.DoesNotContain(a, p.Vuelo);
		}

		// El explorador 1236 (tipo 45, trabajo 0x34 del archivo; DUELO_VUELO=1236): en cada punto de su ronda (0x2b4 = FUN_00406842) toma el
		// siguiente del círculo de radio 6 alrededor de su celda (0x2b8, ángulo en la variable 0x13) y empuja otro 0x34 encima (0x3c0 → 0x3c4
		// empuja 1 y 0x1c0 lo cambia por 0x34), como las pilas de 0x34 apilados que traen los exploradores del archivo; sin fronteras.
		[ConRecursosFact]
		public void ElExploradorDaVueltasApilandoSuRonda()
		{
			var p = Partida();
			var a = p.ActivarAvion(1236);
			Assert.Equal(new[] { 0x34 }, a.Trabajos.Pila());
			for (var t = 0; t < 100; t++)
				p.Tick();
			Assert.Equal(new[] { 0x34, 0x34, 0x34, 0x34 }, a.Trabajos.Pila());   // tick 100, del exe (DUELO_VUELO=1236, fila avion)
			Assert.Equal(164, a.Trabajos.Leer(0x13));
			Assert.Equal(0, p.FronteraCombate);
		}

		// El Plane 1199 (tipo 45, CPU) se posa (FUN_004076ad) como estacionado 29; rueda a su plaza y su patrulla (0x470 = FUN_00404b67)
		// cuenta 500 y despega (0x4bc: variable 2, trabajos 0x15/0x13/0x12/0x14 y GoDest a la vecina de la pista; 0x4cc → FUN_00408243): sale
		// un avión en vuelo con el MISMO id, en el modo 2 y con la patrulla (0x34) en la pila; el estacionado sale del juego. Sin fronteras.
		[ConRecursosFact]
		public void ElPlaneSePosaYDespegaAPatrullar()
		{
			var p = Partida();
			var a = p.ActivarAvion(1199);
			var t = 0;
			for (; t < 600 && p.Vuelo.Contains(a); t++)
				p.Tick();
			var u = Assert.IsType<OpenArsenal.Motor.Unidades.Unidad>(p.Tierra.First(o => o is OpenArsenal.Motor.Unidades.Unidad x && x.Id == 1199));
			Assert.Equal(29, u.Tipo);
			Avion nuevo = null;
			for (; t < 1500 && nuevo == null; t++)
			{
				p.Tick();
				nuevo = p.Vuelo.OfType<Avion>().FirstOrDefault(x => x.Id == 1199);
			}

			Assert.NotNull(nuevo);
			Assert.Equal(45, nuevo.Tipo);
			Assert.Equal(0x34, nuevo.Trabajos.Actual);
			Assert.DoesNotContain(u, p.Tierra);
			Assert.Same(nuevo, p.Objetos[1199]);
			Assert.Equal(0, p.FronteraCombate);
		}

		// Al DERRIBAR (FUN_00407b4d → FUN_00455f2c) la 0x208 de cada campamento (IAobj = FUN_0042306d) lo saca de sus avistados +0x4c;
		// lo demás que avistó se queda.
		[ConRecursosFact]
		public void ElDerribadoSaleDeLosAvistados()
		{
			var (p, a, b) = Duelo(5, 9, 8 | 195 << 8);
			for (var t = 0; t < 55; t++)
				p.Tick();
			var l = p.Avistados[7];   // el campamento del dueño 7
			l.Add(1210);
			l.Add(b.Id);
			for (var t = 55; t < 144; t++)
				p.Tick();
			Assert.Equal(0x40000000, p.EstadoVuelo().Where(v => v.Id == 1210).Select(v => v.Banderas).First());   // derribado en el tick 143
			Assert.DoesNotContain(1210u, l);
			Assert.Contains(b.Id, l);
		}

		// CAÍDA Y CHOQUE del avión derribado (prueba_duelo.py con DUELO_EN=8,195 1500 5 9: iguales, con la fila de vuelo que compara posición,
		// +0x4e, combustible, etapa +0x6c, altura +0x73 y sprite): su tick de vuelo (0x380 = FUN_004061ae) corre el modo 3 (0x3e4 = FUN_00405d94):
		// baja por las etapas de la tabla 0x4b77a8 con humo 0x71 y, al pasar la altura bajo 0, se ESTRELLA (0x39c = FUN_00407ad1): sale del
		// juego por la cola, deja la explosión (arma 0x21) con sus fragmentos y un cráter en su celda.
		[ConRecursosFact]
		public void ElAvionDerribadoCaeYSeEstrellaComoElExe()
		{
			var (p, _, _) = Duelo(5, 9, 8 | 195 << 8);
			for (var t = 0; t < 170; t++)
				p.Tick();
			var v = p.EstadoVuelo().First(x => x.Id == 1210);
			Assert.Equal((194, 4639, 2, 5, 55, 2212), (v.Px, v.Py, v.Espera, v.Etapa, v.Altura, v.Sprite));
			var t0 = 170;
			while (t0 < 400 && p.EstadoVuelo().Any(x => x.Id == 1210))
			{
				p.Tick();
				t0++;
			}

			Assert.Equal(199, t0);
			Assert.Equal(5, p.Proyectiles.Count);
			Assert.Equal(0, p.FronteraCombate);
		}

		/// <summary>Estacionado, recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y, una vez en vuelo, también:
		/// su fila «unidades» y la de los aviones en vuelo son las del exe en cada tick capturado. Ver <see cref="OrdenesDeTierra"/>
		/// (<c>datos/ordenes/aire-plane.json</c>; la unidad es la 1302 del archivo).</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("aire-plane", 1302u, 0, aire: true);
	}
}
