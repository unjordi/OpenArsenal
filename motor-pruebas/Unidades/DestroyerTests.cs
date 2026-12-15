using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	public class DestroyerTests
	{
		// DESTRUCTORES (22) en las mismas celdas (prueba_duelo.py 1500 22 22: iguales): el tiro de los barcos con el lanzador (0x4a8) y la
		// carga de profundidad (FUN_00467ec7, sin sumergidos no suelta), el disparo 0x330 = FUN_00467f9e (la 0x33c desde la unidad + su cañón
		// 0x4c459c), el barrido con el sonar (FUN_0046828a) y su despacho FUN_004683d4.
		// Datos: DUELO_CELDA=13,8 VOLCAR=motor-pruebas/datos/duelos-mar/destroyer-duelo.json VOLCAR_TICKS=100,300,500,700,900,1100,1300,1500 diferencial/prueba_duelo.py EXE 1500 22 22
		[ConRecursosFact]
		public void LosDestructoresSeDisparanComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(22, 22);
			DueloDelExe.Verificar(p, "destroyer-duelo");
		}

		// DESTRUCTOR contra el SUBMARINO sumergido 2432 del archivo (dueño 7; prueba_duelo.py con DUELO_EN=154,167 DUELO_DUENOS=2,3 1500 22 9):
		// el sonar lo pone en el 0x18, la búsqueda lo DEFIENDE y, por ser sumergido, empuja la PERSECUCIÓN (trabajo 9 = FUN_00468139): en su
		// misma celda lo liga al enlace 2 y la carga de profundidad (FUN_00467ec7, arma 0x26, recarga +0x78 = 15) cae 12 px detrás cada 16
		// ticks desde el 36. El 2432 corre (submarino del archivo): en el tick 200 sigue sumergido con 48 de vida y en el 300 ha emergido (46).
		// Datos: DUELO_CELDA=154,167 DUELO_DUENOS=2,3 VOLCAR=motor-pruebas/datos/duelos-mar/destroyer-persigue-submarino.json VOLCAR_TICKS=36,50,200,300 diferencial/prueba_duelo.py EXE 300 22 9
		[ConRecursosFact]
		public void ElDestructorPersigueAlSubmarinoComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(22, 9, 154 | 167 << 8, 2, 3);
			DueloDelExe.Verificar(p, "destroyer-persigue-submarino", 2432);
		}
	}
}
