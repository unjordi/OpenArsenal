using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Campamento
{
	// DECISIONES de la IA de CPU (fases del consejero). El movimiento y el ataque los hace el motor; aquí solo QUÉ se elige.
	public static class Decisiones
	{
		// blancos de edificio de la rotonda (FUN_00423c25), por TIPO de edificio: fábrica (1), astillero (3), aeródromo (4) y tech (9) → A;
		// HQ, plataforma y mina (10–12) → NUNCA; el resto → su arma montada (slot 0x164) a A si la tiene, si no el edificio a B.
		public enum BlancoRotonda { Ninguno, A, B, ArmaMontadaA }

		public static BlancoRotonda ClasificarBlancoRotonda(int tipoEdificio, bool tieneArmaMontada) =>
			tipoEdificio is 1 or 3 or 4 or 9 ? BlancoRotonda.A
			: tipoEdificio is >= 10 and <= 12 ? BlancoRotonda.Ninguno
			: tieneArmaMontada ? BlancoRotonda.ArmaMontadaA : BlancoRotonda.B;
	}
}
