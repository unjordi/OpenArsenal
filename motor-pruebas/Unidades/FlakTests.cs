using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	public class FlakTests
	{
		// DISPARO DE LA FLAK 40 (0x330 = FUN_00416bc8) sobre el búnker 2326 contra un tanque 9 a dos celdas (constantes_motor_pruebas.py flak):
		// tira sin mirar si el blanco vuela (la DCA sí), con la puntería adelantada (FUN_004069fe, sin velocidad en un blanco de tierra) y la boca girada por el casco; el búnker
		// arde (0x324) y cae con ella antes del tick 60.
				// Datos: DUELO_CELDA=165,194 VOLCAR=motor-pruebas/datos/duelos-mar/flak-dispara.json VOLCAR_TICKS=1,38,60 diferencial/prueba_duelo.py EXE 60 40 9
[ConRecursosFact]
		public void LaFlakDisparaComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(40, 9, 165 | 194 << 8);
			DueloDelExe.Verificar(p, "flak-dispara");
		}
	}
}
