using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	public class SubmarineTests
	{
		// SUBMARINO A FLOTE (21) contra un PT Boat (27) en agua somera en (205, 40) (prueba_duelo.py con DUELO_EN=205,40 1500 21 27, medido
		// en el exe): su elección (FUN_0047036d) liga al barco en los enlaces 0 y 5 y pone "quiere bajar" (+0x30 |= 0x20000000); el ocio
		// (FUN_0047094b → Defend) lo REPOSICIONA hacia la primera celda de agua profunda de la espiral a tiro de torpedo (FUN_00470604: GoDest);
		// en el tick 110 llega a (205, 44) y se sumerge (el cambio de objeto 0x498 queda en frontera).
				// Datos: DUELO_CELDA=205,40 VOLCAR=motor-pruebas/datos/duelos-mar/submarine-a-flote.json VOLCAR_TICKS=50,109 diferencial/prueba_duelo.py EXE 109 21 27
[ConRecursosFact]
		public void ElSubmarinoAFloteVaAAguaProfundaComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(21, 27, 205 | 40 << 8);
			DueloDelExe.Verificar(p, "submarine-a-flote");
		}

		// SE SUMERGE (prueba_duelo.py con DUELO_EN=205,40 1500 21 27, medido en el exe): en el tick 110 el 21 cambia de objeto (FUN_0046fe6f)
		// a uno de tipo 44 con su mismo id, en la lista de sumergidos, en (205, 44), sprite 1128, contador 4 y +0x30 0x70010000; baja de a
		// 0x10 cada 6 ticks (FUN_00470a75) hasta 1160, avanza un píxel cada dos ticks (FUN_00470c72) y en el 145 llega y defiende (trabajo 10);
		// sin blanco cerca, sube y en el 589 emerge (otro cambio de objeto, a la lista de tierra).
				// Datos: DUELO_CELDA=205,40 VOLCAR=motor-pruebas/datos/duelos-mar/submarine-se-sumerge.json VOLCAR_TICKS=110,121,145,589 diferencial/prueba_duelo.py EXE 589 21 27
[ConRecursosFact]
		public void ElSubmarinoSeSumergeComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(21, 27, 205 | 40 << 8);
			DueloDelExe.Verificar(p, "submarine-se-sumerge");
		}

		// SUBMARINOS DEL ARCHIVO (prueba_partida_todos.py 3000, que también los corre): los 11 a flote (21, lista de tierra) y los 2 sumergidos
		// (44, lista 2) corren con su estado guardado (+0x70, +0x72 de FUN_0046fe00 y el vehículo +0x5c…+0x69 con su ruta +0x6c de FUN_0042c2ce). Medido en el exe a los 600 ticks:
		// celda, píxeles, banderas +0x30 y trabajo actual de cinco de ellos (patrullas 0x34; el 2234 en el 0x41).
		// el sonar del 1500 del archivo (FUN_0047012e con 0x49c = FUN_004700a3: un sumergido enemigo a ≤ 6 celdas, DAT_004b98d9) le pone
		// +0x30 |= 0x20000000; medido en el exe con prueba_partida_todos.py (sin perilla, 3000 iguales): con la re-ruta del bloqueo el 1500
		// sigue a flote (21) en el tick 1750 y sin esa bandera
				// Datos: VOLCAR_UNIDADES=motor-pruebas/datos/duelos-mar/submarinos-archivo.json VOLCAR_UNIDADES_TICKS=600,1750 diferencial/prueba_partida_todos.py EXE 1750 (la misma captura sirve a LosSubmarinosDelArchivoCorren: ids 2449, 2412, 2007, 2234 y 1500)
[ConRecursosFact]
		public void ElSonarDelSubmarinoDelArchivoComoElExe()
		{
			DueloDelExe.Verificar(PartidaDelExe.Cargar(), "submarinos-archivo", 1500);
		}

		// TORPEDO DE PROA del submarino mejorado (+0x30 & 0x8000; DUELO_EN=25,55 DUELO_BANDERAS_A=0x8000 prueba_duelo.py 1500 21 27): su
		// elección FUN_0047026d toma al PT Boat que queda DETRÁS (rumbo del blanco = reposo del lanzador) y el 0x33c (FUN_004701a0) lanza el
		// arma 0x15 en el tick 53 con la recarga +0x72 en 100; se sumerge en el 62 (otro objeto, tipo 44) y el torpedo (con la dispersión
		// del rand() del CRT que dejan los submarinos del archivo) termina en el 76 sin pegarle: el PT Boat sigue con 75.
				// Datos: DUELO_CELDA=25,55 DUELO_BANDERAS_A=0x8000 VOLCAR=motor-pruebas/datos/duelos-mar/submarine-mejorado-torpedo.json VOLCAR_TICKS=52,53,62,75,76 diferencial/prueba_duelo.py EXE 76 21 27
[ConRecursosFact]
		public void ElSubmarinoMejoradoLanzaElTorpedoDeProaComoElExe()
		{
			var (p, a, _) = PartidaDelExe.Duelo(21, 27, 25 | 55 << 8);
			a.Movil.Banderas |= (Movil.Estado)0x8000;
			DueloDelExe.Verificar(p, "submarine-mejorado-torpedo");
		}

		[ConRecursosFact]
		public void LosSubmarinosDelArchivoCorrenComoElExe()
		{
			var p = PartidaDelExe.Cargar();
			Assert.Equal(13, p.Unidades.Count(u => u.Tipo is 21 or 44));
			DueloDelExe.Verificar(p, "submarinos-archivo", 2449, 2412, 2007, 2234, 1500);
		}

		// MUERTE del SUMERGIDO (0x244 = FUN_00470a39(1) → FUN_00418b98(1)): cargas de profundidad (arma 38) sobre el sumergido 2432 del archivo
		// hasta matarlo; en el tick de su muerte sale el aviso de la muerte de su tipo (tabla +0x3e del 44 = 818, vida 3, en su celda +0x34),
		// y ninguno antes.
		[ConRecursosFact]
		public void ElSumergidoQueMuereAvisaComoElExe()
		{
			var (p, a, b) = PartidaDelExe.Duelo(9, 8, 154 | 167 << 8);
			var s = p.Cuerpo(2432);
			var (dueno, celda) = (s.Dueno, s.Movil.Celda);
			var antes = 0;
			for (var t = 0; t < 40 && p.Cuerpo(2432) is { Vida: > 0 }; t++)
			{
				p.Lanzar(a, 38, a.Movil.Px, a.Movil.Py, b.Movil.Px - 48, b.Movil.Py);
				p.Tick();
				if (p.Cuerpo(2432) is { Vida: > 0 })
					antes += p.AvisosDelTick.Count(x => x.Item1 == 818);
				else
					Assert.Contains((818, dueno, 3, celda, 0), p.AvisosDelTick);
			}

			Assert.False(p.Cuerpo(2432) is { Vida: > 0 });
			Assert.Equal(0, antes);
		}

		// GOLPE al SUMERGIDO del archivo (DUELO_EN=154,167 DUELO_PROYECTIL=21,-48,0 / 38,-48,0 … 9 8): el claro cae sobre el sumergido 2432 (no
		// ocupa celda) y el proyectil cae en su punto; solo los torpedos y la carga de profundidad (banderas & 8) recorren la lista de sumergidos.
		// Valores del exe: el torpedo de proa lo deja en 98 en el tick 3; la carga de profundidad en 118 en el tick 0.
		// Datos: DUELO_CELDA=154,167 DUELO_PROYECTIL=<arma>,-48,0 VOLCAR=motor-pruebas/datos/duelos-mar/torpedo-sumergido-<proa|carga>.json VOLCAR_TICKS=1,4 (proa) o 1 (carga) diferencial/prueba_duelo.py EXE <ticks> 9 8
		[ConRecursosTheory]
		[InlineData(21, "torpedo-sumergido-proa")]
		[InlineData(38, "torpedo-sumergido-carga")]
		public void ElTorpedoGolpeaAlSumergidoComoElExe(int arma, string archivo)
		{
			var (p, a, b) = PartidaDelExe.Duelo(9, 8, 154 | 167 << 8);
			p.Lanzar(a, arma, a.Movil.Px, a.Movil.Py, b.Movil.Px - 48, b.Movil.Py);
			DueloDelExe.Verificar(p, archivo, 2432);
		}
	}
}
