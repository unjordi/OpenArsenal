using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// PT Boat (27) en el asalto del grupo 919 del campamento 5 (asaltando), medido con prueba_duelo.py (DUELO_CELDA=102,254
	// DUELO_CELDA_B=100,1 DUELO_DUENOS=5,3 DUELO_GRUPO=919 DUELO_TRABAJO=0x37 … 600 27 25: 600 ticks iguales): el PT Boat del dueño 5 en
	// (102, 254) y un Transport (25) del 3 en (100, 1), en guerra y cada uno con el otro en el enlace 0.
	public class PtBoatTests
	{
		// en el tick 1 el asalto (0x418 = FUN_00467847) halla al transporte (0x484, radio 15) y le da el Attack (8); el Attack del PT Boat
		// (0x40c = FUN_00467780) lo persigue y, a 24 px (0x168 = FUN_00467723), EMBISTE: muere (0x244) en el tick 42 y su proyectil propio
		// (arma 0x24, FUN_00418b98) le baja la vida al transporte de 150 a 98
		// Datos: DUELO_CELDA=102,254 DUELO_CELDA_B=100,1 DUELO_DUENOS=5,3 DUELO_GRUPO=919 DUELO_TRABAJO=0x37 VOLCAR=motor-pruebas/datos/duelos-mar/ptboat-embiste.json VOLCAR_TICKS=1,41,42 diferencial/prueba_duelo.py EXE 42 27 25
		[ConRecursosFact]
		public void ElPtBoatEmbisteAlTransporteComoElExe()
		{
			var p = PartidaDelExe.Cargar();
			var a = ((IPartidaFabrica)p).CrearUnidad(27, 5, 5, 102 | 254 << 8, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(25, 3, 3, 100 | 1 << 8, 0);
			p.Diplomacia[3 * 8 + 5] |= 2;
			p.Diplomacia[5 * 8 + 3] |= 2;
			a.Trabajos.Enlazar(0, b.Movil);
			b.Trabajos.Enlazar(0, a.Movil);
			a.Trabajos.Enlazar(0x12, p.EdificiosPorId[919]);
			a.Trabajos.Empujar(0x37);
			DueloDelExe.Verificar(p, "ptboat-embiste");
			Assert.DoesNotContain(a, p.Unidades);   // el PT Boat muere al embestir
		}
	}
}
