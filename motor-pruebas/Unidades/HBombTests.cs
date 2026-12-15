using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using static OpenArsenal.Motor.Tests.PartidasDeUnidades;

namespace OpenArsenal.Motor.Tests
{
	// Banco unidad/hbomb (tipo 15).
	public class HBombTests
	{
		/// <summary>Nace con la torreta y el vacío que el constructor del exe le deja.</summary>
		[Fact]
		public void NaceConLaTorretaDelConstructor() => NaceDelConstructor.Torreta(15);

		/// <summary>Creada en la partida nace con la vida, el combustible y el sprite de la tabla de unidades del exe.</summary>
		[ConRecursosFact]
		public void NaceConLaVidaElCombustibleYElSpriteDeSuTabla() => NaceDelConstructor.Tabla(15);

		/// <summary>Pasa por los tiles que su conjunto del exe admite y por ningún otro.</summary>
		[ConRecursosFact]
		public void PasaDondeElExe() => NaceDelConstructor.Pasabilidad(15);

		/// <summary>En un duelo contra un tanque (celdas 13 y 15 de la fila 8, dueños 4 y 3, en guerra) dispara, se mueve, recibe daño, gana experiencia y muere
		/// como el exe: la fila «unidades» de los dos cada 25 ticks hasta el 300.</summary>
		[ConRecursosFact]
		public void DueloContraUnTanqueComoElExe() => DueloDeTierra.Verificar(15);

		/// <summary>Sin enemigo y con la orden de ir a la celda (20, 12) se pone en marcha, avanza por su terreno y llega como el exe: la fila «unidades» cada 15 ticks hasta el 150.</summary>
		[ConRecursosFact]
		public void VaALaCeldaQueSeLeOrdenaComoElExe() => DueloDeTierra.Verificar(15, ir: true);

		// ONDA desde la unidad A (prueba_duelo.py con DUELO_PROYECTIL=39,24,0 / 40,24,0 … 9 8): nace en A y crece hasta B + 24 px; cada punto del
		// anillo hace su efecto, su golpe (0x178) y, en la tóxica, su contaminación (0x17c) antes de sortear el siguiente. Valores del exe:
		// la atómica (20 por punto) mata a A en el tick 0, deja a B en 15 en el tick 15 y lo mata en el 18; la tóxica (daño 0) contamina a los dos.
		[ConRecursosFact]
		public void LaOndaAtomicaGolpeaComoElExe()
		{
			var (p, a, b) = Duelo();
			p.Lanzar(a, 0x27, a.Movil.Px, a.Movil.Py, b.Movil.Px + 24, b.Movil.Py);
			for (var t = 0; t < 16; t++)
				p.Tick();
			Assert.Equal((0, 44), (a.Vida, b.Vida));
			for (var t = 16; t < 19; t++)
				p.Tick();
			Assert.Equal(0, b.Vida);
			Assert.Equal(0, p.FronteraCombate);
		}

		// GOLPE a unidades del ARCHIVO que no corren en el Motor (DUELO_EN=57,229 DUELO_PROYECTIL=39,0,96 … 9 8): la onda atómica desde el
		// claro de (55, 230) alcanza al transporte 2342 (tipo 25: golpe FUN_00419724, muerte de tierra) y a la defensa 1102 (tipo 39: FUN_00416a84
		// = el golpe genérico + el mismo golpe a su base del enlace 4, el búnker 980). Valores del exe en el tick 39.
		[ConRecursosFact]
		public void LaOndaGolpeaAUnidadesDelArchivoComoElExe()
		{
			var (p, a, b) = Duelo(9, 8, 55 | 230 << 8);
			p.Lanzar(a, 0x27, a.Movil.Px, a.Movil.Py, b.Movil.Px, b.Movil.Py + 96);
			for (var t = 0; t < 40; t++)
				p.Tick();
			Assert.Equal((89, null, 290), (p.Cuerpo(2342).Vida, p.Cuerpo(1102)?.Vida, p.Edificios.Find(e => e.Id == 980).Vida));   // la defensa 1102 ya murió
			Assert.Equal(0, p.FronteraCombate);
		}

		/// <summary>Recibe las órdenes del jugador (ir a una celda, abordar un transporte, descargar en un edificio, atacar un edificio) y su fila «unidades» es la del exe
		/// en cada tick capturado: lo que acepta cambia su estado y lo que no acepta lo deja igual. La unidad es la 1830 del archivo sembrada como el tipo 15. Ver <see cref="OrdenesDeTierra"/>.</summary>
		[ConRecursosFact]
		public void RecibeLasOrdenesDelJugadorComoElExe() => OrdenesDeTierra.Verificar("h-bomb", 1830, 15);

		/// <summary>Acepta como blanco lo que el exe acepta (vslot 0x310) entre una unidad de cada tipo, un avión en vuelo y un edificio, y rechaza lo demás. Ver <see cref="BlancosDelArma"/>.</summary>
		[ConRecursosFact]
		public void AceptaLosBlancosQueAceptaElExe() => BlancosDelArma.Verificar(15);
	}
}
