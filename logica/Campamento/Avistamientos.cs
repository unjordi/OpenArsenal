using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Campamento
{
	// Registro de avistamientos del campamento (lista +0x4c del objeto campamento, ~FUN_0042323d): el Motor guarda la lista y
	// esta clase solo aplica la purga que corre al empezar cada fase del consejero.
	public static class Avistamientos<T>
	{
		/// <summary>FUN_004230c4: quita de la lista lo que ya no es enemigo.</summary>
		public static void Purgar(List<T> lista, Func<T, bool> sigueEnemigo) => lista.RemoveAll(u => !sigueEnemigo(u));
	}
}
