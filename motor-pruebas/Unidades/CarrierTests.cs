using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	public class CarrierTests
	{
		// PORTAAVIONES vacío (26; DUELO_EN=205,40 prueba_duelo.py 1500 26 27): nace con +0x30 = 0x40 (sin aviones); su 0x380 (FUN_0046658e)
		// sin lanzamiento en curso pone la palabra 0x80 y corre el tick de tierra; su ocio (0x398 → 0x47c) llama a su 0x48c (FUN_00466966),
		// que suelta el enlace 0 y, sin aviones, no busca: queda ocioso (+0x33 |= 2) desde el tick 1 y no se mueve en 400 ticks.
				// Datos: DUELO_CELDA=205,40 VOLCAR=motor-pruebas/datos/duelos-mar/carrier-vacio.json VOLCAR_TICKS=1,100,400 diferencial/prueba_duelo.py EXE 400 26 27
[ConRecursosFact]
		public void ElPortaavionesVacioQuedaOciosoComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(26, 27, 205 | 40 << 8);
			DueloDelExe.Verificar(p, "carrier-vacio");
		}

		// Atacar con el portaaviones 2281 (diferencial: CORREN=2281 ORDEN=5,0xe,2281,1147): la 0xe deja el trabajo 0x1c, que en el
		// portaaviones es su 0x420 (FUN_004668f4): con la casa 1147 fuera de tiro empuja CloseObj 7 hacia ella (enlace 3). CloseObj mide desde
		// el destino +0x5e. Valores del exe en el tick 400.
				// Datos: CORREN=2281 ORDEN=5,0xe,2281,1147 VOLCAR_UNIDADES=motor-pruebas/datos/duelos-mar/carrier-orden.json VOLCAR_UNIDADES_TICKS=400 diferencial/prueba_partida_todos.py EXE 400
[ConRecursosFact]
		public void ElPortaavionesSeAcercaASuBlancoComoElExe()
		{
			var p = PartidaDelExe.ConOrden(q => q.OrdenSobre(0xe, q.PorId(2281), q.PorId(1147)), new uint[] { 2281 });
			DueloDelExe.Verificar(p, "carrier-orden", 2281);
		}
	}
}
