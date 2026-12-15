using System.Collections.Generic;

namespace OpenArsenal.Logica.Voz
{
	// ACUSE DE LOS OPERARIOS al ordenar (conjuntos armados por ~FUN_0041b3d6, verificados en el código máquina; ids de speech.eng − 100):
	//  · edificio (vslot 0x2e0 = FUN_0040b97c, lo llama el menú de producción FUN_00456abf): SOLO del jugador local. Con producción
	//    elegida → clip del conjunto de la tabla de edificios +0x22; si se QUITÓ la producción → el de +0x26, pero solo si lo pagado (var 9)
	//    no llega a la mitad de los pasos (var 10 >> 1 > var 9).
	//  · HQ (vslot 0x2e0 de Base = FUN_00461e5a): al ordenar la investigación i (< 39), clip del conjunto de la tabla 0x4c3830 +8.
	//  · el clip sale AL AZAR del conjunto (FUN_0046b234 → FUN_00454340).
	public static class Acuses
	{
		// 0x4c8378 / 0x4c8398 (fábrica, astillero, búnker) · 0x4c8390 / 0x4c8368 (aeródromo, rotonde, tech-center)
		static readonly int[] MecaOrden = { 290, 291, 292, 293, 294, 295 }, MecaAborta = { 296, 297 };
		static readonly int[] TechOrden = { 299, 300, 301, 302, 303, 304 }, TechAborta = { 305, 306 };

		// tabla de edificios: 1 fábrica, 3 astillero, 6 búnker · 4 aeródromo, 8 rotonde, 9 tech-center
		public static int[] Edificio(int tipo, bool produciendo, int pagados, int pasos)
		{
			var (orden, aborta) = tipo is 1 or 3 or 6 ? (MecaOrden, MecaAborta) : tipo is 4 or 8 or 9 ? (TechOrden, TechAborta) : (null, null);
			if (orden == null)
				return null;
			if (produciendo)
				return orden;
			return (pasos >> 1) > pagados ? aborta : null;
		}

		// 0x4d40d8 sci a1–a3 · 0x4d40e0 sci b1–b5 · 0x4d40e8 = 311–318 (el bucle arranca en esi = 0x137: b1…c5) · 0x4d40f0 sci d1–d3
		static readonly int[] SciA = { 308, 309, 310 }, SciB = { 311, 312, 313, 314 }, SciBC = { 311, 312, 313, 314, 315, 316, 317, 318 },
			SciD = { 319, 320, 321 };

		static readonly Dictionary<int, int[]> PorInvestigacion = new();

		static Acuses()
		{
			foreach (var i in new[] { 0, 1, 2, 3, 4, 5, 6, 18, 34 }) PorInvestigacion[i] = SciA;
			foreach (var i in new[] { 7, 8, 9, 10, 11, 13, 14, 16, 17, 19, 20, 21, 22, 36, 37 }) PorInvestigacion[i] = SciB;
			foreach (var i in new[] { 12, 15, 23, 24, 25, 26, 27, 29, 35, 38 }) PorInvestigacion[i] = SciBC;
			foreach (var i in new[] { 28, 30, 31, 32, 33 }) PorInvestigacion[i] = SciD;
		}

		public static int[] Investigacion(int i) => i >= 0 && i < 39 && PorInvestigacion.TryGetValue(i, out var c) ? c : null;
	}
}
