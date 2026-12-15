using System;
using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista
{
	// clase PutFogObj (nombre ~FUN_0043f465)
	/// <summary>Capa PutFog del exe (lista de dibujo 6, sobre los objetos): lo no explorado del jugador local en la vista plana.</summary>
	public static class PutFog
	{
		/// <summary>Lista de dibujo del objeto (byte +9, FUN_0043e770).</summary>
		public const int Capa = 6;

		/// <summary>Sprite base de las máscaras de niebla: DAT_004d475c + 0x2e0 (frame 184); la máscara es 184 + (palabra &gt;&gt; 12).</summary>
		public const int MascaraNiebla = 184;

		/// <summary>Color con el que se dibuja (argumento del puntero de dibujo).</summary>
		public const int Color = 6;

		/// <summary>Vslot 0x28 (FUN_0043eb84) con la vslot 0x1c de PutFog.</summary>
		public static List<Dibujo> Vista(int ancho, int alto, Func<int, int, int> celda, int vistaX, int vistaY, int vistaAncho,
			int vistaAlto, int origenX = 0, int origenY = 0)
		{
			var salida = new List<Dibujo>();
			PutMap.Recorrer(vistaX, vistaY, vistaAncho, vistaAlto, origenX, origenY,
				(c, f, x, y) => DibujarCelda(salida, ancho, alto, celda, c, f, x, y));
			return salida;
		}

		/// <summary>Vslot 0x1c (FUN_0043ed57): la máscara de lo no explorado de la rejilla del mapa (FUN_00430ce6 con 0xf000, celda
		/// envuelta); si no es 0, el sprite 184 + máscara &gt;&gt; 12 (185–199, «niebla-borde») anclado en (px + 12, py + 12) con el
		/// color 6.</summary>
		public static void DibujarCelda(List<Dibujo> salida, int ancho, int alto, Func<int, int, int> celda, int x, int y, int px, int py)
		{
			if (x < 0) x += ancho; else if (x >= ancho) x -= ancho;
			if (y < 0) y += alto; else if (y >= alto) y -= alto;
			var niebla = celda(x, y) & 0xf000;
			if (niebla != 0)
				salida.Add(new Dibujo(Pieza.Sprite, MascaraNiebla + (niebla >> 12), px + PutMap.Celda / 2, py + PutMap.Celda / 2, Color));
		}
	}
}
