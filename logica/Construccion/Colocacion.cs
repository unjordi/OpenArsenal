using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Construccion
{
	// Vista del mapa que necesita la colocación: índice de tile (0 fuera del mapa) y si la celda es construible y no está ocupada.
	public interface IMapaColocacion
	{
		int Tile(int x, int y);
		bool Libre(int x, int y);

		// celda explorada por quien coloca (en el exe: sin los bits 0xf000 de la rejilla DAT_004ca1c0)
		bool Explorada(int x, int y) => true;
	}

	// REGLAS DE COLOCACIÓN (docs/formatos.md §Colocación): tierra = todo el cuadrado huella² construible (FUN_0040a5b5);
	// astillero/refinería = variante por la costa (FUN_0040c87f) con el lado del agua sobre tiles {0x87,0x8b,0x8d,0x8e} y el resto
	// construible (FUN_0040ca08). Construir bloquea todo el cuadrado (MarcarHuella).
	public static class Colocacion
	{
		public const int NoSePuede = 255;
		internal static readonly HashSet<int> Costa = new HashSet<int> { 0x87, 0x8b, 0x8d, 0x8e };

		// PRUEBA POR CELDA según la clase (vslot 0x2c8, con la celda base + desplazamiento):
		// · edificio (FUN_00458169): la rejilla (DAT_004ca1c0) & 0xf800 == 0x800;
		// · plataforma (FUN_0045819c): el tile de la celda (FUN_00430c86) == 0x1f (petróleo);
		// · mina (FUN_004581ca): el tile está en el conjunto 0x4c8e28.
		public const int TilePetroleo = 0x1f;
		public static bool CeldaEdificio(int rejilla) => (rejilla & 0xf800) == 0x800;
		public static bool CeldaPlataforma(int tile) => (short)tile == TilePetroleo;
		public static bool CeldaMina(int tile, Func<int, bool> enConjunto8e28) => enConjunto8e28((short)tile);

		// · refinería y astillero (FUN_004581f9): con la rejilla sin 0xf000, la celda del LADO DEL AGUA según la variante (+0x4c: 0 fila
		//   dy = 0 · 1 columna dx = 0 · 2 fila dy = último · 3 columna dx = último) debe tener su tile (rejilla & 0x1ff) en el conjunto
		//   0x4c8380 y las demás el bit 0x800 de la rejilla; otra variante, nunca.
		public static bool CeldaCostera(int rejilla, int variante, int dx, int dy, int ultimo, Func<int, bool> enConjunto8380)
		{
			if ((rejilla & 0xf000) != 0)
				return false;
			bool agua;
			switch ((byte)variante)
			{
				case 0: agua = (short)dy == 0; break;
				case 1: agua = (short)dx == 0; break;
				case 2: agua = (short)dy == (short)ultimo; break;
				case 3: agua = (short)dx == (short)ultimo; break;
				default: return false;
			}

			return agua ? enConjunto8380(rejilla & 0x1ff) : (rejilla & 0x800) != 0;
		}

		// MÁSCARA EN USO (FUN_0040a0a3, vslot 0x260 de refinería y astillero): variante (+0x4c) · huella² + máscara base del tipo (tabla de
		// edificios: huella = byte +0 de 0x4b7cd6 + tipo·0x40, base = 0x4b7d00 + tipo·0x10).
		// (La del HQ, FUN_0046168f = vslot 0x260 de Base, es la misma fórmula con su tabla: huella 0x4b7f56, base 0x4b7f80; variante = nación.)
		public static int Mascara(int variante, int huella, int baseTipo) => (byte)variante * (byte)huella * (byte)huella + baseTipo;

		// ANCLA EN PÍXELES de la refinería (FUN_0040c5d8, vslot 0x26c), por variante desde su celda · 24: 0 → (+36, +24), 1 → (+24, +36),
		// 2 → (+36, +48), 3 → (+48, +36); otra variante no la toca (null).
		public static (int X, int Y)? AnclaRefineria(int x, int y, int variante)
		{
			int px = (byte)x * 0x18, py = (byte)y * 0x18;
			return (byte)variante switch
			{
				0 => (px + 0x24, py + 0x18),
				1 => (px + 0x18, py + 0x24),
				2 => (px + 0x24, py + 0x30),
				3 => (px + 0x30, py + 0x24),
				_ => null,
			};
		}

		// OCUPAR LA HUELLA (FUN_0040a423, vslot 0x288): por cada celda de la máscara en uso (vslot 0x260, fila por fila) con valor ≠ 0: si la
		// ocupa una unidad, la manda apartarse (su vslot 0x3a4); si la marca de "en tránsito" (−1), busca entre las 8 vecinas (espiral
		// 1..8) la unidad cuya celda siguiente (+0x5c) es ésta y la aparta a ella; y pone al edificio como ocupante (FUN_00455e85).
		public static void OcuparHuella<T>(int huella, Func<int, int, bool> enMascara, Func<int, int, T> ocupante, Func<int, int, bool> enTransito,
			Func<int, int, T> llegandoA, Action<T> apartar, Action<int, int> ocupar) where T : class
		{
			for (var j = 0; j < (short)huella; j++)
				for (var i = 0; i < (short)huella; i++)
				{
					if (!enMascara(i, j))
						continue;
					var o = enTransito(i, j) ? llegandoA(i, j) : ocupante(i, j);
					if (o != null)
						apartar(o);
					ocupar(i, j);
				}
		}

		// MARCAR LA HUELLA (FUN_0040a181, vslot 0x268): salvo los objetos del mapa (vslot 0x58: plataforma y mina), cada celda del cuadrado
		// huella (tabla de edificios) cuyo tile NO es de costa (conjunto 0x4c8380) pierde el bit 0x800 de construible (ocupar) o lo recupera
		// (liberar).
		public static void MarcarHuella(bool delMapa, int huella, bool liberar, Func<int, int, int> tile, Action<int, int, bool> construible)
		{
			if (delMapa)
				return;
			for (var j = 0; j < (short)huella; j++)
				for (var i = 0; i < (short)huella; i++)
					if (!Costa.Contains((byte)tile(i, j)))
						construible(i, j, liberar);
		}

		/// <summary>Tile de costa del lado del agua (conjunto DAT_004c8380).</summary>
		public static bool EsCosta(int tile) => Costa.Contains(tile);

		// (La inicialización de refinería y astillero, FUN_0040c5a0 = vslot 0x280, guarda esta variante en +0x4c con su huella, vslot 0xa4,
		// y luego la de todo edificio, FUN_00409d6e.)
		// FUN_0040c87f: de qué lado queda el agua (0 arriba, 1 izquierda, 2 abajo, 3 derecha) mirando las 4 esquinas del cuadrado en
		// orden sup-izq, sup-der, inf-izq, inf-der; la primera esquina que decide gana; 255 = ninguna encaja.
		public static int Variante(IMapaColocacion m, int x, int y, int n)
		{
			var v = m.Tile(x, y);
			if (v < 0x4f) { if (v > 0x4b || v == 0 || v == 0x10 || v == 0x20) return 0; if (v > 0x42 && v < 0x46) return 1; }
			else { if (v < 0x52 || v == 0x8d) return 1; if (v == 0x8e) return 0; }
			v = m.Tile(x + n - 1, y);
			if (v < 0x4f) { if (v > 0x4b || v == 0 || v == 0x10 || v == 0x20) return 0; if (v > 0x45 && v < 0x49) return 3; }
			else if (v > 0x51) { if (v < 0x55 || v == 0x87) return 3; if (v == 0x8e) return 0; }
			v = m.Tile(x, y + n - 1);
			if (v < 0x52)
			{
				if (v > 0x4e) return 1;
				if (v > 0x3f) { if (v < 0x43) return 2; if (v < 0x46) return 1; if (v > 0x48 && v < 0x4c) return 2; }
			}
			else { if (v == 0x8b) return 2; if (v == 0x8d) return 1; }
			v = m.Tile(x + n - 1, y + n - 1);
			if (v < 0x55)
			{
				if (v < 0x52)
				{
					if (v > 0x3f) { if (v < 0x43) return 2; if (v > 0x45) { if (v < 0x49) return 3; if (v < 0x4c) return 2; } }
					return NoSePuede;
				}

				return 3;
			}

			if (v == 0x87) return 3;
			return v == 0x8b ? 2 : NoSePuede;
		}
	}
}
