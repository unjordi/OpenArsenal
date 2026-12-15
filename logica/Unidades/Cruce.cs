using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// MEJOR CRUCE POR MAR (FUN_0042d4f1): entre las rutas navales del escenario (a, b) del campamento de origen, la de menor costo total
	// tierra(desde → subida) + mar(subida → bajada) + tierra(bajada → hasta). Se sube por a si `desde` conecta por tierra con a (sentido 1)
	// y si no por b (sentido 0). null si ninguna ruta sirve.
	public static class Cruce
	{
		public static (TP Subida, TP Bajada, bool Sentido)? Mejor<TP>(IEnumerable<(TP A, TP B)> rutas, TP desde, TP hasta,
			Func<TP, TP, bool> conectaPorTierra, Func<TP, TP, int?> costoTierra, Func<TP, TP, int?> costoMar)
		{
			(TP, TP, bool)? mejor = null;
			var tope = 0x7fff;
			foreach (var (a, b) in rutas)
			{
				TP sube, baja;
				bool sentido;
				if (conectaPorTierra(desde, a)) { sube = a; baja = b; sentido = true; }
				else if (conectaPorTierra(desde, b)) { sube = b; baja = a; sentido = false; }
				else continue;
				var ida = costoTierra(desde, sube);
				var llegada = costoTierra(baja, hasta);
				var mar = costoMar(sube, baja);
				if (!ida.HasValue || !llegada.HasValue || !mar.HasValue)
					continue;
				var total = ida.Value + llegada.Value + mar.Value;
				if (total < tope)
				{
					tope = total;
					mejor = (sube, baja, sentido);
				}
			}

			return mejor;
		}
	}
}
