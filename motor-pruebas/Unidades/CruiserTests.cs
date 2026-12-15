using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	public class CruiserTests
	{
		// CRUCEROS (23) en las mismas celdas (prueba_duelo.py 1500 23 23: 1500 ticks iguales): tiro 0x31c = FUN_00467a84 (recargas, torreta
		// 0x49c = Logica.TorretaBarco, lanzador 0x4a8 = FUN_00467c33), dos proyectiles del arma 0xe por disparo (0x330 = FUN_00468633) y el
		// barrido 0x328 = FUN_00467a6d (el común + la adquisición del misil, que sin aviones a alcance deja la espera +0x75 en 252). El que
		// muere no deja cráter (0x2c de los barcos = 0 → efecto 0x24).
		// Datos: DUELO_CELDA=13,8 VOLCAR=motor-pruebas/datos/duelos-mar/cruiser-duelo.json VOLCAR_TICKS=100,200,300,400,500,600,700,800,842,900 diferencial/prueba_duelo.py EXE 900 23 23
		[ConRecursosFact]
		public void LosCrucerosSeDisparanComoElExe()
		{
			var (p, a, b) = PartidaDelExe.Duelo(23, 23);
			DueloDelExe.Verificar(p, "cruiser-duelo");
			Assert.Equal((false, true), (p.Unidades.Contains(a), p.Unidades.Contains(b)));   // el de (13, 8) muere en el tick 842
		}

		// MISIL DEL CRUCERO al avión en vuelo (prueba_duelo.py con DUELO_EN=8,195 1500 23 9): su búsqueda en la lista de vuelo pone al 1210 en
		// el enlace 1, el lanzador (+0x72) se alinea y el 0x4ac = FUN_00468809 lo dispara (arma 5, puntería adelantada FUN_004069fe, recarga
		// +0x74 = 10): el primero en el tick 23, luego cada 10 ticks; el avión pierde vida (32 en el tick 50, 11 en el 150).
		// Datos: DUELO_CELDA=8,195 VOLCAR=motor-pruebas/datos/duelos-mar/cruiser-misiles-avion.json VOLCAR_TICKS=23,50,150 diferencial/prueba_duelo.py EXE 150 23 9
		[ConRecursosFact]
		public void ElCruceroLanzaMisilesAlAvionComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(23, 9, 8 | 195 << 8);
			DueloDelExe.Verificar(p, "cruiser-misiles-avion");
		}

		// CRUCERO MEJORADO (+0x30 & 0x8000; prueba_duelo.py con DUELO_BANDERAS_A=0x8000 1500 23 9): su 0x330 dispara RÁFAGAS (0x340 =
		// FUN_0041a1bc, arma 0x18, boca DAT_004c4640 girada por la torreta): con la recarga +0x54 en 0 la pone en 100 y saca un tiro por cañón
		// cada 5 ticks (2 por cañón), el segundo cañón 2 ticks después: tiros en los ticks 35, 37, 40 y 42.
		// Datos: DUELO_CELDA=13,8 DUELO_BANDERAS_A=0x8000 VOLCAR=motor-pruebas/datos/duelos-mar/cruiser-mejorado-rafagas.json VOLCAR_TICKS=35,37,40,42 diferencial/prueba_duelo.py EXE 42 23 9
		[ConRecursosFact]
		public void ElCruceroMejoradoDisparaRafagasComoElExe()
		{
			var (p, a, _) = PartidaDelExe.Duelo(23, 9);
			a.Movil.Banderas |= (Movil.Estado)0x8000;
			DueloDelExe.Verificar(p, "cruiser-mejorado-rafagas");
		}
	}
}
