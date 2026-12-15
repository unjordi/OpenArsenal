using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Unidades
{
	// PLAZAS DEL AERÓDROMO (vslot 0x338 = FUN_0040db09, desde su tick ~FUN_0040dd74 cada 60 ticks, contador 0x1d = 0x3c):
	//  · los aviones POSADOS de este aeródromo (vslot 0x24, enlace 4) en la espiral de radio 4 alrededor del ancla (vslot 0x330 =
	//    FUN_0040d966: x + 2, y + 3) se ordenan por su clave de formación (vslot 600 = tabla +1): cada uno entra ANTES del primero con clave ≥.
	//  · las plazas (tabla 0x4b8094, 33 de (prioridad, dx, dy); de la 34ª en adelante la 0x4b80f4 = (10, 0, 4)) se ordenan por prioridad:
	//    las < 10 entran antes de la primera de prioridad mayor; las de 10 van al final.
	//  · en orden de plazas: el primer avión que queda, o de los que siguen con SU MISMA clave el que está a la vez igual o más cerca en X
	//    y en Y de la plaza (FUN_004227e3), va a esa plaza (enlace 2 = celda meta).
	public static class PlazasAerodromo
	{
		public static readonly (int Prio, int Dx, int Dy)[] Tabla =
		{
			(1, 1, 0), (1, -1, 0), (2, 2, 1), (2, 0, 1), (2, -2, 1), (0, 2, -1), (3, 1, 2), (3, -1, 2), (1, 3, -2), (1, 3, 0), (3, 3, 2),
			(3, -3, 2), (1, -3, 0), (1, -3, -2), (2, 2, -3), (4, 2, 3), (4, 0, 3), (4, -2, 3), (2, 4, -3), (0, 4, -1), (2, 4, 1), (4, 4, 3),
			(4, -4, 3), (2, -4, 1), (0, -4, -1), (2, -4, -3), (5, 3, 4), (5, 1, 4), (5, -1, 4), (5, -3, 4), (3, 3, -4), (3, -3, -4), (10, 0, 4),
		};

		public const int Radio = 4, Cada = 60;

		public static (int X, int Y) Ancla(int x, int y) => (x + 2, y + 3);


		// `aviones` en el orden de la espiral; devuelve la plaza de cada uno
		public static List<(T Avion, (int X, int Y) Celda)> Repartir<T>(IEnumerable<T> aviones, Func<T, int> clave, Func<T, (int X, int Y)> pos,
			(int X, int Y) ancla)
		{
			var lista = new List<T>();
			foreach (var a in aviones)
			{
				var k = lista.FindIndex(o => clave(a) <= clave(o));
				lista.Insert(k < 0 ? lista.Count : k, a);
			}

			var plazas = new List<(int Prio, int Dx, int Dy)>();
			for (var i = 0; i < lista.Count; i++)
			{
				var e = i < 0x21 ? Tabla[i] : Tabla[^1];
				if (e.Prio < 10)
				{
					var k = plazas.FindIndex(o => e.Prio < o.Prio);
					plazas.Insert(k < 0 ? plazas.Count : k, e);
				}
				else
					plazas.Add(e);
			}

			var r = new List<(T, (int, int))>();
			foreach (var p in plazas)
			{
				if (lista.Count == 0)
					break;
				var c = (ancla.X + p.Dx, ancla.Y + p.Dy);
				var mejor = lista[0];
				for (var i = 1; i < lista.Count && clave(lista[i]) == clave(lista[0]); i++)
					if (MasCerca(pos(lista[i]), pos(mejor), c))
						mejor = lista[i];
				r.Add((mejor, c));
				lista.Remove(mejor);
			}

			return r;
		}

		// FUN_004227e3: a es mejor que b si NO está más lejos que b ni en X ni en Y
		static bool MasCerca((int X, int Y) a, (int X, int Y) b, (int X, int Y) c) =>
			Math.Abs(a.X - c.X) <= Math.Abs(b.X - c.X) && Math.Abs(a.Y - c.Y) <= Math.Abs(b.Y - c.Y);
	}
}
