using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// EXPLORADOR (jeep, tipo 4, vslot 0x328 = FUN_004731b5): cada 5 ticks (contador +0x4f recargado a 4) revisa el ANILLO de radio 6 de
	// la espiral (índices 121–168 = borde del cuadrado 13 × 13, registro 0x4c988e); el primer objeto enemigo ARMADO que encuentra pasa a su
	// enlace 5 y se avista para su campamento (FUN_00422fa2). Solo el primero: corta ahí.
	public static class Explorador
	{
		public const int Recarga = 4, Desde = 121, Hasta = 168;

		public static bool Toca(ref int contador)
		{
			if (contador != 0) { contador--; return false; }
			contador = Recarga;
			return true;
		}

		// PATRULLA DEL JEEP (FUN_00473263, vslot 0x2b4 = trabajo Patrol): sin enemigo avistado (enlace 5) y sin poco combustible (vslot
		// 0x9c) avanza (0x3dc); si el avance devuelve ≤ 1 (llegó o no puede), para (0x39c) y toma el siguiente punto del círculo de radio 8
		// como meta (vslot 0x2b8 = TrabajosCombate.PuntoEnCirculo). Con enemigo avistado lo anuncia (voz 10 por cercanía, vslot 0x27c) y,
		// con él o sin combustible, para y saca el trabajo.
		public const int RadioPatrulla = 8, VozAvistado = 10;
		public enum Patrulla { Avanza, SiguientePunto, Termina }
		public static Patrulla PatrullaJeep(bool avistado, bool pocoCombustible, Func<int> avanzar, Action avisar)
		{
			if (!avistado && !pocoCombustible)
				return (byte)avanzar() > 1 ? Patrulla.Avanza : Patrulla.SiguientePunto;
			if (avistado)
				avisar();
			return Patrulla.Termina;
		}

		public static T Avistar<T>(Func<int, T> objetoEnIndice, Func<T, bool> enemigo, Func<T, bool> armado) where T : class
		{
			for (var i = Desde; i <= Hasta; i++)
			{
				var o = objetoEnIndice(i);
				if (o != null && enemigo(o) && armado(o))
					return o;
			}

			return null;
		}
	}
}
