using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Campamento
{
	// Tablas y fórmulas de la IA de CPU (fases del consejero, ~FUN_00426757).
	public static class IA
	{
		// FUN_00423277: la comparación de fuerzas según la CAUTELA (registro +0x3d): BOLD → propia ×3 y amenaza ×2 · CAUTIOUS → propia ×3 y
		// amenaza ×4 · WISE → sin cambio
		public static (int Propia, int Amenaza) EscalarFuerzas(int cautela, int propia, int amenaza) =>
			cautela == 0 ? (propia * 3, amenaza * 2) : cautela == 2 ? (propia * 3, amenaza * 4) : (propia, amenaza);

		// FASE 1, ELEGIR QUÉ PRODUCIR (FUN_0040b5be, fábrica ociosa). 1) CANDIDATOS: en orden de tipo, cada tipo PERMITIDO Y ASEQUIBLE (~FUN_0040ae3a: Asequibilidad.Asequible)
		// reemplaza a la PRIMERA entrada de su misma clase (tabla de unidades byte +0) con menos fuego (+0xe); si ninguna, se AGREGA (aunque
		// ya haya otra de su clase con igual o más fuego), hasta 20 entradas.
		public static List<(int Tipo, int Clase)> CandidatosProduccion(IEnumerable<(int Tipo, int Clase, int Fuego)> permitidos)
		{
			var lista = new List<(int Tipo, int Clase, int Fuego)>();
			foreach (var t in permitidos)
			{
				var j = lista.FindIndex(e => e.Clase == t.Clase && e.Fuego < t.Fuego);
				if (j >= 0)
					lista[j] = t;
				else if (lista.Count < 20)
					lista.Add(t);
			}

			return lista.Select(e => (e.Tipo, e.Clase)).ToList();
		}

		// 2) SORTEO: por cada grupo alcanzable (≤ 50) que QUIERE algo (FUN_00426e69: un cupo con actual < alto de la clase de algún candidato)
		// y cada candidato: k = fábricas alcanzables del MISMO tipo de fábrica que ya producen ESE tipo; bolsa del mínimo += (mínimo − actual
		// − k), ×2 si es positivo y el tipo es 0, 1 o 19; bolsa del alto += (alto − actual − k) (el mínimo si el grupo lo fuerza, +0x33 & 4)
		// (FUN_00426e10, primera entrada de cupo de la clase). Bolsas de 100 entradas (FUN_00409d4d/FUN_0045430a: el tipo repetido tantas
		// veces como su peso > 0). Se sortea en la del mínimo; vacía → la del alto; ambas vacías → nada (FUN_004542d8/FUN_00454340).
		public static int? ElegirProduccion(IReadOnlyList<(int Tipo, int Clase)> candidatos,
			IEnumerable<(IReadOnlyList<(int Clase, int Alto, int Min, int Actual)> Cupos, bool ForzarMin)> grupos, Func<int, int> enCursoDelTipo, IAzar azar)
		{
			var min = new List<int>();
			var alto = new List<int>();
			void Agregar(List<int> bolsa, int tipo, int peso)
			{
				for (; peso > 0 && bolsa.Count < 100; peso--)
					bolsa.Add(tipo);
			}

			int Demanda(IReadOnlyList<(int Clase, int Alto, int Min, int Actual)> cupos, int clase, bool usarAlto)
			{
				foreach (var c in cupos.Take(10))
				{
					if (c.Clase == 0)
						return 0;
					if (c.Clase == clase)
						return (usarAlto ? c.Alto : c.Min) - c.Actual;
				}

				return 0;
			}

			foreach (var (cupos, forzar) in grupos)
			{
				if (!cupos.Take(10).TakeWhile(c => c.Clase != 0).Any(c => c.Actual < c.Alto && candidatos.Any(t => t.Clase == c.Clase)))
					continue;
				foreach (var (tipo, clase) in candidatos)
				{
					var k = enCursoDelTipo(tipo);
					var m = Demanda(cupos, clase, false) - k;
					if (m > 0 && (tipo < 2 || tipo == 0x13))
						m *= 2;
					Agregar(min, tipo, m);
					Agregar(alto, tipo, Demanda(cupos, clase, !forzar) - k);
				}
			}

			var bolsa = min.Count > 0 ? min : alto.Count > 0 ? alto : null;
			return bolsa == null ? null : bolsa[azar.Siguiente(bolsa.Count)];
		}

		// próxima incursión aérea (~FUN_00423f06): intervalo por fuerza aérea y combustible (recurso 2), + azar ~FUN_00471b0f(intervalo) = 0..intervalo−1
		public static int ProximoAereo(int n, int combustible, Func<int, int> azar)
		{
			var i = n < 3 || combustible < 5000 ? 600 : n < 5 || combustible < 10000 ? 480 : n < 9 || combustible < 20000 ? 360
				: n < 17 || combustible < 50000 ? 240 : 120;
			return i + azar(i);
		}
	}
}
