using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	public class BattleshipTests
	{
		// ACORAZADOS (24) en las mismas celdas (prueba_duelo.py 1500 24 24: iguales): el tiro del crucero con la torreta de POPA en 0x4a8
		// (FUN_00468bef = Logica.TorretaPopa, un proyectil del arma 0xf) y dos del arma 0xf por disparo (0x330 = FUN_00468b0a).
		// Datos: DUELO_CELDA=13,8 VOLCAR=motor-pruebas/datos/duelos-mar/battleship-duelo.json VOLCAR_TICKS=100,300,500,700,900,1100,1300,1500 diferencial/prueba_duelo.py EXE 1500 24 24
		[ConRecursosFact]
		public void LosAcorazadosSeDisparanComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(24, 24);
			DueloDelExe.Verificar(p, "battleship-duelo");
		}
	}
}
