using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Campamento
{
	// AVIONES NAVALES DEL GRUPO DEL ASTILLERO (FUN_00427283, tick del Squad, categoría 3).
	//  · n = portaaviones (clase 0x12) que cuenta el cupo del grupo (FUN_00426eca, byte +3 del cupo). Con n > 0 pide para los cazas
	//    navales (clase 0x1f) y los bombarderos navales (clase 0x21) alto = 4n, mínimo = 2n (FUN_00426de2); con n = 0 no toca nada.
	//  · Recorre la lista global de unidades: las propias del grupo (enlace 0x12) que son portaaviones con menos de 8 a bordo
	//    (vslot 0x108 = ~FUN_004190b4) van a una lista; los cazas/bombarderos navales, a otra. Empareja EN ORDEN, uno a uno, hasta que
	//    una se acabe: el avión recibe (vslot 0x2a4 = ~FUN_00418ff0) la orden de posarse en su portaaviones — si está libre (vslot 0x1ac:
	//    no en +0x32 & 0x6040) va a posarse en él (vslot 0x2a0: enlace 4, trabajos 3 + 0x16) y acusa (0x280(0)).
	public static class Portaaviones
	{
		public const int ClasePortaaviones = 0x12, ClaseCazaNaval = 0x1f, ClaseBombarderoNaval = 0x21, Plazas = 8;

		public static (int Alto, int Min)? CupoAviones(int portaavionesDelGrupo) =>
			portaavionesDelGrupo == 0 ? null : (4 * portaavionesDelGrupo, 2 * portaavionesDelGrupo);

		public static bool EsAvionNaval(int clase) => clase == ClaseCazaNaval || clase == ClaseBombarderoNaval;

		// `unidades` = las del grupo, en el orden de la lista global. Devuelve (avión, portaaviones) a los que se da la orden.
		public static List<(T Avion, T Portaaviones)> Emparejar<T>(IEnumerable<T> unidades, Func<T, int> clase, Func<T, int> aBordo)
		{
			var lista = unidades.ToList();
			var porta = lista.Where(u => clase(u) == ClasePortaaviones && aBordo(u) < Plazas).ToList();
			var aviones = lista.Where(u => EsAvionNaval(clase(u))).ToList();
			return aviones.Zip(porta, (a, p) => (a, p)).ToList();
		}
	}
}
