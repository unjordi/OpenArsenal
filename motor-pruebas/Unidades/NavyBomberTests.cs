using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Banco Navy Bomber (tipo 34, en vuelo 50): el derribo, el aterrizaje en el portaaviones, la carga a bordo y la ráfaga del mejorado. Cada caso cita el comando de diferencial/prueba_duelo.py que mide el exe; el Motor lo reproduce tick por tick.
	/// Sin el submódulo recursos/V2 se omite.</summary>
	public class NavyBomberTests
	{
		// prueba_duelo.py DUELO_EN=8,195 … 1500 5 9 (la DCA derriba un avión del archivo) y DUELO_VUELO=2408/2388/1446/2367 con OCIO: el
		// avión del archivo derribado (0x244 → modo 3) corre desde el tick siguiente como Avion en su lugar de la lista de vuelo, con la vida, el
		// +0x30 y el modo de su cuerpo; un golpe más no le hace nada (FUN_00419724 sin vida).
		[ConRecursosFact]
		public void ElAvionDelArchivoDerribadoCaeComoAvion()
		{
			var p = Partida();
			var i = p.Vuelo.FindIndex(o => o is Quieto { Id: 2418 });
			Assert.True(i >= 0);
			p.GolpearObjeto(2418, 1000);
			p.Tick();
			var a = Assert.IsType<Avion>(p.Vuelo[i]);
			Assert.Equal(2418u, a.Id);
			Assert.True(a.DeCaida);
			Assert.Equal(0, a.Vida);
			Assert.NotEqual(0u, a.Banderas & 0x40000000);
			Assert.Equal(3, a.Modo);
			Assert.Same(a, p.PorId(2418));
			p.GolpearObjeto(2418, 1000);
			Assert.Equal(0, p.FronteraCombate);
		}

		// prueba_duelo.py DUELO_VUELO=2418 DUELO_VUELO_OCIO=1 DUELO_VUELO_LIBRE=1 … 1500 0 0: el 2418 (tipo 50, vida 3) sin pila ni +0x32 & 0x40
		// va a servicio a su portaaviones 2281 (0x2a0 = FUN_00407bf7: 7 a bordo, sube su contador, punto en su celda siguiente), aterriza y en
		// el tick 281 entra a él (FUN_004076ad rama unidad → FUN_00419100): sale de vuelo, su registro queda en adentro con el enlace 7 al
		// portaaviones, y la fila "base" del exe en ese tick es la de abajo (palabras 430 = 0x80|0x20|0x100 + contador, el 2418 primero).
		[ConRecursosFact]
		public void ElAvionSePosaEnSuPortaaviones()
		{
			var p = PartidaDelDuelo();
			var a = p.ActivarAvion(2418);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			a.Banderas &= ~0x400000u;
			var porta = a.Trabajos.Enlace<object>(4);
			Assert.IsNotType<OpenArsenal.Motor.Unidades.Edificio>(porta);
			p.Tick();
			Assert.Equal((3583, 3785), ((int)a.P60, (int)a.P62));   // el punto de entrada de FUN_00407bf7 (fila avion del exe, tick 0)
			while (p.Ticks < 400 && a.EntroEn == null)
				p.Tick();
			Assert.Equal(282, p.Ticks);   // entra en el tick 281 (el 282.º)
			Assert.NotNull(a.EntroEn);
			Assert.DoesNotContain(a, p.Vuelo);
			Assert.Contains(a.EntroEn, p.Adentro);
			Assert.Same(porta, a.EntroEn.Trabajos.Enlace<object>(7));
			Assert.Equal("2281 1048832 430 430 2418/2063/2356/2320/2387/2318/2299", p.EstadoBaseUnidad(porta));
			Assert.Equal(0, p.FronteraCombate);
		}

		// 0x108 = FUN_004190b4 cuenta a bordo con FUN_00419028/FUN_00419040, cuyo enlace 7 leído arranca en ecx = la base: una unidad de
		// adentro SIN enlace 7 al frente de la lista cuenta como a bordo. Con los 7 del portaaviones 2281 y una así son 8, y el 2418 no va a
		// posarse en él (0x2a0 = FUN_00407bf7: con 8 o más, nada); con esa unidad conservando su enlace, va (pila 0x1c, 3).
		[ConRecursosTheory]
		[InlineData(false)]
		[InlineData(true)]
		public void UnaDeAdentroSinEnlaceAlFrenteCuentaABordo(bool sinEnlace)
		{
			var p = PartidaDelDuelo();
			var a = p.ActivarAvion(2418);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			a.Banderas &= ~0x400000u;
			var porta = a.Trabajos.Enlace<object>(4);
			var x = p.Adentro.First(u => u.Trabajos.Enlace<object>(7) is { } e && !ReferenceEquals(e, porta));
			if (sinEnlace)
				x.Trabajos.Desenlazar(7);
			p.Adentro.Remove(x);
			p.Adentro.Insert(0, x);
			p.Tick();
			Assert.Equal(!sinEnlace, a.Trabajos.Pila().Contains(0x1c));
		}

		// FUN_00407d50 (0x424 del 47/50): mejorado (+0x30 & 0x8000), con carga y en la etapa 3–5, la ráfaga 0x340 (FUN_0041a1bc) del arma 0x19:
		// con la recarga +0x54 en 0 la arranca en la del arma y sale el primer tiro (con el avión de atacante), el segundo 5 ticks después con la
		// boca 0x14 px más allá; cada tiro baja la carga. Posiciones del exe: prueba_duelo.py DUELO_VUELO=2418 DUELO_VUELO_OCIO=1
		// DUELO_VUELO_LIBRE=1 DUELO_VUELO_VIDA=60 DUELO_VUELO_COMBUSTIBLE=5000 DUELO_VUELO_MEJORADO=10 DUELO_VUELO_ETAPA=3 DUELO_VUELO_TRABAJO=8
		// … 300 0 0 (proyectiles x, y, restante tras 1 y tras 6 ticks).
		[ConRecursosFact]
		public void ElMejoradoLanzaSuRafaga()
		{
			var p = PartidaDelDuelo();
			var a = p.ActivarAvion(2418);
			while (a.Trabajos.Actual != 0)
				a.Trabajos.Sacar();
			a.Banderas = (a.Banderas | 0x8000) & ~0x400000u;
			(a.Carga, a.Vida, a.Combustible, a.Etapa) = (10, 60, 5000, 3);
			a.Trabajos.Empujar(8);
			p.Tick();
			var r1 = p.Proyectiles.Where(d => d.AtacanteAvion == a).Select(d => (d.P.X, d.P.Y, d.P.Restante, d.Arma)).ToList();
			Assert.Equal(new[] { (4183, 3986, 136, 0x19) }, r1.Select(x => ((int)x.X, (int)x.Y, (int)x.Restante, x.Arma)));
			Assert.Equal(9, a.Carga);
			for (var t = 0; t < 5; t++)
				p.Tick();
			var r2 = p.Proyectiles.Where(d => d.AtacanteAvion == a).Select(d => ((int)d.P.X, (int)d.P.Y, (int)d.P.Restante, d.Arma)).ToList();
			Assert.Equal(new[] { (4175, 3969, 136, 0x19), (4223, 3959, 96, 0x19) }, r2);   // con los misiles del archivo en la lista el segundo tiro entra delante (prueba_duelo.py, 300 iguales)
			Assert.Equal(8, a.Carga);
			for (var t = 0; t < 5; t++)
				p.Tick();
			Assert.Equal(8, a.Carga);   // 2 tiros: en el tick 10 no hay tercero
			Assert.Equal(0, p.FronteraCombate);
		}

		/// <summary>Estacionado, recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y, una vez en vuelo, también:
		/// su fila «unidades» y la de los aviones en vuelo son las del exe en cada tick capturado. Ver <see cref="OrdenesDeTierra"/>
		/// (<c>datos/ordenes/aire-navy-bomber.json</c>; la unidad es la 2386 del archivo).</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("aire-navy-bomber", 2386u, 0, aire: true);
	}
}
