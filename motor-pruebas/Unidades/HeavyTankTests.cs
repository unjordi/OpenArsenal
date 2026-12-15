using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Banco unidad/heavytank (tipo 11).
	public class HeavyTankTests
	{
		/// <summary>Nace con la torreta y el vacío que el constructor del exe le deja.</summary>
		[Fact]
		public void NaceConLaTorretaDelConstructor() => NaceDelConstructor.Torreta(11);

		/// <summary>Creada en la partida nace con la vida, el combustible y el sprite de la tabla de unidades del exe.</summary>
		[ConRecursosFact]
		public void NaceConLaVidaElCombustibleYElSpriteDeSuTabla() => NaceDelConstructor.Tabla(11);

		/// <summary>Pasa por los tiles que su conjunto del exe admite y por ningún otro.</summary>
		[ConRecursosFact]
		public void PasaDondeElExe() => NaceDelConstructor.Pasabilidad(11);

		/// <summary>En un duelo contra un tanque (celdas 13 y 15 de la fila 8, dueños 4 y 3, en guerra) dispara, se mueve, recibe daño, gana experiencia y muere
		/// como el exe: la fila «unidades» de los dos cada 25 ticks hasta el 300.</summary>
		[ConRecursosFact]
		public void DueloContraUnTanqueComoElExe() => DueloDeTierra.Verificar(11);

		/// <summary>Sin enemigo y con la orden de ir a la celda (20, 12) se pone en marcha, avanza por su terreno y llega como el exe: la fila «unidades» cada 15 ticks hasta el 150.</summary>
		[ConRecursosFact]
		public void VaALaCeldaQueSeLeOrdenaComoElExe() => DueloDeTierra.Verificar(11, ir: true);

		/// <summary>Recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y su fila «unidades» es la del exe
		/// en cada tick capturado: lo que acepta cambia su estado y lo que no acepta lo deja igual. La unidad es la 1739 del archivo. Ver <see cref="OrdenesDeTierra"/>.</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("heavy-tank", 1739);

		/// <summary>Acepta como blanco lo que el exe acepta (vslot 0x310) entre una unidad de cada tipo, un avión en vuelo y un edificio, y rechaza lo demás. Ver <see cref="BlancosDelArma"/>.</summary>
		[ConRecursosFact]
		public void AceptaLosBlancosQueAceptaElExe() => BlancosDelArma.Verificar(11);

		/// <summary>Con el tanque enemigo a 8 celdas (13 y 21 de la fila 8) avanza hasta su alcance, dispara y recarga como el exe: la fila «unidades» de los dos cada 25 ticks hasta el 300
		/// (<c>DUELO_CELDA=13,8 DUELO_CELDA_B=21,8 CAPTURA_DUELO=motor-pruebas/datos/duelos-lejos/11.json CAPTURA_CADA=25 diferencial/prueba_duelo.py EXE 300 11 9</c>).</summary>
		[ConRecursosFact]
		public void AtacaDesdeLejosComoElExe() => DueloDeTierra.Verificar(11, carpeta: "duelos-lejos", celdaB: 21 | 8 << 8);

		/// <summary>Con un destructor enemigo a dos celdas sobre el agua (154 y 156 de la fila 167) hace lo que el exe: la fila «unidades» cada 25 ticks hasta el 300
		/// (<c>DUELO_CELDA=154,167 DUELO_CELDA_B=156,167 CAPTURA_DUELO=motor-pruebas/datos/duelos-naval/11.json CAPTURA_CADA=25 diferencial/prueba_duelo.py EXE 300 11 22</c>).</summary>
		[ConRecursosFact]
		public void ContraUnBarcoComoElExe() => DueloDeTierra.Verificar(11, carpeta: "duelos-naval", ox: 154, oy: 167, celdaB: 156 | 167 << 8);
	}
}
