using System;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>El iterador de relleno del generador (objeto de 0x30 B: FUN_004315e0 lo inicia, FUN_0043165a agrega celdas, FUN_004316e9 marca, FUN_00431727
	/// consulta y FUN_004317a6 / FUN_004318eb expanden): una cola de celdas, un mapa de visitadas y un predicado. Cada <see cref="Siguiente"/> expande
	/// el nodo del cursor (si quedan por debajo del <see cref="Tope"/>), agrega sus vecinas libres que cumplen el predicado y entrega sus coordenadas.</summary>
	public sealed class RellenoExe
	{
		/// <summary>DAT_004bb668: (dx, dy) de las direcciones 1–8 (las cuatro ortogonales y luego las diagonales); la 0 no se usa.</summary>
		public static readonly (int X, int Y)[] Direcciones = { (0, 0), (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) };

		readonly int ancho, alto;
		public Infra.ColaCeldas Cola { get; } = new();

		/// <summary>+0: el contador que lleva el llamador (el número de anillo).</summary>
		public int Anillo { get; set; }

		/// <summary>+4: nodos ya expandidos.</summary>
		public int Expandidos { get; private set; }

		/// <summary>+0xc: cuántos nodos puede haber expandido (lo sube el llamador).</summary>
		public int Tope { get; set; }

		/// <summary>+0x10 y +0x11: primera (1) y última + 1 (9 = ocho vecinas; 5 = solo las ortogonales) de <see cref="Direcciones"/>.</summary>
		public int Primera { get; set; } = 1;

		/// <summary>+0x11.</summary>
		public int Fin { get; set; } = 9;

		/// <summary>+0x24: el predicado de las celdas que entran.</summary>
		public Func<int, int, bool> Predicado { get; set; }

		public RellenoExe(int ancho, int alto)
		{
			this.ancho = ancho;
			this.alto = alto;
		}

		public int Cuenta => Cola.Cuenta;

		/// <summary>FUN_00431616: sin celdas ni marcas, y el anillo, los expandidos y el tope en 0.</summary>
		public void Vaciar()
		{
			Cola.Limpiar();
			Anillo = 0;
			Expandidos = 0;
			Tope = 0;
		}

		/// <summary>FUN_0043165a.</summary>
		public void Agregar(int x, int y, uint dato = 0)
		{
			Cola.Agregar((short)x, (short)y, dato, (short)ancho, (short)alto);
		}

		/// <summary>FUN_0043176b: el índice de la celda (envuelta una vez) en la cola, o −1.</summary>
		public int BuscarNodo(int x, int y)
		{
			(x, y) = Envolver(x, y);
			for (var i = 0; i < Cola.Celdas.Count; i++)
				if (Cola.Celdas[i].X == x && Cola.Celdas[i].Y == y)
					return i;
			return -1;
		}

		/// <summary>FUN_004316e9: marca la celda (envuelta una vez) como visitada sin encolarla.</summary>
		public void Marcar(int x, int y) => Cola.Marcar((short)x, (short)y, (short)ancho, (short)alto);

		/// <summary>FUN_00431727.</summary>
		public bool Marcada(int x, int y)
		{
			(x, y) = Envolver(x, y);
			return Cola.Marcada(x, y);
		}

		(int, int) Envolver(int x, int y) => (x < 0 ? x + ancho : x >= ancho ? x - ancho : x, y < 0 ? y + alto : y >= alto ? y - alto : y);

		/// <summary>+0x28 (FUN_004318eb): predicado (x, y, índice del nodo que se expande), el «padre» de la vecina.</summary>
		public Func<int, int, int, bool> PredicadoPadre { get; set; }

		/// <summary>FUN_004317a6: expande un nodo y devuelve sus coordenadas, o false si no quedan por debajo del tope.</summary>
		public bool Siguiente(out int x, out int y) => Expandir(out x, out y, (nx, ny) => Predicado(nx, ny));

		/// <summary>FUN_004318eb: como <see cref="Siguiente"/> con el predicado de +0x28, que recibe también el nodo que se expande.</summary>
		public bool SiguienteConPadre(out int x, out int y) => Expandir(out x, out y, (nx, ny) => PredicadoPadre(nx, ny, Cola.Cursor));

		/// <summary>FUN_00431a34: como <see cref="Siguiente"/> con el predicado de +0x2c, que recibe un argumento más.</summary>
		public bool SiguienteConExtra(out int x, out int y, int extra, Func<int, int, int, bool> predicado) =>
			Expandir(out x, out y, (nx, ny) => predicado(nx, ny, extra));

		bool Expandir(out int x, out int y, Func<int, int, bool> acepta)
		{
			x = y = 0;
			if (Expandidos >= Tope)
				return false;
			var nodo = Cola.Celdas[Cola.Cursor];
			x = nodo.X;
			y = nodo.Y;
			for (var i = Primera; i < Fin; i++)
			{
				var (nx, ny) = Envolver(x + Direcciones[i].X, y + Direcciones[i].Y);
				if (!Cola.Marcada(nx, ny) && acepta(nx, ny))
				{
					Cola.Agregar((short)nx, (short)ny, (uint)Cola.Cursor + 1, (short)ancho, (short)alto);   // Dato = índice del padre + 1: 0 = sin padre (el puntero nulo del exe)
				}
			}

			Cola.Cursor++;
			Expandidos++;
			return true;
		}

		/// <summary>FUN_00435c1e: relleno por anillos desde (x, y) con el predicado dado; devuelve las celdas alcanzadas (la cuenta encolada) tras
		/// <paramref name="max"/> anillos.</summary>
		public static int Contar(int ancho, int alto, int x, int y, int max, Func<int, int, bool> predicado)
		{
			var r = new RellenoExe(ancho, alto) { Predicado = predicado };
			r.Agregar(x, y);
			r.Anillo++;
			r.Tope = r.Cuenta;
			max &= 0xff;
			while (r.Anillo <= max)
			{
				while (r.Siguiente(out _, out _)) { }
				r.Anillo++;
				r.Tope = r.Cuenta;
			}

			return r.Cuenta;
		}

		/// <summary>FUN_00434d53: ¿es un estanque? Si (x0, y0) es tierra (banda &gt; 3), sí. Si no, relleno por el agua (banda &lt; 4) sin pasar por la celda
		/// (ax, ay): mientras haya celdas por expandir y no pasen de las expandidas + 1, sigue; si el agua se acaba, la eleva toda (Alisado.Sube por cada
		/// celda alcanzada) y devuelve true; si crece más, false.</summary>
		// FUN_00431c7d: la banda de la celda inicial decide (> 3 = mar)
		public static bool Estanque(Mundo mundo, int ax, int ay, int x0, int y0)
		{
			if (Logica.Terreno.TerrenoMutable.Banda(mundo.Celda(x0, y0) & 0xff) > 3)
				return true;
			var r = new RellenoExe(mundo.Ancho, mundo.Alto)
			{
				Predicado = (cx, cy) => Logica.Terreno.TerrenoMutable.Banda(mundo.CeldaCruda(cx, cy) & 0xff) < 4
			};
			r.Agregar(x0, y0);
			r.Marcar(ax, ay);
			r.Tope = 1;
			while (true)
			{
				if (!r.Siguiente(out _, out _) || r.Cuenta <= r.Tope)
					break;
				r.Tope++;
				if (r.Cuenta > r.Tope)
					return false;
			}

			var mapa = new MapaGenerador(mundo);
			foreach (var c in r.Cola.Celdas)
				Logica.Terreno.Alisado.Sube(mapa, c.X, c.Y);   // FUN_00434d33 (envuelve a FUN_0043d153) por cada celda alcanzada
			return true;
		}

		/// <summary>FUN_00434e17: recorre el mapa fila a fila; en cada celda de agua (banda &lt; 4) con vecinas de tierra (banda &gt; 3) en lados opuestos o en
		/// esquina, si el agua que queda al otro lado de la celda no es un estanque (<see cref="Estanque"/> = false), baja (FUN_00434df9 = dos
		/// <see cref="Logica.Terreno.Alisado.Baja"/>) las dos celdas de tierra, para que la costa no quede en una lengua de un solo ancho.</summary>
		public static void SuavizarCostas(Mundo m)
		{
			var mapa = new MapaGenerador(m);
			bool Agua(int x, int y) => Logica.Terreno.TerrenoMutable.Banda(m.Celda(x, y) & 0xff) < 4;
			bool Tierra(int x, int y) => Logica.Terreno.TerrenoMutable.Banda(m.Celda(x, y) & 0xff) > 3;
			void Baja2(int a, int b, int c, int d)   // FUN_00434df9: dos veces FUN_00434d43 (envuelve a FUN_0043d1ca)
			{
				Logica.Terreno.Alisado.Baja(mapa, a, b);
				Logica.Terreno.Alisado.Baja(mapa, c, d);
			}

			bool E(int ax, int ay, int x0, int y0) => Estanque(m, ax, ay, x0, y0);

			for (var y = 0; y < m.Alto; y++)
				for (var x = 0; x < m.Ancho; x++)
				{
					if (!Agua(x, y))
						continue;
					if (Tierra(x - 1, y))
					{
						if (Tierra(x + 1, y) && !E(x, y, x, y - 1) && !E(x, y, x, y + 1))
							Baja2(x - 1, y, x + 1, y);
						if (Tierra(x, y + 1) && !E(x, y, x - 1, y + 1))
							Baja2(x - 1, y, x, y + 1);
						if (Tierra(x, y - 1) && !E(x, y, x - 1, y - 1))
							Baja2(x - 1, y, x, y - 1);
					}

					if (Tierra(x, y - 1))
					{
						if (Tierra(x, y + 1) && !E(x, y, x - 1, y) && !E(x, y, x + 1, y))
							Baja2(x, y - 1, x, y + 1);
						if (Tierra(x + 1, y) && !E(x, y, x + 1, y - 1))
							Baja2(x, y - 1, x + 1, y);
					}

					if (Tierra(x + 1, y) && Tierra(x, y + 1) && !E(x, y, x + 1, y + 1))
						Baja2(x + 1, y, x, y + 1);
				}
		}
	}
}
