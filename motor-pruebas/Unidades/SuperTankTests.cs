using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;

namespace OpenArsenal.Motor.Tests
{
	// Banco unidad/supertank (tipo 12).
	public class SuperTankTests
	{
		/// <summary>Nace con la torreta y el vacío que el constructor del exe le deja.</summary>
		[Fact]
		public void NaceConLaTorretaDelConstructor() => NaceDelConstructor.Torreta(12);

		/// <summary>Creada en la partida nace con la vida, el combustible y el sprite de la tabla de unidades del exe.</summary>
		[ConRecursosFact]
		public void NaceConLaVidaElCombustibleYElSpriteDeSuTabla() => NaceDelConstructor.Tabla(12);

		/// <summary>Pasa por los tiles que su conjunto del exe admite y por ningún otro.</summary>
		[ConRecursosFact]
		public void PasaDondeElExe() => NaceDelConstructor.Pasabilidad(12);

		/// <summary>En un duelo contra un tanque (celdas 13 y 15 de la fila 8, dueños 4 y 3, en guerra) dispara, se mueve, recibe daño, gana experiencia y muere
		/// como el exe: la fila «unidades» de los dos cada 25 ticks hasta el 300.</summary>
		[ConRecursosFact]
		public void DueloContraUnTanqueComoElExe() => DueloDeTierra.Verificar(12);

		/// <summary>Sin enemigo y con la orden de ir a la celda (20, 12) se pone en marcha, avanza por su terreno y llega como el exe: la fila «unidades» cada 15 ticks hasta el 150.</summary>
		[ConRecursosFact]
		public void VaALaCeldaQueSeLeOrdenaComoElExe() => DueloDeTierra.Verificar(12, ir: true);

		// SUPER TANK (12) contra un Tank (prueba_duelo.py 1500 12 9: iguales): la torreta del tanque + el disparo frontal 0x314 (arma 0xc por
		// el enlace 0xf, recarga +0x74) y su barrido FUN_00471224.
		[ConRecursosFact]
		public void ElSuperTankDisparaComoElExe()
		{
			var (p, a, b) = Duelo(12, 9);
			for (var t = 0; t < 300; t++)
				p.Tick();
			Assert.Equal((196, 9, 0, 0, 1), (a.Vida, a.Torreta, a.Recarga, a.RecargaMisil, b.Vida));
			Assert.Equal(0, p.FronteraCombate);
		}

		/// <summary>Recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y su fila «unidades» es la del exe
		/// en cada tick capturado: lo que acepta cambia su estado y lo que no acepta lo deja igual. La unidad es la 2458 del archivo. Ver <see cref="OrdenesDeTierra"/>.</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("super-tank", 2458);

		/// <summary>Acepta como blanco lo que el exe acepta (vslot 0x310) entre una unidad de cada tipo, un avión en vuelo y un edificio, y rechaza lo demás. Ver <see cref="BlancosDelArma"/>.</summary>
		[ConRecursosFact]
		public void AceptaLosBlancosQueAceptaElExe() => BlancosDelArma.Verificar(12);

		/// <summary>Con el tanque enemigo a 8 celdas (13 y 21 de la fila 8) avanza hasta su alcance, dispara y recarga como el exe: la fila «unidades» de los dos cada 25 ticks hasta el 300
		/// (<c>DUELO_CELDA=13,8 DUELO_CELDA_B=21,8 CAPTURA_DUELO=motor-pruebas/datos/duelos-lejos/12.json CAPTURA_CADA=25 diferencial/prueba_duelo.py EXE 300 12 9</c>).</summary>
		[ConRecursosFact]
		public void AtacaDesdeLejosComoElExe() => DueloDeTierra.Verificar(12, carpeta: "duelos-lejos", celdaB: 21 | 8 << 8);

		/// <summary>Con un destructor enemigo a dos celdas sobre el agua (154 y 156 de la fila 167) hace lo que el exe: la fila «unidades» cada 25 ticks hasta el 300
		/// (<c>DUELO_CELDA=154,167 DUELO_CELDA_B=156,167 CAPTURA_DUELO=motor-pruebas/datos/duelos-naval/12.json CAPTURA_CADA=25 diferencial/prueba_duelo.py EXE 300 12 22</c>).</summary>
		[ConRecursosFact]
		public void ContraUnBarcoComoElExe() => DueloDeTierra.Verificar(12, carpeta: "duelos-naval", ox: 154, oy: 167, celdaB: 156 | 167 << 8);
	}
}
