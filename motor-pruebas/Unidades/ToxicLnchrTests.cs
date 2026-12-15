using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;

namespace OpenArsenal.Motor.Tests
{
	// Banco unidad/toxiclnchr (tipo 14).
	public class ToxicLnchrTests
	{
		/// <summary>Nace con la torreta y el vacío que el constructor del exe le deja.</summary>
		[Fact]
		public void NaceConLaTorretaDelConstructor() => NaceDelConstructor.Torreta(14);

		/// <summary>Creada en la partida nace con la vida, el combustible y el sprite de la tabla de unidades del exe.</summary>
		[ConRecursosFact]
		public void NaceConLaVidaElCombustibleYElSpriteDeSuTabla() => NaceDelConstructor.Tabla(14);

		/// <summary>Pasa por los tiles que su conjunto del exe admite y por ningún otro.</summary>
		[ConRecursosFact]
		public void PasaDondeElExe() => NaceDelConstructor.Pasabilidad(14);

		/// <summary>En un duelo contra un tanque (celdas 13 y 15 de la fila 8, dueños 4 y 3, en guerra) dispara, se mueve, recibe daño, gana experiencia y muere
		/// como el exe: la fila «unidades» de los dos cada 25 ticks hasta el 300.</summary>
		[ConRecursosFact]
		public void DueloContraUnTanqueComoElExe() => DueloDeTierra.Verificar(14);

		/// <summary>Sin enemigo y con la orden de ir a la celda (20, 12) se pone en marcha, avanza por su terreno y llega como el exe: la fila «unidades» cada 15 ticks hasta el 150.</summary>
		[ConRecursosFact]
		public void VaALaCeldaQueSeLeOrdenaComoElExe() => DueloDeTierra.Verificar(14, ir: true);

		// TOXIC LNCHR (14) con el misil listo (+0x30 |= 0x80000, DUELO_BANDERAS_A=0x80000 prueba_duelo.py 1500 14 9: iguales):
		// gira el casco, sube el lanzador (sprite +0x14 hasta 0x1300), queda inmóvil y dispara (FUN_0047141f); desde el 125 el 0x28 que
		// releva a su arma 0x1c vuela como ONDA (Proyectil.Especial.Onda → Partida.TickOnda): 1500 ticks iguales.
		[ConRecursosFact]
		public void ElToxicDisparaComoElExe()
		{
			var (p, a, _) = Duelo(14, 9);
			a.Movil.Banderas |= (Movil.Estado)0x80000;
			for (var t = 0; t < 125; t++)
				p.Tick();
			Assert.Equal((4832, 58, 7, 0x2000000), (a.Sprite, a.Recarga, a.Movil.Rumbo, (int)a.Movil.Banderas));   // disparó (0x80000 apagado) y bajó
			Assert.Equal(0, p.FronteraCombate);
			for (var t = 125; t < 1500; t++)   // la Toxic-Wave del 0x28 (FUN_00444ce3): anillos con espera 2, iguales al exe
				p.Tick();
			Assert.Equal(0, p.FronteraCombate);
		}

		[ConRecursosFact]
		public void LaOndaToxicaContaminaComoElExe()
		{
			var (p, a, b) = Duelo();
			p.Lanzar(a, 0x28, a.Movil.Px, a.Movil.Py, b.Movil.Px + 24, b.Movil.Py);
			for (var t = 0; t < 20; t++)
				p.Tick();
			Assert.Equal((0x2000800, 0x2000800), ((int)a.Movil.Banderas, (int)b.Movil.Banderas));
			Assert.Equal(0, p.FronteraCombate);
		}

		// CASA contaminada (0x17c = FUN_004611e1; DUELO_EN=2,154 DUELO_PROYECTIL=40,0,120 … 9 8): la tóxica nace en el claro de (2, 154) y alcanza
		// la casa 1033 (4, 156; 20 civiles) en el tick 34 del exe (con la lista de plantas): mueren sus civiles (+0x49 = 0, 0x330), su espera (var 0x14) pasa a 60 y
		// +0x30 queda en 0x900.
		[ConRecursosFact]
		public void LaOndaToxicaContaminaLaCasaComoElExe()
		{
			var (p, a, b) = Duelo(9, 8, 2 | 154 << 8);
			p.Lanzar(a, 0x28, a.Movil.Px, a.Movil.Py, b.Movil.Px, b.Movil.Py + 120);
			var casa = p.Casas.Find(c => c.Id == 1033);
			for (var t = 0; t < 33; t++)
				p.Tick();
			Assert.Equal(0, casa.Productor.Civiles);
			p.Tick();
			Assert.Equal((0, 60, 0x900u), (casa.Productor.Civiles, casa.Productor.Espera, p.Edificios.Find(e => e.Id == 1033).Banderas & 0xfff));
		}

		/// <summary>Recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y su fila «unidades» es la del exe
		/// en cada tick capturado: lo que acepta cambia su estado y lo que no acepta lo deja igual. La unidad es la 2421 del archivo. Ver <see cref="OrdenesDeTierra"/>.</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("toxic-lnchr", 2421);

		/// <summary>Acepta como blanco lo que el exe acepta (vslot 0x310) entre una unidad de cada tipo, un avión en vuelo y un edificio, y rechaza lo demás. Ver <see cref="BlancosDelArma"/>.</summary>
		[ConRecursosFact]
		public void AceptaLosBlancosQueAceptaElExe() => BlancosDelArma.Verificar(14);

		/// <summary>Con el tanque enemigo a 8 celdas (13 y 21 de la fila 8) avanza hasta su alcance, dispara y recarga como el exe: la fila «unidades» de los dos cada 25 ticks hasta el 300
		/// (<c>DUELO_CELDA=13,8 DUELO_CELDA_B=21,8 CAPTURA_DUELO=motor-pruebas/datos/duelos-lejos/14.json CAPTURA_CADA=25 diferencial/prueba_duelo.py EXE 300 14 9</c>).</summary>
		[ConRecursosFact]
		public void AtacaDesdeLejosComoElExe() => DueloDeTierra.Verificar(14, carpeta: "duelos-lejos", celdaB: 21 | 8 << 8);

		/// <summary>Con un destructor enemigo a dos celdas sobre el agua (154 y 156 de la fila 167) hace lo que el exe: la fila «unidades» cada 25 ticks hasta el 300
		/// (<c>DUELO_CELDA=154,167 DUELO_CELDA_B=156,167 CAPTURA_DUELO=motor-pruebas/datos/duelos-naval/14.json CAPTURA_CADA=25 diferencial/prueba_duelo.py EXE 300 14 22</c>).</summary>
		[ConRecursosFact]
		public void ContraUnBarcoComoElExe() => DueloDeTierra.Verificar(14, carpeta: "duelos-naval", ox: 154, oy: 167, celdaB: 156 | 167 << 8);
	}
}
