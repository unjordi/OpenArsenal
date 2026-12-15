using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Terreno
{
	// TERRITORIO (docs/diseno-juego.md §Territorio): capa por celda DAT_004ca1c8 = dueño (−1 libre); cada celda nueva suma al contador de
	// territorios del jugador (estadística 0x4c876c + 0x68·j).
	//  · el edificio reclama su huella n×n (FUN_0040a712, sobrescribe) y se EXPANDE (FUN_0040aae1): BFS por los 8 vecinos hasta `anillos`
	//    (DAT_004b8092 = 6), tomando celdas libres o propias de tierra (banda > 1, FUN_0040a82e); no atraviesa territorio ajeno.
	//  · pisar (FUN_0040a7ce / FUN_00425e78): dueños ajenos (u hostiles) bajo una huella.
	public sealed class Territorio
	{
		readonly int ancho, alto;
		readonly int[] dueno;
		readonly ushort[] capa;   // la palabra de la rejilla del exe: dueño | bordes << 8 (FUN_0040a8be), 0xff libre
		readonly Func<int, int, bool> dentro;
		readonly bool toroidal;
		readonly Dictionary<int, int> cuenta = new Dictionary<int, int>();

		public event Action<int, int> Cambio;

		public Territorio(int ancho, int alto, Func<int, int, bool> dentro)
		{
			this.ancho = ancho;
			this.alto = alto;
			this.dentro = dentro;
			dueno = new int[ancho * alto];
			capa = new ushort[ancho * alto];
			for (var i = 0; i < dueno.Length; i++)
				(dueno[i], capa[i]) = (-1, 0xff);
		}

		/// <summary>Mundo TOROIDAL (el Motor): toda coordenada se envuelve una vez por eje, como FUN_00430ce6/FUN_00430ea8 y los vecinos de
		/// FUN_004318eb.</summary>
		public Territorio(int ancho, int alto) : this(ancho, alto, (_, _) => true) => toroidal = true;

		(int X, int Y) Envolver(int x, int y)
		{
			if (!toroidal)
				return (x, y);
			if (x < 0) x += ancho; else if (x >= ancho) x -= ancho;
			if (y < 0) y += alto; else if (y >= alto) y -= alto;
			return (x, y);
		}

		bool Dentro(ref int x, ref int y)
		{
			(x, y) = Envolver(x, y);
			return dentro(x, y);
		}

		public int Dueno(int x, int y) => Dentro(ref x, ref y) ? dueno[x + y * ancho] : -1;

		/// <summary>La palabra de la rejilla DAT_004ca1c8 en esa celda: dueño | máscara de vecinos ortogonales del mismo dueño &lt;&lt; 8 (1 N,
		/// 2 O, 4 S, 8 E) en las celdas del último reparto; 0xff libre.</summary>
		public int Capa(int x, int y) => Dentro(ref x, ref y) ? capa[x + y * ancho] : 0xff;
		public int Cuenta(int j) => cuenta.TryGetValue(j, out var v) ? v : 0;

		/// <summary>La rejilla entera (fila mayor) y los contadores, para guardarlos.</summary>
		public (int[] Capas, (int Dueno, int Cuenta)[] Cuentas) Exportar() =>
			(capa.Select(c => (int)c).ToArray(), cuenta.OrderBy(c => c.Key).Select(c => (c.Key, c.Value)).ToArray());

		public void Restaurar(int[] capas, IEnumerable<(int Dueno, int Cuenta)> cuentas)
		{
			for (var i = 0; i < capa.Length; i++)
				(capa[i], dueno[i]) = ((ushort)capas[i], (capas[i] & 0xff) == 0xff ? -1 : capas[i] & 0xff);
			cuenta.Clear();
			foreach (var (d, c) in cuentas)
				cuenta[d] = c;
		}

		void Poner(int x, int y, int p)
		{
			var i = x + y * ancho;
			var viejo = dueno[i];
			if (p < 0 || p >= 8)   // el exe escribe 0xff (un edificio sin dueño reclama «libre»; su contador cae fuera de los 8)
			{
				if (viejo >= 0)
				{
					cuenta[viejo] = Cuenta(viejo) - 1;
					Cambio?.Invoke(x, y);
				}

				(dueno[i], capa[i]) = (-1, 0xff);
				return;
			}

			if (viejo == p)
				return;
			if (viejo >= 0)
				cuenta[viejo] = Cuenta(viejo) - 1;
			dueno[i] = p;
			capa[i] = (ushort)p;
			cuenta[p] = Cuenta(p) + 1;
			Cambio?.Invoke(x, y);
		}

		public void Reclamar(int p, int x0, int y0, int n, bool respetarAjeno = false)
		{
			for (var j = 0; j < n; j++)
				for (var i = 0; i < n; i++)
				{
					int x = x0 + i, y = y0 + j;
					if (!Dentro(ref x, ref y))
						continue;
					var d = dueno[x + y * ancho];
					if (!(respetarAjeno && d >= 0 && d != p))
						Poner(x, y, p);
				}
		}

		// orden de los vecinos del primer anillo de la espiral 0x4bb668 (índices 1..8): N, E, S, O, NE, SE, SO, NO
		static readonly (int Dx, int Dy)[] Vecinos = { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) };

		// RE-INUNDACIÓN (FUN_0040aae1 al activarse/cambiar de dueño un edificio; FUN_0040a9d0 = todo el mapa al cargar):
		// 1. (solo por edificio) BORRA el territorio de la zona limpia (celdas con dueño → libres, contador −1).
		// 2. SEMILLAS, en orden: cada fuente reclama su huella n×n (FUN_0040a712: sobrescribe, ajusta contadores) y encola sus celdas.
		// 3. BFS SIMULTÁNEO por anillos (FUN_0040a8be, hasta `anillos` = DAT_004b8092 = 6): cada celda de la cola prueba sus 8 vecinos en el
		//    orden de Vecinos; uno no visitado entra si está libre o es del mismo dueño y es de tierra (banda > 1, FUN_0040a82e) y toma el
		//    dueño de la celda que lo alcanzó (el primero que llega gana). Rechazado ≠ visitado: otra fuente puede tomarlo después.
		// 4. BORDES: recorre todas las celdas encoladas en orden; la que no tiene ningún vecino ORTOGONAL del mismo dueño queda LIBRE —
		//    sin descontarla del contador (así lo hace el exe; los bits altos del borde para dibujar no se guardan aquí).
		public void Reinundar(IEnumerable<(int P, int X, int Y, int N)> fuentes, int anillos, Func<int, int, int> banda,
			(int X0, int Y0, int X1, int Y1)? zonaLimpia = null)
		{
			if (zonaLimpia is var (lx0, ly0, lx1, ly1))
				for (var yy = ly0; yy <= ly1; yy++)
					for (var xx = lx0; xx <= lx1; xx++)
					{
						int x = xx, y = yy;
						if (Dentro(ref x, ref y) && dueno[x + y * ancho] is >= 0 and <= 7)   // FUN_0040aae1: solo se borran los dueños < 8 (el 255 de los edificios del generador queda)
						{
							var i = x + y * ancho;
							cuenta[dueno[i]] = Cuenta(dueno[i]) - 1;
							(dueno[i], capa[i]) = (-1, 0xff);
							Cambio?.Invoke(x, y);
						}
					}

			var visto = new HashSet<(int, int)>();
			var cola = new List<(int X, int Y)>();
			foreach (var (p, x0, y0, n) in fuentes)
			{
				Reclamar(p, x0, y0, n);
				for (var j = 0; j < n; j++)
					for (var i = 0; i < n; i++)
					{
						int x = x0 + i, y = y0 + j;
						if (Dentro(ref x, ref y) && visto.Add((x, y)))
							cola.Add((x, y));
					}
			}

			var k = 0;
			for (var a = 1; a <= anillos; a++)
			{
				var fin = cola.Count;
				for (; k < fin; k++)
				{
					var (cx, cy) = cola[k];
					var d0 = dueno[cx + cy * ancho];
					var v0 = d0 < 0 ? 0xff : d0;   // la palabra del exe: libre y «sin dueño» son los dos 0xff (FUN_0040a82e: vecino > 7 o del mismo dueño)
					foreach (var (dx, dy) in Vecinos)
					{
						int x = cx + dx, y = cy + dy;
						if (!Dentro(ref x, ref y) || visto.Contains((x, y)))
							continue;
						var d = dueno[x + y * ancho];
						var dv = d < 0 ? 0xff : d;
						if (!(dv > 7 || dv == v0) || banda(x, y) <= 1)
							continue;
						if (dv != v0)
							Poner(x, y, d0);
						visto.Add((x, y));
						cola.Add((x, y));
					}
				}
			}

			foreach (var (x, y) in cola)
			{
				var o = dueno[x + y * ancho];
				var vo = o < 0 ? 0xff : o;
				var m = (Palabra(x, y - 1) == vo ? 1 : 0) | (Palabra(x - 1, y) == vo ? 2 : 0) | (Palabra(x, y + 1) == vo ? 4 : 0) | (Palabra(x + 1, y) == vo ? 8 : 0);
				if (m != 0)
				{
					capa[x + y * ancho] = (ushort)(m << 8 | vo);
					Cambio?.Invoke(x, y);   // la marca de la vista sale de los bordes, que cambian también sin cambiar de dueño
					continue;
				}

				if (o >= 0)
				{
					(dueno[x + y * ancho], capa[x + y * ancho]) = (-1, 0xff);  // sin tocar el contador (FUN_0040a8be)
					Cambio?.Invoke(x, y);
				}
				else
					capa[x + y * ancho] = 0xff;
			}
		}

		// el byte bajo de la palabra del exe en una celda (FUN_00430ce6 con 0xff): el dueño, 0xff si es libre
		int Palabra(int x, int y) => Dentro(ref x, ref y) ? (dueno[x + y * ancho] is var d && d >= 0 ? d : 0xff) : 0xff;
	}
}
