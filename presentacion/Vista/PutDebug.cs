using System;
using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Capa PutDebug del editor de escenarios (solo con DAT_004d6678 &amp; 8): las marcas de la lista de playas del generador (DAT_004c9110), las rutas navales
	/// del campamento local (DAT_004c83d0 + 0x20·jugador) y un punto por celda con el bit de una capa (DAT_004c914c).</summary>
	public static class PutDebug
	{
		/// <summary>FUN_0041f385: el constructor del objeto de la capa (lista de dibujo +9 = 7, y la bandera +8 = 8 del editor).</summary>
		public const int Capa = 7;
		public const int BanderaEditor = 8;   // +8 al construirse; darlo de alta en las listas (FUN_00468e5d) le suma 1
		public const int Tono = 10;           // FUN_0046bb72(color, 10)
		public const int Blanco = -1;         // DAT_004d3988

		/// <summary>La vista: FUN_0041ec05 parte (izq, ancho) y (arriba, alto) en celdas de 24 px; (DesdeX, DesdeY) = DAT_004d6708 y DAT_004d6704 (donde empieza la vista en
		/// la pantalla) y (Der, Abajo) = DAT_004d66c8 y DAT_004d66c4 (su borde); el mundo mide MundoAncho × MundoAlto celdas.</summary>
		public readonly record struct Vista(int Izq, int Ancho, int Arriba, int Alto, int DesdeX, int DesdeY, int Der, int Abajo, int MundoAncho, int MundoAlto);

		/// <summary>FUN_0041f3ac: marcas de la lista (FUN_0041ee72), rutas navales (FUN_0041ec57) y, si hay capa (DAT_004c914c ≠ 0), sus puntos (FUN_00431b7d). Las celdas son
		/// x | y &lt;&lt; 8; <paramref name="proyectar"/> es FUN_0047adbf (el centro de la celda en pantalla, FUN_0047acb2); <paramref name="dueno"/> el byte bajo del
		/// territorio de la celda (FUN_00430ce6, 0xff); <paramref name="capa"/> el conjunto de bits de la capa (8 palabras por fila); <paramref name="umbralX"/> y
		/// <paramref name="umbralY"/> la media anchura y la media altura del mundo en px (DAT_004c983c y DAT_004c9830).</summary>
		public static List<Primitiva> Dibujar(Vista v, IReadOnlyList<int> marcas, Func<int, int> dueno, int local, IReadOnlyList<(int A, int B)> rutas,
			Func<int, (int X, int Y)> proyectar, uint[] capa, int umbralX, int umbralY)
		{
			var salida = new List<Primitiva>();
			Marcas(salida, marcas, dueno, proyectar);
			Rutas(salida, v, local, rutas, proyectar, umbralX, umbralY);
			if (capa != null)
				Puntos(salida, v, capa);
			return salida;
		}

		/// <summary>FUN_0041ee72: por cada celda de la lista, un recuadro de 24 × 24 alrededor de su centro en el color de su dueño (blanco si no es de nadie).</summary>
		public static void Marcas(List<Primitiva> salida, IReadOnlyList<int> marcas, Func<int, int> dueno, Func<int, (int X, int Y)> proyectar)
		{
			foreach (var celda in marcas)
			{
				var d = dueno(celda) & 0xff;
				var color = d < 8 ? d : Blanco;
				var p = proyectar(celda);
				Recuadro(salida, p.X - 12, p.Y - 12, p.X + 11, p.Y + 11, color);
			}
		}

		/// <summary>FUN_0041ec57: con el recorte de la vista y el color del jugador local, cada ruta (par de celdas) marca sus dos extremos (recuadro y su número de orden como rótulo) y los une
		/// con una línea si su distancia en pantalla es menor que la media anchura y la media altura del mundo.</summary>
		public static void Rutas(List<Primitiva> salida, Vista v, int local, IReadOnlyList<(int A, int B)> rutas, Func<int, (int X, int Y)> proyectar, int umbralX, int umbralY)
		{
			salida.Add(new Primitiva(Trazo.Recorte, v.DesdeX, v.DesdeY, v.Der, v.Abajo, 0, 0));   // FUN_00421462: fija el rectángulo de recorte
			salida.Add(new Primitiva(Trazo.Alineacion, 0xf, 0, 0, 0, 0, 0));
			salida.Add(new Primitiva(Trazo.Fuente, 0, 0, 0, 0, 0, 0));
			var n = 0;
			foreach (var (a, b) in rutas)
			{
				var rotulo = (n++).ToString();   // FUN_0047197d: «%i» con el número de la ruta (el mismo en sus dos extremos)
				var p = proyectar(a);
				Recuadro(salida, p.X - 12, p.Y - 12, p.X + 11, p.Y + 11, local);
				salida.Add(new Primitiva(Trazo.Texto, p.X, p.Y, 0, 0, Blanco, 0, rotulo));
				var q = proyectar(b);
				Recuadro(salida, q.X - 12, q.Y - 12, q.X + 11, q.Y + 11, local);
				salida.Add(new Primitiva(Trazo.Texto, q.X, q.Y, 0, 0, Blanco, 0, rotulo));
				if (Math.Abs(q.X - p.X) < umbralX && Math.Abs(q.Y - p.Y) < umbralY)
					salida.Add(new Primitiva(Trazo.Linea, p.X, p.Y, q.X, q.Y, local, Tono));
			}

			salida.Add(new Primitiva(Trazo.FinRecorte, 0, 0, 0, 0, 0, 0));   // FUN_004214b6: devuelve el recorte a la pantalla entera
		}

		/// <summary>FUN_00431b7d: un cuadrado de 5 × 5 en blanco por cada celda visible cuyo bit esté en la capa (la celda se envuelve en el mundo; 8 palabras de 32 bits por fila).</summary>
		public static void Puntos(List<Primitiva> salida, Vista v, uint[] capa)
		{
			Partir(v.Izq, v.Ancho, out var x0, out var x1, out var sobreX);
			Partir(v.Arriba, v.Alto, out var y0, out var y1, out var sobreY);
			var py = v.DesdeY - sobreY + 10;
			for (var y = y0; y < y1; y++)
			{
				var px = v.DesdeX - sobreX + 10;
				for (var x = x0; x < x1; x++)
				{
					int cx = Envolver(x, v.MundoAncho), cy = Envolver(y, v.MundoAlto);
					if ((capa[((cx & 0xff) >> 5) + (cy & 0xff) * 8] & 1u << (cx & 0x1f)) != 0)
						salida.Add(new Primitiva(Trazo.Relleno, px, py, px + 4, py + 4, Blanco, 0));
					px += 0x18;
				}

				py += 0x18;
			}
		}

		/// <summary>FUN_0041ec05: la primera celda, la última (exclusiva) y cuánto de la primera queda fuera de la vista.</summary>
		public static void Partir(int origen, int largo, out int primera, out int ultima, out int sobre)
		{
			primera = origen / 0x18;
			var fin = origen + largo;
			ultima = fin / 0x18;
			sobre = origen - primera * 0x18;
			if (sobre < 0)
			{
				primera--;
				sobre += 0x18;
			}

			if (fin % 0x18 > 0)
				ultima++;
		}

		/// <summary>FUN_0043111c / FUN_00431140: una vuelta del mundo (un valor negativo suma el tamaño, uno mayor o igual lo resta).</summary>
		static int Envolver(int v, int tam)
		{
			var s = (short)v;
			return s < 0 ? tam + v : s >= tam ? s - tam : v;
		}

		/// <summary>FUN_0041fae1: el contorno de un rectángulo (arriba y abajo en horizontal, izquierda y derecha en vertical sin las esquinas).</summary>
		static void Recuadro(List<Primitiva> salida, int x0, int y0, int x1, int y1, int color)
		{
			salida.Add(new Primitiva(Trazo.Horizontal, x0, y0, x1, 0, color, Tono));
			salida.Add(new Primitiva(Trazo.Horizontal, x0, y1, x1, 0, color, Tono));
			salida.Add(new Primitiva(Trazo.Vertical, x0, y0 + 1, y1 - 1, 0, color, Tono));
			salida.Add(new Primitiva(Trazo.Vertical, x1, y0 + 1, y1 - 1, 0, color, Tono));
		}
	}
}
