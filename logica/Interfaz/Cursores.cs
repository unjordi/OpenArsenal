using System.Collections.Generic;

namespace OpenArsenal.Logica.Interfaz
{
	// CURSOR SOBRE UN OBJETO sin orden aplicable (FUN_0045576f, vslot 0x194 base): propio no-unidad → 9 corchetes verdes; propia unidad → 6
	// círculo verde, con Shift → 0x22/0x23 (quitar/agregar a la selección según +0x30 & 1); ajeno aliado → 0x16; enemigo: unidad → 7 mira
	// roja, no-unidad → 10 corchetes rojos. FORMACIÓN (FUN_00422036 → FUN_00421fd4): grupo numerado de ≥ 2 unidades, todo el grupo
	// seleccionado y de un solo dominio → cursor 42 al mover.
	public static class Cursores
	{
		public enum Objeto { Seleccionar, SeleccionarEdificio, QuitarDeSeleccion, AgregarASeleccion, Atacar, EdificioEnemigo, Ajeno }

		public static Objeto SobreObjeto(bool propio, bool unidad, bool shift, bool yaSeleccionado, bool enemigo)
		{
			if (propio)
			{
				if (!unidad)
					return Objeto.SeleccionarEdificio;
				if (shift)
					return yaSeleccionado ? Objeto.QuitarDeSeleccion : Objeto.AgregarASeleccion;
				return Objeto.Seleccionar;
			}

			if (enemigo)
				return unidad ? Objeto.Atacar : Objeto.EdificioEnemigo;
			return Objeto.Ajeno;
		}

		// FUN_0045576f completa (la base de la vslot 0x194): las elegidas toman las posibles; propio: no-unidad → 9, unidad sin Shift/Ctrl
		// (DAT_004c93f8 & 3) → 6, con él 0x22 | marcada (+0x30 & 1). Ajeno: elegidas ∩= 0x4c8cb8; vacías o sin guerra (bit 1 de la matriz,
		// FUN_00411a22) → elegidas ∪= posibles y 0x16; si no, unidad → 7, no-unidad → 10.
		public static int Base(bool propio, bool unidad, bool shift, bool marcada, bool guerra, ICollection<int> posibles, ISet<int> elegidas,
			IEnumerable<int> c8cb8)
		{
			elegidas.UnionWith(posibles);
			if (propio)
				return !unidad ? 9 : !shift ? 6 : 0x22 | (marcada ? 1 : 0);
			elegidas.IntersectWith(c8cb8);
			if (elegidas.Count == 0 || !guerra)
			{
				elegidas.UnionWith(posibles);
				return CursorRecursoOtro;
			}
			return unidad ? 7 : 10;
		}

		// AERÓDROMO (FUN_0040da6f): tras el del edificio, con cursor 9: elegidas = {0x1d…0x26} ∩ posibles → con alguna, cursor 0x13; si no,
		// elegidas = {0x1a, 0x2d…0x36} ∩ posibles → con alguna, cursor 0xe; si no, elegidas = posibles.
		public static void Aerodromo(ref int cursor, ICollection<int> posibles, ISet<int> elegidas)
		{
			if (cursor != 9)
				return;
			elegidas.Clear();
			for (var o = 0x1d; o < 0x27; o++)
				elegidas.Add(o);
			elegidas.IntersectWith(posibles);
			if (elegidas.Count != 0)
			{
				cursor = CursorNoPuede;
				return;
			}
			elegidas.Add(0x1a);
			for (var o = 0x2d; o < 0x37; o++)
				elegidas.Add(o);
			elegidas.IntersectWith(posibles);
			if (elegidas.Count != 0)
				cursor = 0xe;
			else
				elegidas.UnionWith(posibles);
		}

		// ÓRDENES ESPECIALES en el cursor (vslot 0x194 de cada clase, antes del de su base): si la orden está entre las posibles, queda como la
		// única elegida y el cursor pasa a la mira especial:
		//  · Fortress (FUN_00404c9e): propia, sin estar disparando (+0x32 & 8) y con la orden 0xf → cursor 0x27
		//  · rampa V1 (FUN_00416e5d): propia y orden 0x11 → 0x27 · lanzador tóxico (FUN_0047156b): propio y orden 0x10 → 0x27
		//  · HQ (FUN_00461cf2): de un campamento en guerra con el jugador local (bit 1 de la matriz, FUN_00411a22) y orden 0 → cursor 0x15
		//    (agrega la 0 sin vaciar las elegidas)
		public const int CursorEspecial = 0x27, CursorHQ = 0x15;
		public static (int Cursor, int Orden)? OrdenEspecial(bool propio, bool disparando, System.Func<int, bool> posible, int orden) =>
			propio && !disparando && posible(orden) ? (CursorEspecial, orden) : null;
		public static (int Cursor, int Orden)? OrdenHQ(bool guerra, System.Func<int, bool> posible) =>
			guerra && posible(0) ? (CursorHQ, 0) : null;

		// EDIFICIO (FUN_0040c344, vslot 0x194 de Building): si la orden 3 o la 0x14 son posibles, necesita reparación (vslot 0x16c(1)) y es
		// propio, agrega 3 y 0x14 a las elegidas y el cursor pasa a 0x24 (llave); luego el de la base.
		public const int CursorReparar = 0x24, CursorNoPuede = 0x13, CursorNoCabe = 0xc;
		public static bool Reparar(System.Collections.Generic.ICollection<int> posibles, bool necesitaReparar, bool propio,
			System.Collections.Generic.ISet<int> elegidas, ref int cursor)
		{
			if (!((posibles.Contains(3) || posibles.Contains(0x14)) && necesitaReparar && propio))
				return false;
			elegidas.Add(3);
			elegidas.Add(0x14);
			cursor = CursorReparar;
			return true;
		}

		// FÁBRICA / ASTILLERO (FUN_0040c3b8 / FUN_0040d822): tras el del edificio, con cursor 9 (corchetes propios) las ELEGIDAS se intersectan
		// con el conjunto de su clase (0x4c8b90 / 0x4c8c08); si queda alguna, cursor 0x13; si no queda ninguna, las elegidas toman todas las
		// posibles. AERODESLIZADOR (FUN_00466a73): tras el de unidad, con cursor 6 y sin estar seleccionado, lo mismo con 0x4c8b90 y cursor 0xc.
		// PORTAAVIONES (FUN_004664c0): igual, pero las elegidas parten de {0x1f, 0x22, 0x2f, 0x32, 0x1a} ∩ posibles y el cursor es 0xe.
		public static readonly int[] OrdenesPortaaviones = { 0x1f, 0x22, 0x2f, 0x32, 0x1a };
		public static void LimitarOrdenes(int cursorRequerido, int cursorSiQueda, ref int cursor, System.Collections.Generic.ICollection<int> posibles,
			System.Collections.Generic.IEnumerable<int> conjunto, System.Collections.Generic.ISet<int> elegidas, bool aplica = true)
		{
			if (cursor != cursorRequerido || !aplica)
				return;
			elegidas.IntersectWith(conjunto);
			if (elegidas.Count != 0)
				cursor = cursorSiQueda;
			else
				elegidas.UnionWith(posibles);
		}

		// UNIDAD sobre otra PROPIA (FUN_0042c55c, vslot 0x194 de Ground y sus derivadas): tras el de la base, con cursor 6 y sin Shift (+0x30 & 1),
		// la orden es la 2 si la unidad está en tierra (vslot 0x2c: verdadero en tierra y edificios, falso en naves y aviones en vuelo) o la
		// 0x13 si no; si esa orden es posible, queda como la única elegida y el cursor pasa a 0x14.
		public const int CursorSobrePropia = 0x14;
		public static void SobrePropia(ref int cursor, bool shift, bool enTierra, System.Collections.Generic.ICollection<int> posibles,
			System.Collections.Generic.ISet<int> elegidas)
		{
			if (cursor != 6 || shift)
				return;
			var orden = enTierra ? 2 : 0x13;
			if (!posibles.Contains(orden))
				return;
			elegidas.Clear();
			elegidas.Add(orden);
			cursor = CursorSobrePropia;
		}

		// EDIFICIOS DE RECURSOS (vslot 0x194; posibles = órdenes de la selección, elegidas = las que aplican):
		// · fundición (FUN_0040c4de): tras el del edificio, con cursor 9 y la orden 1 posible → elegidas = {1}, cursor 0x26 (descargar).
		// · refinería (FUN_0040cfbe): tras el del edificio, con cursor 9: vacía las elegidas; con la orden 0x13 posible → {0x13} y cursor
		//   0x26; si no, elegidas = (0x4c8b90 ∪ 0x4c8c08) ∩ posibles: con alguna → cursor 0x12, sin ninguna → elegidas = posibles.
		// · plataforma (FUN_0040df8f) / mina (FUN_0040e27f), sin el del edificio: con la orden de reparar (0x14 / 3) posible y el edificio
		//   dañado (vslot 0x16c(1)) → la agrega y cursor 0x24; si no, con la de cargar (0x13 / 1) posible → la agrega y cursor 0x11; si no,
		//   elegidas ∪= posibles, ∩= 0x4c8cb8: con alguna → cursor 10, sin ninguna → elegidas ∪= posibles y cursor 0x16.
		public const int CursorDescargar = 0x26, CursorRefineria = 0x12, CursorCargar = 0x11, CursorRecursoAjeno = 10, CursorRecursoOtro = 0x16;
		public const int OrdenCamion = 1, OrdenTanquero = 0x13, RepararMina = 3, RepararPlataforma = 0x14;

		public static void Fundicion(ref int cursor, ICollection<int> posibles, ISet<int> elegidas)
		{
			if (cursor != 9 || !posibles.Contains(OrdenCamion))
				return;
			elegidas.Clear();
			elegidas.Add(OrdenCamion);
			cursor = CursorDescargar;
		}

		public static void Refineria(ref int cursor, ICollection<int> posibles, ISet<int> elegidas, IEnumerable<int> c8b90, IEnumerable<int> c8c08)
		{
			if (cursor != 9)
				return;
			elegidas.Clear();
			if (posibles.Contains(OrdenTanquero))
			{
				elegidas.Add(OrdenTanquero);
				cursor = CursorDescargar;
				return;
			}
			elegidas.UnionWith(c8b90);
			elegidas.UnionWith(c8c08);
			elegidas.IntersectWith(posibles);
			if (elegidas.Count != 0)
				cursor = CursorRefineria;
			else
				elegidas.UnionWith(posibles);
		}

		public static void PlataformaOMina(ref int cursor, ICollection<int> posibles, ISet<int> elegidas, int ordenReparar, int ordenCargar,
			bool danado, IEnumerable<int> c8cb8)
		{
			if (posibles.Contains(ordenReparar) && danado)
			{
				elegidas.Add(ordenReparar);
				cursor = CursorReparar;
				return;
			}
			if (posibles.Contains(ordenCargar))
			{
				elegidas.Add(ordenCargar);
				cursor = CursorCargar;
				return;
			}
			elegidas.UnionWith(posibles);
			elegidas.IntersectWith(c8cb8);
			if (elegidas.Count != 0)
				cursor = CursorRecursoAjeno;
			else
			{
				elegidas.UnionWith(posibles);
				cursor = CursorRecursoOtro;
			}
		}
	}
}
