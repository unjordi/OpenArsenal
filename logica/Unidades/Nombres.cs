using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Unidades
{
	// NOMBRES PROPIOS de las unidades (docs/formatos.md §Nombres de unidades).
	//  · BasesNombres.Leer (FUN_004434bc) carga los *.nam: línea 2 = nacionalidad, luego un nombre por línea.
	//  · pool por nacionalidad FUN_00443292 = índices 1…n−1 (el 0 = "sin nombre": el PRIMER nombre de cada lista nunca sale); FUN_0044331a
	//    saca uno AL AZAR y lo quita (sin repetir hasta agotar, luego se rellena); FUN_00443356 quita uno ya usado.
	//  · base del jugador: registro +5 si está fijado; si no, FUN_00443250 = el encabezado que empata en 14 caracteres (0 si ninguno).
	public sealed class Nombres
	{
		readonly List<(string Nac, string[] Lista)> bases;
		readonly Dictionary<int, List<int>> pools = new Dictionary<int, List<int>>();

		public Nombres(IEnumerable<(string Nac, string[] Lista)> bases) { this.bases = bases.ToList(); }

		public int Cantidad => bases.Count;

		static string Cabeza(string s) => s.Length > 14 ? s.Substring(0, 14) : s;

		public int Indice(string nacionalidad)
		{
			var k = Cabeza(nacionalidad ?? "");
			for (var i = 0; i < bases.Count; i++)
				if (Cabeza(bases[i].Nac) == k)
					return i;
			return bases.Count > 0 ? 0 : -1;
		}


		List<int> Pool(int nac)
		{
			if (!pools.TryGetValue(nac, out var p) || p.Count == 0)
				pools[nac] = p = Enumerable.Range(1, Math.Max(0, bases[nac].Lista.Length - 1)).ToList();
			return p;
		}

		// al crear la unidad, FUN_00454ace: edificio (vslot 0x40) → índice 0; si no, Sacar del pool de la nacionalidad del dueño
		public int Sacar(int nac, IAzar azar)
		{
			if (nac < 0 || nac >= bases.Count)
				return 0;
			var p = Pool(nac);
			if (p.Count == 0)
				return 0;
			var k = azar.Siguiente(p.Count);
			var v = p[k];
			p.RemoveAt(k);
			return v;
		}

		// AL CARGAR una partida (FUN_0044f05a, por cada objeto de la lista): edificio (vslot 0x40) → 0; índice dentro de la lista de su
		// nacionalidad (registro +0x69 del dueño) → se conserva y se quita del pool (FUN_00443356); fuera de ella → uno nuevo al azar
		// (FUN_0044331a).
		public int AlCargar(int nac, int idx, bool edificio, IAzar azar)
		{
			if (edificio)
				return 0;
			if (nac >= 0 && nac < bases.Count && (ushort)idx < bases[nac].Lista.Length)
			{
				Reservar(nac, (ushort)idx);
				return (ushort)idx;
			}
			return Sacar(nac, azar);
		}

		// GUARDA (FUN_00459091, vslot 0x23c de todo objeto): con dueño < 8 y su índice de nombre (+0x28) fuera de la lista de su
		// nacionalidad, pide uno nuevo (vslot 0xcc).
		public bool FueraDeLista(int dueno, int nac, int idx) =>
			(byte)dueno < 8 && nac >= 0 && nac < bases.Count && (ushort)idx >= bases[nac].Lista.Length;

		// FUN_00443356: quita el índice de la bolsa si está; una bolsa vacía se queda vacía (solo la rellena FUN_0044331a al sacar)
		public void Reservar(int nac, int idx)
		{
			if (nac < 0 || nac >= bases.Count || idx <= 0)
				return;
			if (!pools.TryGetValue(nac, out var p))
				pools[nac] = p = Enumerable.Range(1, Math.Max(0, bases[nac].Lista.Length - 1)).ToList();
			p.Remove(idx);
		}

		/// <summary>Las bolsas vigentes por base, en su orden (para la partida guardada).</summary>
		public Dictionary<int, int[]> Bolsas() => pools.ToDictionary(p => p.Key, p => p.Value.ToArray());

		/// <summary>Repone las bolsas guardadas con <see cref="Bolsas"/>.</summary>
		public void RestaurarBolsas(IDictionary<int, int[]> bolsas)
		{
			pools.Clear();
			foreach (var (nac, lista) in bolsas)
				pools[nac] = lista.ToList();
		}

		// vslot 0xd0 (FUN_00454afb) = lista[nac][+0x28] — también con índice 0 (el primer nombre, que el pool nunca reparte)
		public int Total(int nac) => nac >= 0 && nac < bases.Count ? bases[nac].Lista.Length : 0;

		public string Nombre(int nac, int idx) =>
			nac >= 0 && nac < bases.Count && idx >= 0 && idx < bases[nac].Lista.Length ? bases[nac].Lista[idx] : null;
	}
}
