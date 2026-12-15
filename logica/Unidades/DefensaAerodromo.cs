using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// DEFENSA AÉREA DEL AERÓDROMO.
	//  · Blancos del aeródromo (vslot 0x160 = FUN_00455549, desde su tick ~FUN_0040dd74): recorre en orden los AVISTADOS de su campamento
	//    (lista +0x4c) midiendo Chebyshev (FUN_0043121b) a su centro (vslot 0xbc). Aéreo (vslot 0x38): se queda con él si está más cerca
	//    que el mejor (empieza en 25) o si está a < 50 y su blanco (enlace 3) es del dueño del aeródromo y está a < 20 del aeródromo. De
	//    tierra: el más cercano bajo 15 (30 si el dueño es la CPU, vslot 0xe8). El aéreo elegido pasa al enlace 0x10 y SALE de los
	//    avistados; si no hubo, el 0x10 actual se suelta si está a más del mejor (25). Igual el de tierra con el enlace 0. El enlace 0x17
	//    del aeródromo se suelta si está a más de 15.
	//  · Cazas posados (vslot 0x4d4 = FUN_00404717, solo si vslot 0x498; Fighter/NavyFighter/SuperFighter/JetFighter): el primero de
	//    — enlace 0x10 del aeródromo · su 0x17 a < 15 del aeródromo · el 0x17 propio a < 15 del avión · el 0 del aeródromo a < 15 del
	//    aeródromo · el 5 propio a < 10 del avión — despega (0x1ac) y va a él (0x2f4).
	//  · Bombardero táctico posado (FUN_00404836): el 0 del aeródromo · su 5 a < 15 del avión · el 5 propio a < 15 · el 0x10 del
	//    aeródromo a < 15 del aeródromo · el 0x17 propio a < 10.
	public static class DefensaAerodromo
	{
		public const int RadioAereo = 25, RadioAereoApoyo = 50, RadioApoyo = 20, RadioTierra = 15, RadioTierraCpu = 30, RadioEnlace17 = 15;

		public sealed class Enlaces<T> where T : class
		{
			public T E0, E5, E10, E17;
		}

		// devuelve los que salen de los avistados (el aéreo y el de tierra elegidos, en ese orden)
		public static List<T> Blancos<T>(IEnumerable<T> avistados, Enlaces<T> aerodromo, bool cpu, Func<T, int> distancia, Func<T, bool> aereo,
			Func<T, bool> atacaLoPropioCerca) where T : class
		{
			int mejorAire = RadioAereo, mejorTierra = cpu ? RadioTierraCpu : RadioTierra;
			T aire = null, tierra = null;
			foreach (var u in avistados)
			{
				var d = distancia(u);
				if (!aereo(u))
				{
					if (d < mejorTierra) { mejorTierra = d; tierra = u; }
				}
				else if (d < mejorAire || (d < RadioAereoApoyo && atacaLoPropioCerca(u)))
				{
					mejorAire = d;
					aire = u;
				}
			}

			var salen = new List<T>();
			if (aire != null)
			{
				aerodromo.E10 = aire;
				salen.Add(aire);
			}
			else if (aerodromo.E10 != null && distancia(aerodromo.E10) > mejorAire)
				aerodromo.E10 = null;

			if (tierra != null)
			{
				aerodromo.E0 = tierra;
				salen.Add(tierra);
			}
			else if (aerodromo.E0 != null && distancia(aerodromo.E0) > mejorTierra)
				aerodromo.E0 = null;

			if (aerodromo.E17 != null && distancia(aerodromo.E17) > RadioEnlace17)
				aerodromo.E17 = null;
			return salen;
		}

		// distAerodromo = Chebyshev al centro del aeródromo; distAvion = a la celda del avión
		public static T Caza<T>(Enlaces<T> aerodromo, Enlaces<T> propio, Func<T, int> distAerodromo, Func<T, int> distAvion) where T : class
		{
			if (aerodromo.E10 != null) return aerodromo.E10;
			if (aerodromo.E17 != null && distAerodromo(aerodromo.E17) < 15) return aerodromo.E17;
			if (propio.E17 != null && distAvion(propio.E17) < 15) return propio.E17;
			if (aerodromo.E0 != null && distAerodromo(aerodromo.E0) < 15) return aerodromo.E0;
			if (propio.E5 != null && distAvion(propio.E5) < 10) return propio.E5;
			return null;
		}

		public static T Tactico<T>(Enlaces<T> aerodromo, Enlaces<T> propio, Func<T, int> distAerodromo, Func<T, int> distAvion) where T : class
		{
			if (aerodromo.E0 != null) return aerodromo.E0;
			if (aerodromo.E5 != null && distAvion(aerodromo.E5) < 15) return aerodromo.E5;
			if (propio.E5 != null && distAvion(propio.E5) < 15) return propio.E5;
			if (aerodromo.E10 != null && distAerodromo(aerodromo.E10) < 15) return aerodromo.E10;
			if (propio.E17 != null && distAvion(propio.E17) < 10) return propio.E17;
			return null;
		}
	}
}
