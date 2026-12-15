using System.Linq;
using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Un sprite de la vista con su capa de dibujo y su color de jugador (6 = el que pasa el dibujo de Spr); <see cref="Sombra"/> = el blit que oscurece a la mitad cada canal bajo los
	/// píxeles del sprite (el puntero 0x4c4b74, en 32 bits ~FUN_0046de4e). Los sueltos (clase SprObj, nombre ~FUN_0046fda6; FUN_0046fbad los
	/// crea) se dibujan como sprite suelto: el cuadro +0x14 en su posición con el color 6.</summary>
	public readonly record struct SpriteEnCapa(int Capa, int Frame, int X, int Y, bool Sombra, int Color = 6);

	/// <summary>Árbol / planta (clase Tree, vtable 0x4b1e80): nace en la capa 1 (byte +9 del archivo, ~FUN_00468ec6).</summary>
	public static class Arbol
	{
		public const int Capa = 1;

		/// <summary>FUN_00472832: recorre la lista de plantas (DAT_004d6610) de la primera a la última y cada una encola sus piezas (su vslot
		/// 0x14 = <see cref="Piezas"/>), en ese orden de llegada.</summary>
		/// <returns>Cada pieza con el índice de la planta que la encola.</returns>
		public static List<(int Planta, SpriteEnCapa Pieza)> PiezasDeTodas(IEnumerable<(int X, int Y, int Base, int Cuadro)> plantas,
			System.Func<int, int, int, bool> enVista = null) =>
			plantas.SelectMany((p, i) => Piezas(p.X, p.Y, p.Base, p.Cuadro, enVista).Select(q => (i, q))).ToList();

		/// <summary>Lo que dibuja una planta de px (<paramref name="x"/>, <paramref name="y"/>), base +0x14 y cuadro +0x1e, en el orden
		/// en que entra a las listas: ella misma (vslot 0x18 = FUN_0046fd07: el frame base con el blit de sombra, capa 1) y lo que encola
		/// su vslot 0x14 (FUN_004724e0 → FUN_0046fbad): la copa base + cuadro en la capa 3 (sobre las unidades) y el frame base + 1 en
		/// la capa 2 (con las unidades). <paramref name="enVista"/>(cuadro, x, y) = FUN_0046f992 en el punto proyectado (nulo = todo se
		/// ve): sin la base en la vista no entra nada (FUN_0046fb19), y el tronco solo entra si entró la copa.</summary>
		// FUN_0046fb6a: cada pieza es un sprite suelto (cuadro +0x14 en su posición, color 6)
		public static List<SpriteEnCapa> Piezas(int x, int y, int base14, int cuadro, System.Func<int, int, int, bool> enVista = null)
		{
			bool Se(int f) => enVista?.Invoke(f, x, y) ?? true;
			var piezas = new List<SpriteEnCapa>();
			if (!Se(base14))
				return piezas;
			piezas.Add(new SpriteEnCapa(Capa, base14, x, y, true));
			var copa = (ushort)(base14 + (byte)cuadro);
			if (Se(copa))
			{
				piezas.Add(new SpriteEnCapa(3, copa, x, y, false));
				if (Se((ushort)(base14 + 1)))
					piezas.Add(new SpriteEnCapa(2, (ushort)(base14 + 1), x, y, false));
			}

			return piezas;
		}
	}
}
