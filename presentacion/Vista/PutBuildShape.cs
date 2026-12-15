using System;
using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Un rectángulo en px de mundo rellenado con la trama de tablero de la primitiva el puntero 0x4c2b44 (máscara DAT_004c91e4,
	/// alternada por fila) en un color RGB.</summary>
	public readonly record struct Trama(int X, int Y, int Ancho, int Alto, int Color);

	/// <summary>Capa PutBuildShape (lista de dibujo 6): la huella del edificio que el jugador está colocando (objeto DAT_004d357c).</summary>
	public static class PutBuildShape
	{
		public const int Capa = 6;
		public const int Rojo = 0xff0000;    // DAT_004d3fc8
		public const int Verde = 0x00ff00;   // DAT_004d39ac

		/// <summary>Sprite del aviso de finanzas: DAT_004d475c + 0x5a8 (frame 362).</summary>
		public const int SinFinanzas = 362;

		/// <summary>Vslot 0x18 (FUN_00458af2): fuera del editor, si las finanzas del jugador local no alcanzan el costo del tipo (u16
		/// 0x4b7cda + tipo·0x40, comparación sin signo) la huella entera n×n en rojo y, con la opción <paramref name="icono"/>
		/// (DAT_004d4b5d), el sprite 362 en su centro con el color 6; si no (o en el editor), cada celda de 24×24 en verde si la vslot
		/// 0x2c8 del objeto (<paramref name="valida"/>(dx, dy)) la acepta y en rojo si no, por filas. (x, y) = celda de la esquina
		/// (+0x34/+0x35).</summary>
		public static (List<Trama> Tramas, List<Dibujo> Sprites) Dibujar(int n, int x, int y, uint finanzas, uint costo, bool editor,
			bool icono, Func<int, int, bool> valida)
		{
			var tramas = new List<Trama>();
			var sprites = new List<Dibujo>();
			const int c = PutMap.Celda;
			if (!editor && finanzas < costo)
			{
				tramas.Add(new Trama(x * c, y * c, n * c, n * c, Rojo));
				if (icono)
					sprites.Add(new Dibujo(Pieza.Sprite, SinFinanzas, n * c / 2 + x * c, n * c / 2 + y * c, 6));
				return (tramas, sprites);
			}

			for (var dy = 0; dy < n; dy++)
				for (var dx = 0; dx < n; dx++)
					tramas.Add(new Trama((x + dx) * c, (y + dy) * c, c, c, valida(dx, dy) ? Verde : Rojo));
			return (tramas, sprites);
		}
	}
}
