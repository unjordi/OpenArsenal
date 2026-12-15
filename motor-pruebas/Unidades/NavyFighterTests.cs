using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Banco Navy Fighter (tipo 31, en vuelo 47): el lanzamiento desde el portaaviones y el estacionado con base portaaviones que va a reparar. Cada caso cita el comando de diferencial/prueba_duelo.py que mide el exe; el Motor lo reproduce tick por tick.
	/// Sin el submódulo recursos/V2 se omite.</summary>
	public class NavyFighterTests
	{
		// prueba_duelo.py CORREN=2281 DUELO_ENLAZAR=2281,16,1446 … 1500 0 0: el portaaviones 2281 corre con el 1446 en su enlace 0x10. Su 0x380
		// (FUN_0046658e, palabra 0x101) lanza (0x31c = FUN_004665f5): con 1000 de combustible del campamento y el primer avión a bordo sin
		// daño (el 2063, tipo 47), la parte 3 en (0xd, 1) y la espera 0x1e; al acabarla (tick 31) despega el 47 (0x498 = FUN_004667e5): sale de
		// adentro, a la proa (+0xd, +1) con el blanco del 0x10 en su enlace 3 y el portaaviones en el 4. Valores del exe.
		[ConRecursosFact]
		public void ElPortaavionesLanzaSuAvion()
		{
			var p = PartidaDelDuelo(2281);
			var porta = p.Cuerpo(2281);
			porta.Trabajos.Enlazar(0x10, p.PorId(1446));
			p.Tick();
			var parte = Assert.Single(porta.Partes);
			Assert.Equal((3, 1342, 13, 1, 30, 26), (parte.Tipo, parte.Sprite, (int)parte.X, (int)parte.Y, parte.Restantes, parte.Banderas));
			Assert.Equal(30, porta.Recarga);
			while (p.Ticks < 32)
				p.Tick();
			var a = Assert.Single(p.Vuelo.OfType<Avion>(), x => x.Id == 2063);
			Assert.Equal((3385, 3877, 141, 161), ((int)a.Px, (int)a.Py, a.Celda & 0xff, a.Celda >> 8));
			Assert.Same(p.PorId(1446), a.Trabajos.Enlace<object>(3));
			Assert.Same(porta.Movil, a.Trabajos.Enlace<object>(4));
			Assert.DoesNotContain(p.Adentro, u => u.Id == 2063);
			Assert.Equal(0, p.FronteraCombate);
		}

		// prueba_duelo.py CORREN=2243 DUELO_ENLAZAR=2243,4,2281 DUELO_VIDA=2243,1 … 1500 0 0: el estacionado 2243 (tipo 31) con el portaaviones
		// 2281 de base y vida 1 va a reparar (0x454 = FUN_00403c58): la 0xc4 de la base unidad es su celda (baja su terreno), su tipo no es el
		// de servicio y toma el aeródromo más cercano (1495). Tras un tick (exe): pila 1/0x40/0x41/0x44, enlace 4 = 1495, sin fronteras.
		[ConRecursosFact]
		public void ElEstacionadoConBasePortaavionesVaAReparar()
		{
			var p = PartidaDelDuelo(2243);
			var e = p.Cuerpo(2243);
			e.Trabajos.Enlazar(4, p.PorId(2281));
			e.Vida = 1;
			p.Tick();
			Assert.Equal(new[] { 1, 0x40, 0x41, 0x44 }, e.Trabajos.Pila());   // de la cima al fondo
			Assert.Equal(1495u, Assert.IsType<OpenArsenal.Motor.Unidades.Edificio>(e.Trabajos.Enlace<object>(4)).Id);
			Assert.Equal(0, p.FronteraCombate);
		}

		/// <summary>Estacionado, recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y, una vez en vuelo, también:
		/// su fila «unidades» y la de los aviones en vuelo son las del exe en cada tick capturado. Ver <see cref="OrdenesDeTierra"/>
		/// (<c>datos/ordenes/aire-navy-fighter.json</c>; la unidad es la 2243 del archivo).</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("aire-navy-fighter", 2243u, 0, aire: true);
	}
}
