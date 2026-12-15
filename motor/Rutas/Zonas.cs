using System;
using System.Collections.Generic;

namespace OpenArsenal.Motor.Rutas
{
	// CAPA DE ZONAS (FUN_00431ced, al cargar la partida): componentes conexas de 4 vecinos sobre el toroide, separando TIERRA (banda del
	// tile > 3, FUN_0043203e) de AGUA (≤ 3). Rejilla u16 por celda (DAT_004ca1c4); cada componente nueva toma el siguiente número y se
	// marca con OR en sus celdas; una celda cuenta como "sin zona" si su byte bajo es 0, así que el número 256 se vuelve a numerar como
	// cualquier celda libre. Se consulta con & 0xff (FUN_00431fce). El relleno paso a paso es FUN_004317a6 con el predicado de la componente
	// (agua = FUN_00431cc2 sobre la rejilla; la zona de mar más grande, banda < 4, es Mar).
	public sealed class Zonas
	{
		// 0x4bb668: direcciones 1–4 del relleno (FUN_00431ced fija el tope del recorrido en 5; las diagonales 5–8 no cuentan)
		static readonly (int X, int Y)[] Vecinos = { (0, -1), (1, 0), (0, 1), (-1, 0) };

		readonly ushort[] zona;
		readonly int ancho, alto;

		/// <summary>DAT_004c9954: la zona de AGUA más grande (0 si no hay agua).</summary>
		public int Mar { get; }

		/// <summary>DAT_004ca100: por zona (en orden de numeración) su celda inicial y su tamaño tal como lo cuenta el exe (celdas + 1).</summary>
		public readonly List<(int X, int Y, int Tamano)> Lista = new();

		/// <param name="banda">banda del tile de la celda (FUN_004320b1).</param>
		public Zonas(int ancho, int alto, Func<int, int, int> banda)
		{
			this.ancho = ancho;
			this.alto = alto;
			zona = new ushort[ancho * alto];
			var visto = new bool[ancho * alto];
			var cola = new Queue<int>();
			int numero = 0, mayor = 0;
			for (var y = 0; y < alto; y++)
			for (var x = 0; x < ancho; x++)
			{
				if ((zona[y * ancho + x] & 0xff) != 0)
					continue;
				numero++;
				zona[y * ancho + x] |= (ushort)numero;
				var tierra = banda(x, y) > 3;
				Array.Clear(visto);
				visto[y * ancho + x] = true;
				cola.Enqueue(y * ancho + x);
				var tamano = 1;
				while (cola.Count > 0)
				{
					var c = cola.Dequeue();
					int cx = c % ancho, cy = c / ancho;
					foreach (var (dx, dy) in Vecinos)
					{
						int nx = (cx + dx + ancho) % ancho, ny = (cy + dy + alto) % alto, i = ny * ancho + nx;
						if (visto[i] || (banda(nx, ny) > 3) != tierra)
							continue;
						visto[i] = true;
						cola.Enqueue(i);
					}

					zona[c] |= (ushort)numero;
					tamano++;
				}

				Lista.Add((x, y, tamano));
				if (!tierra && (ushort)mayor < (ushort)tamano)
				{
					Mar = (ushort)numero;   // FUN_00431c67: la zona de mar más grande
					mayor = tamano;
				}
			}
		}

		/// <summary>FUN_00430e46 sobre la capa de zonas: |= bits en la celda (envuelta).</summary>
		public void Poner(int x, int y, int bits) =>
			zona[(((y % alto) + alto) % alto) * ancho + ((x % ancho) + ancho) % ancho] |= (ushort)bits;

		/// <summary>Valor crudo de la rejilla (u16).</summary>
		/// <summary>Suma <paramref name="delta"/> a la palabra de la celda (u16 con envoltura aritmética): el generador cuenta con 0x100 las regiones
		/// de construcción que se solapan.</summary>
		public void Sumar(int x, int y, int delta) =>
			zona[(((y % alto) + alto) % alto) * ancho + ((x % ancho) + ancho) % ancho] += (ushort)delta;

		/// <summary>Deja en la palabra de la celda solo los bits de <paramref name="mascara"/> (&amp;=).</summary>
		public void Y(int x, int y, int mascara) =>
			zona[(((y % alto) + alto) % alto) * ancho + ((x % ancho) + ancho) % ancho] &= (ushort)mascara;

		public int Cruda(int x, int y) => zona[(((y % alto) + alto) % alto) * ancho + ((x % ancho) + ancho) % ancho];

		/// <summary>FUN_00430ce6(…, 0xff): la zona de la celda.</summary>
		public int De(int x, int y) => Cruda(x, y) & 0xff;

		/// <summary>FUN_00431fce: ¿las dos celdas están en la misma zona? FUN_00431f8e es la misma pregunta con las coordenadas envueltas
		/// (FUN_00430ce6); sus llamadores pasan celdas dentro del mapa, así que es esta.</summary>
		public bool Misma(int ax, int ay, int bx, int by) => De(ax, ay) == De(bx, by);
	}
}
