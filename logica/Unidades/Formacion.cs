using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Unidades
{
	// FORMACIONES (órdenes de grupo 0x29 rotar / 0x2a mover, FUN_00422bb9). Detalle y tablas: docs/diseno-juego.md §Formaciones.
	// Celdas en coordenadas del mapa; `ancho`/`alto` = vuelta toroidal (FUN_004311b7 / FUN_004311e9).
	public static class Formacion
	{
		public const byte SinRumbo = 0xff;

		// tablas 0x4bab78 (tierra/aire) y 0x4babdc (barcos): [clave, dx, dy]; la entrada 32 (clave 10) es el comodín
		public static readonly (byte Clave, sbyte Dx, sbyte Dy)[] Tierra =
		{
			(2, 1, 1), (2, 1, -1), (3, 0, 2), (3, 0, -2), (4, -1, 1), (4, -1, -1), (2, 1, 3), (2, 1, -3), (5, -2, 0), (4, -1, 3), (4, -1, -3),
			(3, 0, 4), (3, 0, -4), (5, -2, 2), (5, -2, -2), (5, -2, 4), (5, -2, -4), (1, 2, 0), (1, 2, 2), (1, 2, -2), (1, 2, 4), (1, 2, -4),
			(2, 1, 5), (2, 1, -5), (4, -1, 5), (4, -1, -5), (6, -3, 1), (6, -3, -1), (6, -3, 3), (6, -3, -3), (6, -3, 5), (6, -3, -5), (10, -5, 0),
		};

		public static readonly (byte Clave, sbyte Dx, sbyte Dy)[] Barcos =
		{
			(2, 2, 1), (2, 2, -1), (1, 1, 3), (1, 1, -3), (2, -1, 2), (2, -1, -2), (3, -2, 0), (1, -1, 4), (1, -1, -4), (3, -3, 1), (3, -3, -1),
			(2, -3, 3), (2, -3, -3), (4, -5, 0), (3, -5, 2), (3, -5, -2), (2, -5, 4), (2, -5, -4), (1, -3, 5), (1, -3, -5), (1, -5, 6), (1, -5, -6),
			(4, -7, 1), (4, -7, -1), (3, -7, 3), (3, -7, -3), (2, -7, 5), (2, -7, -5), (1, -7, 7), (1, -7, -7), (5, -9, 2), (5, -9, -2), (10, -9, 0),
		};

		// 0x4bac40 (aviones y transportados): mismos offsets que tierra, todos clave 1
		public static readonly (byte Clave, sbyte Dx, sbyte Dy)[] Aire = Tierra.Take(32).Select(e => ((byte)1, e.Dx, e.Dy)).Append(((byte)10, (sbyte)-5, (sbyte)0)).ToArray();

		// FUN_004311b7 / FUN_004311e9: b − a con vuelta toroidal (medio = tamaño / 2)
		public static int Delta(int a, int b, int tamano)
		{
			var d = b - a;
			var medio = tamano / 2;
			return d > medio ? d - tamano : d < -medio ? d + tamano : d;
		}

		static int Envolver(int v, int tamano) => v < 0 ? v + tamano : v >= tamano ? v - tamano : v;

		// FUN_0041aaff: 16 rumbos (0 oeste, 4 norte, 8 este, 12 sur), 0xff si es la misma celda
		public static byte Rumbo(int dx, int dy)
		{
			if (dx == 0 && dy == 0)
				return SinRumbo;
			int ax = Math.Abs(dx), ay = Math.Abs(dy);
			bool xNeg = dx < 1, yNeg = dy < 1;
			if (ay * 5 < ax) return (byte)(xNeg ? 0 : 8);
			if (ax * 5 < ay) return (byte)(yNeg ? 4 : 12);
			if (ay * 3 < ax * 2) return (byte)(xNeg ? (yNeg ? 1 : 15) : (yNeg ? 7 : 9));
			if (ax * 3 < ay * 2) return (byte)(xNeg ? (yNeg ? 3 : 13) : (yNeg ? 5 : 11));
			return (byte)(xNeg ? (yNeg ? 2 : 14) : (yNeg ? 6 : 10));
		}

		// tablas 0x4c4e18 (cos) / 0x4c4e58 (sin) como las llena 0x471cf9: ángulo en grados guardado en float, luego a radianes
		static readonly float[] Cos = Enumerable.Range(0, 16).Select(i => (float)-Math.Sin((float)(i * 22.5 - 90.0) * Math.PI / 180.0)).ToArray();
		static readonly float[] Sin = Enumerable.Range(0, 16).Select(i => (float)Math.Cos((float)(i * 22.5 - 90.0) * Math.PI / 180.0)).ToArray();

		// __ftol trunca; FUN_00405287 corrige ±1 si el resto pasa de ±0,5
		static int Redondear(float v)
		{
			var t = (int)v;
			var r = (float)(v - t);
			return r > 0.5 ? t + 1 : r < -0.5 ? t - 1 : t;
		}

		// FUN_00405287: gira un offset de la tabla (marco "hacia el este") al rumbo dado
		public static (int X, int Y) Rotar(byte rumbo, int x, int y)
		{
			var i = rumbo & 15;
			var nx = (float)(y * (double)Sin[i] - x * (double)Cos[i]);
			var ny = (float)(-(x * (double)Sin[i]) - y * (double)Cos[i]);
			return (Redondear(nx), Redondear(ny));
		}

		// FUN_004229eb: los puestos que se usan para n unidades, en orden de clave (estable); pasadas las 32 se repite el comodín
		public static List<(byte Clave, sbyte Dx, sbyte Dy)> Puestos(int n, (byte Clave, sbyte Dx, sbyte Dy)[] tabla) =>
			Enumerable.Range(0, n).Select(i => tabla[Math.Min(i, 32)]).OrderBy(e => e.Clave).ToList();

		// FUN_00422858: el líder = el ya marcado si está en la selección; si no, el de mayor fuerza. Devuelve el líder y el resto ordenado
		// por clave de formación (cada una se inserta ANTES de la primera con clave ≥ la suya: entre iguales, la última elegida va primero).
		public static (T Lider, List<T> Resto) Lider<T>(IEnumerable<T> unidades, Func<T, bool> fija, Func<T, int> fuerza, Func<T, bool> esLider,
			Func<T, int> clave) where T : class
		{
			T mejor = null, marcado = null;
			var tope = -1;
			var resto = new List<T>();
			foreach (var u in unidades)
			{
				if (fija(u))
					continue;
				var f = fuerza(u);
				if (esLider(u)) { f++; marcado = u; }
				if (tope < f) { mejor = u; tope = f; }
				var k = clave(u);
				var i = resto.FindIndex(x => k <= clave(x));
				resto.Insert(i < 0 ? resto.Count : i, u);
			}

			var lider = marcado ?? mejor;
			if (lider != null)
				resto.Remove(lider);
			return (lider, resto);
		}

		// FUN_004229eb: reparte los puestos (girados por el rumbo alrededor de `destino`) entre `resto`: cada puesto se lo lleva la primera
		// que queda salvo que otra de la MISMA clave no esté más lejos en x ni en y (FUN_004227e3; su 2.º eje usa el delta de x, como el exe)
		public static List<(T Unidad, int X, int Y)> Asignar<T>(int destinoX, int destinoY, byte rumbo, List<T> resto,
			(byte Clave, sbyte Dx, sbyte Dy)[] tabla, Func<T, (int X, int Y)> celda, Func<T, int> clave, int ancho, int alto)
		{
			var res = new List<(T, int, int)>();
			var quedan = new List<T>(resto);
			foreach (var p in Puestos(resto.Count, tabla))
			{
				if (quedan.Count == 0)
					break;
				var (ox, oy) = Rotar(rumbo, p.Dx, p.Dy);
				int tx = Envolver(destinoX + ox, ancho), ty = Envolver(destinoY + oy, alto);
				var elegida = quedan[0];
				var k = clave(elegida);
				for (var i = 1; i < quedan.Count && clave(quedan[i]) == k; i++)
				{
					var c = quedan[i];
					var (cx, cy) = celda(c);
					var (ex, ey) = celda(elegida);
					int dxC = Math.Abs(Delta(cx, tx, ancho)), dxE = Math.Abs(Delta(ex, tx, ancho));
					int dyC = Math.Abs(Delta(cy, ty, alto)), dyE = Math.Abs(Delta(ey, ty, ancho));
					if (!(dxE < dxC || dyE < dyC))
						elegida = c;
				}

				res.Add((elegida, tx, ty));
				quedan.Remove(elegida);
			}

			return res;
		}

		// REELECCIÓN DEL LÍDER (FUN_00421f33): entre los miembros que no son estructuras (vslot 0x40: edificios y defensas 39–43), el de mayor fuerza (vslot 0x10c; el
		// líder actual, +0x31 & 0x20, suma 1; con empate gana el primero). Si es otro que el actual y, habiendo actual, está a ≤ 6 celdas
		// de él (Chebyshev envuelta, FUN_0043121b), el actual deja de ser líder y el elegido pasa a serlo (FUN_004223c0). null = sin cambio.
		public static (T Nuevo, T Viejo)? Reelegir<T>(IEnumerable<(T Miembro, bool Edificio, int Fuerza, bool Lider)> miembros,
			Func<T, T, int> distancia) where T : class
		{
			T mejor = null, actual = null;
			var tope = -1;
			foreach (var m in miembros)
			{
				if (m.Edificio)
					continue;
				var f = (short)m.Fuerza;
				if (m.Lider)
				{
					f++;
					actual = m.Miembro;
				}
				if (tope < f)
				{
					mejor = m.Miembro;
					tope = f;
				}
			}
			if (mejor == null || mejor == actual)
				return null;
			if (actual != null && (byte)distancia(mejor, actual) > 6)
				return null;
			return (mejor, actual);
		}
	}
}
