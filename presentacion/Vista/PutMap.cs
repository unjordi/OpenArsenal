using System;
using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Una operación de dibujo de la vista: un tile del clima o un sprite del banco (con el color del dueño), con la esquina o el
	/// punto de anclaje en pantalla.</summary>
	public enum Pieza { Tile, Sprite }

	public readonly record struct Dibujo(Pieza Pieza, int Indice, int X, int Y, int Dueno);

	/// <summary>Capa PutMap del exe (clase PutMapObj, nombre ~FUN_0043f436; destructor ~FUN_0043f43c, que libera la lista de la perspectiva con
	/// ~FUN_0043e7b8): el terreno de la vista plana con las marcas de territorio. Cada cuadro ~FUN_0043ed2d le pone la cámara (+10 = DAT_004d6720,
	/// +0xc = DAT_004d66e8) y lo da de alta; ~FUN_0043ed46 dibuja con la vslot 0x2c (Perspectiva) si DAT_004d673c, si no con la 0x28 (Vista).</summary>
	public static class PutMap
	{
		public const int Celda = 24;

		/// <summary>Sprite base de las marcas de territorio: DAT_004d475c + 0x620 (frame 392); la marca es 392 + bordes (1–14).</summary>
		public const int MarcaTerritorio = 392;

		/// <summary>FUN_0041ec05: el tramo [p, p + largo) en celdas: primera, la siguiente a la última (exclusiva) y el resto en px de
		/// la primera.</summary>
		public static (int Desde, int Hasta, int Resto) Partir(int p, int largo)
		{
			var desde = p / Celda;
			var fin = p + largo;
			var hasta = fin / Celda;
			var resto = p - desde * Celda;
			if (resto < 0)
			{
				desde--;
				resto += Celda;
			}

			if (fin % Celda > 0)
				hasta++;
			return (desde, hasta, resto);
		}

		/// <summary>Vslot 0x28 (FUN_0043eb84): recorre las celdas visibles por filas y columnas y dibuja cada una con la vslot 0x1c.
		/// La vista está centrada en x (<paramref name="vistaX"/> − ancho/2) y termina en y (<paramref name="vistaY"/> − alto + 1 es la
		/// primera fila de píxeles); <paramref name="origenX"/>/<paramref name="origenY"/> = esquina de la vista en pantalla
		/// (DAT_004d6708/DAT_004d6704).</summary>
		public static List<Dibujo> Vista(int ancho, int alto, Func<int, int, int> celda, Func<int, int, int> territorio, int vistaX,
			int vistaY, int vistaAncho, int vistaAlto, int origenX = 0, int origenY = 0)
		{
			var salida = new List<Dibujo>();
			Recorrer(vistaX, vistaY, vistaAncho, vistaAlto, origenX, origenY,
				(c, f, x, y) => DibujarCelda(salida, ancho, alto, celda, territorio, c, f, x, y));
			return salida;
		}

		/// <summary>El recorrido de FUN_0043eb84 sin el dibujo: llama a <paramref name="dibujar"/>(columna, fila, px, py) por celda
		/// visible, por filas de arriba abajo y columnas de izquierda a derecha (lo comparten PutMap y PutFog).</summary>
		public static void Recorrer(int vistaX, int vistaY, int vistaAncho, int vistaAlto, int origenX, int origenY,
			Action<int, int, int, int> dibujar)
		{
			var (c0, c1, rx) = Partir(vistaX - vistaAncho / 2, vistaAncho);
			var (f0, f1, ry) = Partir(vistaY - vistaAlto + 1, vistaAlto);
			var y = origenY - ry;
			for (var f = f0; f < f1; f++, y += Celda)
			{
				var x = origenX - rx;
				for (var c = c0; c < c1; c++, x += Celda)
					dibujar(c, f, x, y);
			}
		}

		/// <summary>Vslot 0x1c (FUN_0043eac8): la celda (x, y) envuelta una vez por eje; el tile es el BYTE BAJO de la rejilla del mapa
		/// (DAT_004ca1c0), copiado 24×24 en (px, py); encima, si la palabra de territorio (DAT_004ca1c8: dueño | bordes &lt;&lt; 8) trae
		/// bordes 1–14 y dueño &lt; 8, el sprite 392 + bordes en el color del dueño anclado en (px + 12, py + 12).</summary>
		public static void DibujarCelda(List<Dibujo> salida, int ancho, int alto, Func<int, int, int> celda, Func<int, int, int> territorio,
			int x, int y, int px, int py)
		{
			if (x < 0) x += ancho; else if (x >= ancho) x -= ancho;
			if (y < 0) y += alto; else if (y >= alto) y -= alto;
			salida.Add(new Dibujo(Pieza.Tile, celda(x, y) & 0xff, px, py, 0));
			var t = territorio(x, y) & 0xffff;
			var bordes = t >> 8;
			var dueno = t & 0xff;
			if (bordes != 0 && bordes < 0xf && dueno < 8)
				salida.Add(new Dibujo(Pieza.Sprite, MarcaTerritorio + bordes, px + Celda / 2, py + Celda / 2, dueno));
		}
	}
}
