using System;
using System.Collections.Generic;

namespace OpenArsenal.Motor.Rutas
{
	// BUSCADOR DE RUTAS del exe (FUN_0045aff1 un tramo; FUN_0045c720 la ruta entera). Árbol de nodos sobre la rejilla toroidal:
	//  · desde cada nodo se prueba la LÍNEA RECTA al objetivo (FUN_0045b44d, Bresenham); si choca, el nodo guarda la última celda libre
	//    (contacto) y de qué lado chocó (banderas 1/2/4/8);
	//  · desde el contacto se SIGUE EL CONTORNO del obstáculo con cada mano (+1 / −1 en las 8 direcciones, tablas 0x4c31dc y 0x4bb5e8);
	//    cada vez que el contorno vuelve a tener paso hacia afuera, ahí nace un hijo (FUN_0045af12) — hasta 6 niveles (0x14 tras el primer
	//    hallazgo), 40 pasos y 5 giros por recorrido;
	//  · el mejor nodo con línea recta al objetivo (menor costo acumulado) se vuelve punto de paso, el objetivo pasa a ser ese punto y se
	//    vuelve a buscar desde su padre, hasta que el punto de paso es el origen;
	//  · si el árbol se agota sin línea recta, se reintenta hacia la celda del contorno más cercana al destino (si mejoró).
	// Celdas empacadas como en el exe: x | y << 8.
	public sealed class Buscador
	{
		// 0x4c31dc: por (dirección + mano·8): (dx, dy) de la celda a probar y (dx2, dy2) de la celda siguiente del contorno
		static readonly sbyte[] Contorno =
		{
			-1, -1, 0, -1, 0, -1, 1, -1, 1, -1, 1, 0, 1, 0, 1, 1, 1, 1, 0, 1, 0, 1, -1, 1, -1, 1, -1, 0, -1, 0, -1, -1,
			-1, 1, 0, 1, -1, 0, -1, 1, -1, -1, -1, 0, 0, -1, -1, -1, 1, -1, 0, -1, 1, 0, 1, -1, 1, 1, 1, 0, 0, 1, 1, 1,
		};

		// 0x4bb5e8: (dx, dy) por dirección (0 oeste … sentido horario)
		static readonly sbyte[] Paso = { -1, 0, -1, -1, 0, -1, 1, -1, 1, 0, 1, 1, 0, 1, -1, 1 };

		// 0x4bb5b0: dirección inicial del contorno según el lado del choque (banderas & 0xf: 1 arriba, 2 izquierda, 4 abajo, 8 derecha)
		static readonly byte[] DireccionInicial = { 0, 2, 0, 1, 6, 0, 7, 0, 4, 3, 0, 0, 5, 0, 6, 0 };

		public static int DireccionDeBits(int bits) => DireccionInicial[bits & 0xf];

		const int Ninguna = 0xffff;         // DAT_004c2800: "de dónde vino" del nodo raíz

		sealed class Nodo
		{
			public int Celda, Llegada, Contacto;   // +0, +2, +4
			public Nodo Padre;                     // +8
			public readonly Nodo[] Hijo = new Nodo[2];   // [1] = +0xc (mano +1), [0] = +0x10 (mano −1)
			public byte Banderas, Profundidad, Costo;    // +0x14, +0x15, +0x16
		}

		readonly int ancho, alto;
		readonly Func<int, int, bool> pasable;

		public Buscador(int ancho, int alto, Func<int, int, bool> pasable)
		{
			this.ancho = ancho;
			this.alto = alto;
			this.pasable = pasable;
		}

		static int X(int c) => c & 0xff;
		static int Y(int c) => (c >> 8) & 0xff;
		int Celda(int x, int y) => (((x % ancho) + ancho) % ancho) | ((((y % alto) + alto) % alto) << 8);
		int Distancia(int a, int b) => Logica.Terreno.Distancia.Toroidal(X(a), Y(a), X(b), Y(b), ancho, alto);
		bool Libre(int c) => pasable(X(c), Y(c));

		int Delta(int desde, int hasta, int tam)
		{
			var d = hasta - desde;
			return d > tam / 2 ? d - tam : d < -(tam / 2) ? d + tam : d;
		}

		// FUN_0045b44d: línea recta del nodo al objetivo. Llega → banderas |= 0xf0 y costo += 2·max(|dx|, |dy|). Choca → banderas |= 0x10 y
		// el lado del choque, contacto = la última celda libre.
		bool LineaRecta(Nodo n, int objetivo)
		{
			int x = X(n.Celda), y = Y(n.Celda), ux = x, uy = y;
			int dx = Delta(x, X(objetivo), ancho), dy = Delta(y, Y(objetivo), alto);
			if (dx == 0 && dy == 0)
			{
				n.Banderas |= 0xf0;
				return true;
			}

			int sx = dx > 0 ? 1 : -1, sy = dy > 0 ? 1 : -1;
			int ax = Math.Abs(dx), ay = Math.Abs(dy);
			if (ay < ax)
			{
				var e = -ax;
				for (var k = ax; k != 0; k--)
				{
					e += 2 * ay;
					x += sx;
					if (e >= 0)
					{
						e -= 2 * ax;
						y += sy;
					}

					(x, y) = (X(Celda(x, y)), Y(Celda(x, y)));
					if (!pasable(x, y))
						return Choque(n, ux, uy, x, y);
					(ux, uy) = (x, y);
				}
			}
			else
			{
				var e = -ay;
				for (var k = ay; k != 0; k--)
				{
					e += 2 * ax;
					y += sy;
					if (e >= 0)
					{
						e -= 2 * ay;
						x += sx;
					}

					(x, y) = (X(Celda(x, y)), Y(Celda(x, y)));
					if (!pasable(x, y))
						return Choque(n, ux, uy, x, y);
					(ux, uy) = (x, y);
				}
			}

			n.Banderas |= 0xf0;
			n.Costo = (byte)(n.Costo + 2 * Math.Max(ax, ay));
			return true;
		}

		bool Choque(Nodo n, int ux, int uy, int x, int y)
		{
			n.Banderas |= 0x10;
			n.Contacto = ux | uy << 8;
			var dx = Delta(ux, x, ancho);
			var dy = Delta(uy, y, alto);
			n.Banderas |= (byte)(dx > 0 ? 8 : dx < 0 ? 2 : 0);
			n.Banderas |= (byte)(dy > 0 ? 4 : dy < 0 ? 1 : 0);
			return false;
		}

		// FUN_0045af12: hijo en la celda `celda` (llegó por el contacto `llegada`), intercalado sobre el hijo previo de esa mano
		Nodo Hijo(Nodo n, int celda, int llegada, int mano)
		{
			var h = new Nodo { Celda = celda, Llegada = llegada, Contacto = celda, Padre = n, Profundidad = (byte)(n.Profundidad + 1) };
			var previo = n.Hijo[mano];
			h.Hijo[mano] = previo;
			if (previo != null)
				previo.Padre = h;
			n.Hijo[mano] = h;
			h.Costo = (byte)(n.Costo + Distancia(n.Celda, celda));
			return h;
		}

		// FUN_0045aff1: devuelve si hay tramo y sus puntos de paso en orden (el último es el objetivo o la celda más cercana alcanzada); el árbol
		// lo libera el exe al terminar (FUN_0045afb3), aquí el recolector
		public (bool Ok, List<int> Puntos) Tramo(int origen, int destino)
		{
			int mejorCelda = origen, maxProf = 6, objetivo = destino;
			while (true)
			{
				var raiz = new Nodo { Celda = origen, Llegada = Ninguna, Contacto = origen };
				var mejoro = false;
				var puntos = new List<int> { objetivo };
				int retrocesos = 0;
				Nodo mejor = null;
				var n = raiz;
				while (true)
				{
					// visita (LAB_0045b087)
					if ((n.Banderas & 0x10) == 0 && LineaRecta(n, objetivo) && (mejor == null || n.Costo < mejor.Costo))
						mejor = n;

					var traza = n;
					while (traza != null && (traza.Banderas & 0x60) == 0x60)
						traza = traza.Padre;
					if (traza != null)
					{
						n = Recorrer(traza, objetivo, destino, maxProf, ref mejorCelda, ref mejoro) ?? traza;
						continue;
					}

					if (mejor == null)
						break;
					maxProf = 0x14;
					if (mejor.Padre == null)
						return (true, puntos);
					if (retrocesos > 0x13)
						return (false, new List<int>());
					retrocesos++;
					puntos.Insert(0, mejor.Celda);
					objetivo = mejor.Celda;
					n = mejor.Padre;
					n.Banderas = 0;
					mejor = null;
				}

				if (!mejoro)
					return (false, new List<int>());
				destino = mejorCelda;
				objetivo = mejorCelda;
			}
		}

		// FUN_0045c720: encadena tramos desde `origen` hacia `destino`; se detiene al llegar, si un tramo falla o si el costo (suma de
		// distancias recorridas) pasa de 499. Devuelve la celda alcanzada y los puntos de paso recorridos.
		public (int Llegada, List<int> Puntos) Ruta(int origen, int destino)
		{
			var actual = origen;
			var costo = 0;
			var puntos = new List<int>();
			while (actual != destino)
			{
				var (ok, tramo) = Tramo(actual, destino);
				if (!ok || costo > 499)
					break;
				foreach (var p in tramo)
				{
					costo += Distancia(actual, p);
					actual = p;
					puntos.Add(p);
				}
			}

			return (actual, puntos);
		}

		/// <summary>FUN_0045c488 sin la consulta de zonas: si la distancia en línea (byte de FUN_0045ad35) ya no cabe bajo
		/// <paramref name="tope"/>, falso; si no, encadena tramos hacia el destino sumando el byte de la distancia de cada paso mientras la
		/// suma sea &lt; 255. Verdadero si llega con costo &lt; tope; falso si un tramo falla o la suma llega a 255.</summary>
		public bool Costo(int origen, int destino, int tope, out int costo)
		{
			costo = 0;
			if ((short)(Distancia(origen, destino) & 0xff) >= (short)tope)
				return false;
			do
			{
				if (origen == destino)
					return (short)costo < (short)tope;
				var (ok, tramo) = Tramo(origen, destino);
				if (!ok)
					return false;
				foreach (var p in tramo)
				{
					costo = (short)(costo + (Distancia(origen, p) & 0xff));
					origen = p;
				}
			} while ((short)costo < 0xff);

			return false;
		}

		// un recorrido del contorno desde el contacto de `n` con su siguiente mano; devuelve el hijo creado (o null si se abandona)
		Nodo Recorrer(Nodo n, int objetivo, int destino, int maxProf, ref int mejorCelda, ref bool mejoro)
		{
			int dir = DireccionInicial[n.Banderas & 0xf], giro, mano;
			if ((n.Banderas & 0x20) != 0)
			{
				giro = -1;
				mano = 0;
				n.Banderas |= 0x40;
			}
			else
			{
				giro = 1;
				mano = 1;
				n.Banderas |= 0x20;
			}

			int vueltas = 0, pasos = 0, contacto = n.Contacto, llegada = n.Llegada;
			int Probar(int d, int c) => Celda(X(c) + Contorno[4 * (d + mano * 8)], Y(c) + Contorno[4 * (d + mano * 8) + 1]);

			var cand = Probar(dir, contacto);
			var etapa = Libre(cand) ? 1 : 0;   // 1 = girar (LAB_0045b30e), 0 = pegado a la pared (LAB_0045b1ee)
			while (true)
			{
				if (etapa == 0)
				{
					var c2 = Celda(X(contacto) + Contorno[4 * (dir + mano * 8) + 2], Y(contacto) + Contorno[4 * (dir + mano * 8) + 3]);
					if (!Libre(c2))
					{
						vueltas++;
						dir = (dir - giro) & 7;
						if (vueltas >= 5)
							return null;
						etapa = 2;
						continue;
					}

					if (c2 == llegada)
						return null;
					contacto = c2;
					if (Distancia(c2, destino) < Distancia(mejorCelda, destino))
					{
						mejorCelda = c2;
						mejoro = true;
					}

					var c3 = Celda(X(c2) + Paso[2 * dir], Y(c2) + Paso[2 * dir + 1]);
					if (!Libre(c3))
					{
						etapa = 2;
						continue;
					}

					cand = c3;
				}
				else if (etapa == 1)
				{
					dir = (dir + giro) & 7;
					etapa = 2;
					continue;
				}
				else
				{
					if (pasos > 39)
						return null;
					pasos++;
					cand = Probar(dir, contacto);
					if (!Libre(cand))
					{
						etapa = 0;
						continue;
					}
				}

				// salida del contorno (joined_r0x0045b305)
				if (cand == llegada)
					return null;
				if (vueltas < 1)
				{
					int celda;
					if (cand == objetivo)
						celda = contacto;
					else
					{
						if (maxProf <= n.Profundidad)
							return null;
						celda = cand;
					}

					return Hijo(n, celda, contacto, mano);
				}

				vueltas--;
				etapa = 1;
			}
		}
	}
}
