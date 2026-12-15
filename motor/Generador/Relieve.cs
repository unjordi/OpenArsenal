using System.Collections.Generic;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>Un caminante del relieve (nodo de 12 bytes de la lista DAT_004ca288): celda, tipo (1 = sube, 2 = excava), vida y siguiente.</summary>
	public sealed class Caminante
	{
		public int X, Y, Tipo, Vida;
		public Caminante Siguiente;
	}

	/// <summary>El relieve del generador de mapas ("rise mountains"): la rejilla de alturas DAT_004ca280, los caminantes al azar que la suben y la excavan,
	/// y su conversión a tiles. La lista enlazada se modela con sus nodos y su cola como el exe, incluida la baja que solo vale para el primero
	/// (FUN_00434bc4 enlaza la cabeza con el siguiente del nodo que muere, sea cual sea).</summary>
	public sealed class Relieve
	{
		readonly Mundo mundo;
		readonly Logica.RandCrt crt;
		readonly ushort[] alturas;

		/// <summary>La cabeza fija de la lista (DAT_004ca288) y la cola (DAT_004ca28c).</summary>
		public readonly Caminante Cabeza = new();
		public Caminante Cola;

		/// <summary>DAT_004ca27c: caminantes dados de alta desde el último reinicio.</summary>
		public int Altas;

		/// <summary>DAT_004bbe6c: las alturas se dividen entre esto al volver tile y el tope de altura es 7 × esto.</summary>
		public int Divisor = 2;

		/// <summary>DAT_004bbe68: la vida con que nace cada caminante.</summary>
		public int Vida = 4;

		/// <summary>DAT_004ca1d8: tile en que nace un caminante hijo (0 = los caminantes suben o excavan donde pisan).</summary>
		public int Modo;

		public Relieve(Mundo mundo, Logica.RandCrt crt)
		{
			this.mundo = mundo;
			this.crt = crt;
			alturas = new ushort[mundo.Ancho * mundo.Alto];
			Reiniciar();
		}

		/// <summary>FUN_0043aba1: la rejilla de alturas nueva con toda celda en Divisor · 4 y la lista de caminantes vacía (la cola en la cabeza). FUN_0043ac11, que
		/// libera ambas, no tiene efecto aquí.</summary>
		public void Reiniciar()
		{
			System.Array.Fill(alturas, (ushort)(Divisor << 2));
			Cabeza.Siguiente = null;
			Cola = Cabeza;
		}

		public int Altura(int x, int y) => alturas[Indice(x, y)];   // FUN_00430d64
		public void PonerAltura(int x, int y, int v) => alturas[Indice(x, y)] = (ushort)v;   // FUN_00430ea8

		// una envoltura por eje, como el exe
		int Indice(int x, int y)
		{
			x = x < 0 ? x + mundo.Ancho : x >= mundo.Ancho ? x - mundo.Ancho : x;
			y = y < 0 ? y + mundo.Alto : y >= mundo.Alto ? y - mundo.Alto : y;
			return y * mundo.Ancho + x;
		}

		static readonly (int X, int Y)[] Vecinas = { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) };   // 0x4bb66a

		/// <summary>FUN_00434937: sube la altura de la celda en 1 mientras su byte sea menor que 7 × Divisor y sigue por las 8 vecinas más bajas que ella.</summary>
		public void Subir(int x, int y)
		{
			var v = Altura(x, y);
			if ((v & 0xff) < Divisor * 7)
				PonerAltura(x, y, (byte)v + 1);
			foreach (var (dx, dy) in Vecinas)
				if ((ushort)Altura(x + dx, y + dy) < (ushort)(v & 0xff))
					Subir(x + dx, y + dy);
		}

		/// <summary>FUN_004349c3: baja la altura de la celda en 1 si no es 0 y sigue por las 8 vecinas más altas que su valor anterior.</summary>
		public void Excavar(int x, int y)
		{
			var b = (byte)Altura(x, y);
			if (b != 0)
				PonerAltura(x, y, (byte)(b - 1));
			foreach (var (dx, dy) in Vecinas)
				if (b < (ushort)Altura(x + dx, y + dy))
					Excavar(x + dx, y + dy);
		}

		/// <summary>FUN_00434aa7: un caminante nuevo al final de la lista, su celda envuelta pasa al tile de su tipo (FUN_00430dd9).</summary>
		public Caminante Nuevo(int tipo, int x, int y)
		{
			x = x < 0 ? x + mundo.Ancho : x >= mundo.Ancho ? x - mundo.Ancho : x;
			y = y < 0 ? y + mundo.Alto : y >= mundo.Alto ? y - mundo.Alto : y;
			var c = new Caminante { X = x, Y = y, Tipo = tipo, Vida = Vida };
			Cola.Siguiente = c;
			Cola = c;
			mundo.PonerCelda(x, y, mundo.Celda(x, y) & 0xff00 | (byte)tipo);
			Altas++;
			return c;
		}

		/// <summary>FUN_00434c48(modo, límite): las pasadas del relieve. Altas = 0 y Modo = <paramref name="modo"/> (DAT_004ca27c, DAT_004ca1d8); cada pasada
		/// da un paso a los caminantes de la lista en su orden (hasta 1000, y se corta al llegar las altas al límite, comparado como short con ushort) y,
		/// cuando no queda ninguno o las altas llegan al límite, quita los que queden (FUN_00434bc4) y deja la cola en la cabeza. La pantalla de entre
		/// pasadas (FUN_004098c2, el bucle del programa) no está en el Motor.</summary>
		public void Pasadas(int modo, int limite)
		{
			Altas = 0;
			Modo = modo;
			for (;;)
			{
				var n = 0;
				if (Cabeza.Siguiente != null)
				{
					var c = Cabeza.Siguiente;
					do
					{
						if ((short)limite == (ushort)Altas || n > 999)
							break;
						var siguiente = c.Siguiente;
						Caminar(c);
						n++;
						c = siguiente;
					} while (c != null);
				}

				if (Cabeza.Siguiente == null || (short)limite == (ushort)Altas)
				{
					while (Cabeza.Siguiente is { } q)
						Quitar(q);
					Cola = Cabeza;
					return;
				}
			}
		}

		/// <summary>FUN_00434bc4: la cabeza enlaza con el siguiente del caminante dado.</summary>
		public void Quitar(Caminante c) => Cabeza.Siguiente = c.Siguiente;

		/// <summary>FUN_00434bd1: hasta 100 celdas al azar (rand() del CRT: x, luego y) buscando una cuyo tile sea <paramref name="buscado"/>; si la encuentra
		/// antes del intento 100, nace ahí un caminante de <paramref name="tipo"/>.</summary>
		public void Sembrar(int buscado, int tipo)
		{
			int x = 0, y = 0, n = 0;
			do
			{
				x = crt.Siguiente(mundo.Ancho);
				y = crt.Siguiente(mundo.Alto);
				n++;
				if ((mundo.Celda(x, y) & 0x1ff) == buscado) break;
			} while (n < 100);

			if (n < 100)
				Nuevo(tipo, x, y);
		}

		/// <summary>FUN_00434b0f: un paso del caminante: una vecina ortogonal al azar (rand(4): arriba, izquierda, abajo, derecha); si su tile es el del Modo nace ahí un
		/// hijo de su tipo; si no, con Modo 0 y el tile de su tipo, sube (tipo 1) o excava; y pierde una vida (a 0 se da de baja).</summary>
		public void Caminar(Caminante c)
		{
			int x = c.X, y = c.Y;
			switch (crt.Siguiente(4))
			{
				case 0: y--; break;
				case 1: x--; break;
				case 2: y++; break;
				case 3: x++; break;
			}

			if ((mundo.Celda(x, y) & 0x1ff) == Modo)
				Nuevo(c.Tipo, x, y);
			else if (Modo == 0 && (mundo.Celda(x, y) & 0x1ff) == c.Tipo)
			{
				if (c.Tipo == 1) Subir(x, y);
				else Excavar(x, y);
			}

			if (--c.Vida == 0)
				Quitar(c);
		}

		static readonly int[] TileLleno = { 0x0f, 0x1f, 0x2f, 0x3f, 0x8f, 0xaf, 0xcf, 0xff };   // 0x4bb9c0

		/// <summary>FUN_00434cd5: cada celda toma el tile lleno de su altura / Divisor.</summary>
		public void AlturasATiles()
		{
			for (var y = 0; y < mundo.Alto; y++)
				for (var x = 0; x < mundo.Ancho; x++)
					mundo.PonerCelda(x, y, mundo.Celda(x, y) & 0xff00 | TileLleno[Altura(x, y) / Divisor]);
		}

		/// <summary>FUN_00434a44: marca con 0xf000 (palabra |=) el cuadrado de lado 2·r − 1 centrado en la celda.</summary>
		public static void MarcarCuadro(Mundo mundo, int x, int y, int r)
		{
			for (var j = 1 - r; j < r; j++)
				for (var i = 1 - r; i < r; i++)
					mundo.PonerCelda(x + i, y + j, mundo.Celda(x + i, y + j) | 0xf000);   // FUN_00430e46
		}
	}
}
