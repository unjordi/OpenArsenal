using System;
using System.Collections.Generic;

namespace OpenArsenal.Motor.Rutas
{
	// RUTA LARGA del exe (FUN_0045b8a1; docs/diseno-juego.md §🛣️ Ruta larga): búsqueda en anchura desde el origen que, en cada nodo, tira
	// una línea de Bresenham hacia el destino; las celdas visitadas llevan la marca 0x200 de la rejilla mientras dura la búsqueda y al final se quitan; aquí viven en un conjunto que se descarta.
	public static class RutaLarga
	{
		static readonly (int Dx, int Dy)[] Vecinas = { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) };   // 0x4bb66a

		sealed class Nodo
		{
			public int Celda;
			public Nodo Padre;
		}

		/// <summary>FUN_0045b8a1(tipo, origen, destino, &amp;lista, cerca, tope): la lista de puntos de paso (sin el origen) hacia el mejor nodo
		/// alcanzado; falso si ninguno mejora la distancia del origen. <paramref name="pasable"/> = tile (&amp; 0x1ff) del conjunto del tipo;
		/// <paramref name="marcada"/> = la celda ya trae la marca 0x200 en la rejilla. Al final el exe suma el largo de la lista (FUN_0045ad01) y
		/// descarta el resultado.</summary>
		public static bool Buscar(int ancho, int alto, Func<int, int, bool> pasable, Func<int, int, bool> marcada, int origen, int destino,
			int cerca, int tope, out List<int> lista)
		{
			lista = new List<int>();
			var mejorDist = Distancia(origen, destino, ancho, alto);
			if (mejorDist == 0)
			{
				lista.Add(destino);
				return true;
			}

			var marcas = new HashSet<int>();   // FUN_0045b6f5 quita las marcas al final (las tres listas): este conjunto se descarta
			bool Marcada(int x, int y) => marcas.Contains(x | y << 8) || marcada(x, y);
			var cerrados = 0;
			var abierta = new Queue<Nodo>();
			var siguiente = new Queue<Nodo>();
			abierta.Enqueue(new Nodo { Celda = origen });
			Nodo mejor = null;
			while (true)
			{
				var p = abierta.Dequeue();
				cerrados++;
				int x = p.Celda & 0xff, y = p.Celda >> 8, dx = Delta(x, destino & 0xff, ancho), dy = Delta(y, destino >> 8, alto);
				int sx = dx < 1 ? -1 : 1, sy = dy < 1 ? -1 : 1, ax = Math.Abs(dx), ay = Math.Abs(dy);
				var m = ax >= ay ? ax : ay;
				if (m < mejorDist)
				{
					mejorDist = m;
					mejor = p;
					if (m <= cerca)
						break;
				}

				var resta = m;
				int cx = x, cy = y;
				var llego = false;
				if (ay < ax)
				{
					var err = -ax;
					while (true)
					{
						if (resta == 0)
						{
							llego = true;
							break;
						}

						var nx = cx + sx;
						var ny = cy;
						err += ay * 2;
						if (err >= 0)
						{
							err -= ax * 2;
							ny += sy;
						}

						(nx, ny) = Envolver(nx, ny, ancho, alto);
						if (!pasable(nx, ny) || Marcada(nx, ny))
							break;
						(cx, cy) = (nx, ny);
						resta--;
					}
				}
				else
				{
					var err = -ay;
					while (true)
					{
						if (resta == 0)
						{
							llego = true;
							break;
						}

						var ny = cy + sy;
						var nx = cx;
						err += ax * 2;
						if (err >= 0)
						{
							err -= ay * 2;
							nx += sx;
						}

						(nx, ny) = Envolver(nx, ny, ancho, alto);
						if (!pasable(nx, ny) || Marcada(nx, ny))
							break;
						(cx, cy) = (nx, ny);
						resta--;
					}
				}

				if (llego)
				{
					mejor = new Nodo { Celda = cx | cy << 8, Padre = p };
					cerrados++;
					break;
				}

				var fin = p;
				if (resta < m)
				{
					fin = new Nodo { Celda = cx | cy << 8, Padre = p };
					cerrados++;
					if (resta < mejorDist)
					{
						mejorDist = resta;
						mejor = fin;
						if (resta <= cerca)
							break;
					}
				}

				marcas.Add(cx | cy << 8);
				foreach (var (vx, vy) in Vecinas)
				{
					var (nx, ny) = Envolver(cx + vx, cy + vy, ancho, alto);
					if (Marcada(nx, ny))
						continue;
					var n = new Nodo { Celda = nx | ny << 8, Padre = fin };
					if (pasable(nx, ny))
						siguiente.Enqueue(n);
					else
						cerrados++;
					marcas.Add(nx | ny << 8);
				}

				if (abierta.Count == 0)
				{
					if (siguiente.Count == 0 || (uint)tope < (uint)cerrados)
						break;
					(abierta, siguiente) = (siguiente, abierta);
				}
			}

			if (mejor == null)
				return false;
			Suavizar(mejor, ancho, alto, pasable, lista);
			return lista.Count != 0;
		}

		// tras FUN_0045b8a1 (LAB_0045bd17): la lista empieza en el mejor nodo; recorriendo hacia atrás desde el abuelo, un antecesor que NO ve
		// la cabeza (FUN_0045b735) mete al frente el nodo anterior del recorrido; si la ve, se quitan del frente los que él ya ve
		static void Suavizar(Nodo mejor, int ancho, int alto, Func<int, int, bool> pasable, List<int> lista)
		{
			var cadena = new LinkedList<int>();
			cadena.AddFirst(mejor.Celda);
			var previo = mejor.Celda;
			var desde = mejor;
			if (mejor.Padre != null)
			{
				previo = mejor.Padre.Celda;
				desde = mejor.Padre;
			}

			for (var a = desde.Padre; a != null; a = a.Padre)
			{
				if (!SeVe(a.Celda, cadena.First.Value, ancho, alto, pasable))
					cadena.AddFirst(previo);
				else
					while (cadena.First.Next != null && SeVe(a.Celda, cadena.First.Next.Value, ancho, alto, pasable))
						cadena.RemoveFirst();
				previo = a.Celda;
			}

			lista.AddRange(cadena);
		}

		/// <summary>FUN_0045b735: Bresenham de <paramref name="a"/> a <paramref name="b"/> por celdas cuyo tile (&amp; 0x1ff) sea del
		/// conjunto (sin mirar la marca 0x200).</summary>
		static bool SeVe(int a, int b, int ancho, int alto, Func<int, int, bool> pasable)
		{
			int x = a & 0xff, y = a >> 8, dx = Delta(x, b & 0xff, ancho), dy = Delta(y, b >> 8, alto);
			if (dx == 0 && dy == 0)
				return true;
			int sx = dx > 0 ? 1 : -1, sy = dy < 1 ? -1 : 1, ax = Math.Abs(dx), ay = Math.Abs(dy);
			if (ay < ax)
			{
				var err = -ax;
				for (var n = ax; n != 0; n--)
				{
					err += ay * 2;
					x += sx;
					if (err >= 0)
					{
						err -= ax * 2;
						y += sy;
					}

					var (ex, ey) = Envolver(x, y, ancho, alto);
					if (!pasable(ex, ey))
						return false;
				}
			}
			else
			{
				var err = -ay;
				for (var n = ay; n != 0; n--)
				{
					err += ax * 2;
					y += sy;
					if (err >= 0)
					{
						err -= ay * 2;
						x += sx;
					}

					var (ex, ey) = Envolver(x, y, ancho, alto);
					if (!pasable(ex, ey))
						return false;
				}
			}

			return true;
		}

		// FUN_0045b691 / FUN_0045b6c3: b − a por el lado corto (más de medio mundo → por el otro lado)
		static int Delta(int a, int b, int tam)
		{
			var d = (short)(b - a);
			return tam / 2 < d ? d - tam : d < -(tam / 2) ? d + tam : d;
		}

		// FUN_0045ad35: max(|dx|, |dy|) por el lado corto, en un byte
		static int Distancia(int a, int b, int ancho, int alto) =>
			(byte)Math.Max(Math.Abs(Delta(a & 0xff, b & 0xff, ancho)), Math.Abs(Delta(a >> 8, b >> 8, alto)));

		// FUN_0045b63e
		static (int, int) Envolver(int x, int y, int ancho, int alto) =>
			(x < 0 ? x + ancho : x >= ancho ? x - ancho : x, y < 0 ? y + alto : y >= alto ? y - alto : y);
	}
}
