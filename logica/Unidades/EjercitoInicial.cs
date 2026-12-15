using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Unidades
{
	// EJÉRCITO INICIAL POR RANGO (docs/diseno-juego.md §Rangos). Tabla 0x4c3b4c (docs/tabla-ejercito-rango.csv): por rango 0–20 niveles
	// mínimos (defensivo; el ofensivo solo para tipos ≥ 5 = armadas) y pares tipo/cantidad. La lista del perfil .apf (lista 0x4d40cc) es el
	// ejército que despliega FUN_0044f117: "tipo:nivel_of:nivel_def:nombre …".
	public static class EjercitoInicial
	{
		public sealed class Plantilla
		{
			public int NivelDef, NivelOf;
			public List<(string Actor, int Cantidad)> Unidades = new List<(string, int)>();
		}


		// "tipo:nivel_of:nivel_def:nombre …" (entradas mal formadas se saltan)
		public static List<(int Tipo, int NivelOf, int NivelDef, int Nombre)> LeerLista(string texto) =>
			(texto ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':')).Where(x => x.Length == 4)
				.Select(x => (int.Parse(x[0]), int.Parse(x[1]), int.Parse(x[2]), int.Parse(x[3]))).ToList();

		// GUARDAR VETERANOS al salir de la partida (FUN_0046523b; la lista del perfil se vacía antes, y con rango 0 queda vacía): por cada
		// par (tipo, cantidad) de la plantilla de su rango y cada unidad, entre las PROPIAS VIVAS de ese tipo elige la de mayor suma
		// of + def (≥ los mínimos; el empate lo gana la última) y la retira (no se reusa); guarda su tipo, niveles y nombre — nombre nuevo
		// (~FUN_0044331a) si no hay ninguna o el suyo es 0 o fuera de la base de nombres de la nación. Sin ninguna, quedan los mínimos.
		public static List<(int Tipo, int NivelOf, int NivelDef, int Nombre)> GuardarVeteranos<T>(int rango,
			IEnumerable<(int Tipo, int Cantidad)> plantilla, int nivelDef, int nivelOfArmadas, List<T> vivos, Func<T, int> tipo,
			Func<T, int> nivelOf, Func<T, int> nivelDefDe, Func<T, int> nombre, int totalNombres, Func<int> nombreNuevo) where T : class
		{
			var r = new List<(int, int, int, int)>();
			if (rango == 0)
				return r;
			foreach (var (t, n) in plantilla)
				for (var k = 0; k < n; k++)
				{
					int of = t < 5 ? 0 : nivelOfArmadas, def = nivelDef;
					T mejor = null;
					foreach (var u in vivos)
						if (tipo(u) == t && of + def <= nivelOf(u) + nivelDefDe(u))
						{
							of = nivelOf(u);
							def = nivelDefDe(u);
							mejor = u;
						}
					int nom;
					if (mejor == null)
						nom = nombreNuevo();
					else
					{
						vivos.Remove(mejor);
						nom = nombre(mejor);
						if (nom == 0 || nom >= totalNombres)
							nom = nombreNuevo();
					}
					r.Add((t, of, def, nom));
				}
			return r;
		}


		// DESPLIEGUE LOCAL (FUN_0044f203; la partida en red usa FUN_0044f117): para cada uno de los 8 campamentos activos (registro 0x4c84b8:
		// los dos primeros bytes ≠ 0), su ejército del rango (+0x48 del registro; FUN_004653ba expande los pares tipo/cantidad de la tabla
		// 0x4c3b4c en orden) se reparte por la espiral (0x4c9978, posiciones 0..0x3c0) alrededor de la celda de su HQ (0x4c83d4 + i·0x20):
		// cada celda con tile transitable por tierra (conjunto 0x4c8d58) y sin ocupante recibe la SIGUIENTE unidad de la lista; las que no
		// caben se pierden. Cada unidad nace con nombre nuevo (FUN_0044331a), nivel defensivo (+0x51) y, si es armada, el ofensivo (+0x1e).
		public const int PosicionesEspiral = 0x3c1;
		public static List<(int Tipo, int X, int Y)> Repartir(IReadOnlyList<int> tipos, Func<int, (int X, int Y)> celdaEspiral,
			Func<int, int, bool> transitable, Func<int, int, bool> libre)
		{
			var r = new List<(int, int, int)>();
			var usadas = new HashSet<(int, int)>();
			for (var k = 0; k < PosicionesEspiral && r.Count < tipos.Count; k++)
			{
				var (x, y) = celdaEspiral(k);
				if (transitable(x, y) && libre(x, y) && usadas.Add((x, y)))
					r.Add((tipos[r.Count], x, y));
			}

			return r;
		}

	}
}
