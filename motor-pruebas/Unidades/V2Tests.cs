using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Banco unidad/v2 (tipo 16).
	public class V2Tests
	{
		/// <summary>Nace con la torreta y el vacío que el constructor del exe le deja.</summary>
		[Fact]
		public void NaceConLaTorretaDelConstructor() => NaceDelConstructor.Torreta(16);

		/// <summary>Creada en la partida nace con la vida, el combustible y el sprite de la tabla de unidades del exe.</summary>
		[ConRecursosFact]
		public void NaceConLaVidaElCombustibleYElSpriteDeSuTabla() => NaceDelConstructor.Tabla(16);

		/// <summary>Pasa por los tiles que su conjunto del exe admite y por ningún otro.</summary>
		[ConRecursosFact]
		public void PasaDondeElExe() => NaceDelConstructor.Pasabilidad(16);

		/// <summary>En un duelo contra un tanque (celdas 13 y 15 de la fila 8, dueños 4 y 3, en guerra) dispara, se mueve, recibe daño, gana experiencia y muere
		/// como el exe: la fila «unidades» de los dos cada 25 ticks hasta el 300.</summary>
		[ConRecursosFact]
		public void DueloContraUnTanqueComoElExe() => DueloDeTierra.Verificar(16);

		/// <summary>Sin enemigo y con la orden de ir a la celda (20, 12) se pone en marcha, avanza por su terreno y llega como el exe: la fila «unidades» cada 15 ticks hasta el 150.</summary>
		[ConRecursosFact]
		public void VaALaCeldaQueSeLeOrdenaComoElExe() => DueloDeTierra.Verificar(16, ir: true);

		/// <summary>Recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y su fila «unidades» es la del exe
		/// en cada tick capturado: lo que acepta cambia su estado y lo que no acepta lo deja igual. La unidad es la 1424 del archivo sembrada como el tipo 16. Ver <see cref="OrdenesDeTierra"/>.</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("v2", 1424, 16);

		/// <summary>Acepta como blanco lo que el exe acepta (vslot 0x310) entre una unidad de cada tipo, un avión en vuelo y un edificio, y rechaza lo demás. Ver <see cref="BlancosDelArma"/>.</summary>
		[ConRecursosFact]
		public void AceptaLosBlancosQueAceptaElExe() => BlancosDelArma.Verificar(16);
	}
}
