using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Puntuacion
{
	// DIFICULTAD de cada campamento (DAT_004c8758, "Level: …" = messages 305–311), recalculada en el recuento (FUN_0041108d):
	//  · razón[i] = (fuerza[i] + 1)·100 / (1 + Σ fuerza de los que están en GUERRA con i); fuerza = DAT_004c8760 (Σ slot 0x10c de sus
	//    unidades móviles).
	//  · índice[i] = (1 + Σ razón de los que están en guerra con i)·100 / (razón[i] + 1) → nivel: < 16 → 0 Too Easy · < 31 → 1 ·
	//    < 61 → 2 · < 201 → 3 Not Easy · < 401 → 4 · < 801 → 5 · si no → 6 Too Hard.
	//  · al jugador local: nivel < 3 y más fácil que antes → 0x36e el aviso de parar la producción; llega a 6 → 0x36d "You cannot win" (vida 300).
	// MULTIPLICADOR de un evento de puntos (FUN_00462779): 7 en modo entrenador; matar una unidad ARMADA (categoría 5, bitset DAT_004c8cb8
	// de ~FUN_0041b3d6) con nivel > 3 y sin haber agredido a nadie (FUN_00413006: bit 0x4 de la matriz) → su nivel; si no → 3.
	public static class Dificultad
	{
		// PUESTO por poder (FUN_00410ff6, en el recuento tras FUN_0041108d → +4 del registro 0x4c8758): los 8 campamentos en orden
		// ASCENDENTE de fuerza (cada uno entra antes del primero con fuerza ≥ la suya) y se numeran hacia abajo: el más fuerte = 1, el más
		// débil = n. Empate: gana (puesto menor) el de índice MENOR.
		public static int[] Puestos(IReadOnlyList<int> fuerza)
		{
			var orden = new List<int>();
			for (var i = 0; i < fuerza.Count; i++)
			{
				var k = orden.FindIndex(j => (uint)fuerza[i] <= (uint)fuerza[j]);
				orden.Insert(k < 0 ? orden.Count : k, i);
			}

			var puesto = new int[fuerza.Count];
			for (var k = 0; k < orden.Count; k++)
				puesto[orden[k]] = orden.Count - k;
			return puesto;
		}

		public static int[] Niveles(IReadOnlyList<int> fuerza, Func<int, int, bool> enGuerra)
		{
			var n = fuerza.Count;
			var razon = new int[n];
			for (var i = 0; i < n; i++)
			{
				var suma = 1;
				for (var j = 0; j < n; j++)
					if (enGuerra(i, j))
						suma += fuerza[j];
				razon[i] = (fuerza[i] + 1) * 100 / suma;
			}

			var nivel = new int[n];
			for (var i = 0; i < n; i++)
			{
				var suma = 1;
				for (var j = 0; j < n; j++)
					if (enGuerra(i, j))
						suma += razon[j];
				var v = suma * 100 / (razon[i] + 1);
				nivel[i] = v >= 801 ? 6 : v >= 401 ? 5 : v >= 201 ? 4 : v >= 61 ? 3 : v >= 31 ? 2 : v > 15 ? 1 : 0;
			}

			return nivel;
		}
	}
}
