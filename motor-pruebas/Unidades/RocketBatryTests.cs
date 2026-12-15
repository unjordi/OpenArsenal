using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	public class RocketBatryTests
	{
		// RÁFAGA de la Rocket Batry (41) montada sobre el búnker 2326 (165, 194) contra un tanque 9 a dos celdas (constantes_motor_pruebas.py
		// rafaga): 0x330 = FUN_00416fac → 0x340 = FUN_0041a1bc con Logica.Rafaga.Katucha (arma 0x17, 3 tiros cada 5 ticks).
				// Datos: DUELO_CELDA=165,194 VOLCAR=motor-pruebas/datos/duelos-mar/rocket-batry-rafaga.json VOLCAR_TICKS=12,30,60 diferencial/prueba_duelo.py EXE 60 41 9
[ConRecursosFact]
		public void LaRocketBatryDisparaSuRafagaComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(41, 9, 165 | 194 << 8);
			DueloDelExe.Verificar(p, "rocket-batry-rafaga");
		}

		// GOLPE A UNA DEFENSA del archivo (prueba_golpe_defensa.py, medido en el exe con su 0x178 real = FUN_00416a84): el Rocket Battery 2230
		// (160 de vida) recibe el golpe genérico y su base 2181 (400) el mismo golpe: 50 → 140 / 375, 50 → 120 / 350, 200 → 37 / 250.
		[ConRecursosFact]
		public void LaDefensaYSuBaseRecibenElGolpeComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo();
			foreach (var (d, vida, vidaBase) in new[] { (50, 140, 375), (50, 120, 350), (200, 37, 250) })
			{
				p.GolpearObjeto(2230, d);
				Assert.Equal((vida, vidaBase), (p.VidaDelArchivo(2230), p.EdificiosPorId[2181].Vida));
			}
		}

		// ROTATE 0x46 de la defensa (0x38c = FUN_0041ad18, 0x388 = FUN_0041acb0) (constantes_motor_pruebas.py rotate): la Rocket Batry sobre
		// el búnker 2326, sin blanco ni guerra, con la orden de girar (0x294 = FUN_0041ac42) a rumbo 12: un paso cada 4 ticks por el lado corto.
				// Datos: DUELO_CELDA=165,194 DUELO_SIN_BLANCO=1 DUELO_VARS_A=28:12 DUELO_PILA_A=0x46 VOLCAR=motor-pruebas/datos/duelos-mar/rocket-batry-rotate.json VOLCAR_TICKS=1,8,16,20 diferencial/prueba_duelo.py EXE 20 41 9
[ConRecursosFact]
		public void LaDefensaGiraConRotateComoElExe()
		{
			var (p, a, b) = PartidaDelExe.Duelo(41, 9, 165 | 194 << 8);
			a.Trabajos.Desenlazar(0);
			b.Trabajos.Desenlazar(0);
			p.Diplomacia[3 * 8 + 4] &= 0xfd;
			p.Diplomacia[4 * 8 + 3] &= 0xfd;
			a.Trabajos.Fijar(Logica.Unidades.TrabajosCombate.VariableRumbo, 12);
			a.Trabajos.Empujar(Logica.Unidades.TrabajosCombate.TrabajoGirar);
			DueloDelExe.Verificar(p, "rocket-batry-rotate");
		}
	}
}
