using System;
using System.Collections.Generic;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Una celda del trazo del río (4 bytes): x, y y los bordes hacia sus vecinas en el trazo (+2 los suyos, +3 los que le pone la
	/// siguiente; 1 arriba, 2 izquierda, 4 abajo, 8 derecha).</summary>
	public readonly record struct NodoRio(byte X, byte Y, byte Bordes, byte BordesSiguiente);

	/// <summary>Clase River (RiverObj, nombre ~FUN_0043cd13; vtable 0x4aaa7c, constructor ~FUN_0043ccd1): el trazo de un río que va armando el generador de mapas (~FUN_0043cca5,
	/// paso 23) y que se dibuja sobre la vista.</summary>
	public static class Rio
	{
		/// <summary>Vslot de dibujo FUN_0043c2ea: por cada celda del trazo, su centro proyectado (FUN_0047adbf) y rectángulos rellenos
		/// (el puntero 0x4baac0) en el color DAT_004d3cb8: sin bordes un cuadro de ±2; si no, un brazo de 3 px de ancho y 12 de largo hacia
		/// cada borde de la unión de los dos bytes (1 arriba, 4 abajo, 2 izquierda, 8 derecha, en ese orden).</summary>
		public static void Dibujar(IReadOnlyList<NodoRio> trazo, Func<NodoRio, (int X, int Y)> proyectar, Action<int, int, int, int> rectangulo)
		{
			foreach (var n in trazo)
			{
				var (x, y) = proyectar(n);
				x = (short)x;
				y = (short)y;
				var b = n.Bordes | n.BordesSiguiente;
				if (b == 0)
				{
					rectangulo(x - 2, y - 2, x + 2, y + 2);
					continue;
				}

				if ((b & 1) != 0)
					rectangulo(x - 1, y - 12, x + 1, y);
				if ((b & 4) != 0)
					rectangulo(x - 1, y, x + 1, y + 12);
				if ((b & 2) != 0)
					rectangulo(x - 12, y - 1, x, y + 1);
				if ((b & 8) != 0)
					rectangulo(x, y - 1, x + 12, y + 1);
			}
		}
	}

	/// <summary>Objeto River (constructor FUN_0043ccd1, vtable 0x4aaa7c): Win sin tamaño que el generador agrega a la raíz (FUN_0043cca5) y que
	/// dibuja el trazo vivo con <see cref="Rio.Dibujar"/> en azul (DAT_004d3cb8). El trazo es la lista que el generador va llenando y vaciando.</summary>
	public sealed class RioWin : Win
	{
		readonly System.Func<IReadOnlyList<NodoRio>> trazo;
		readonly System.Func<NodoRio, (int X, int Y)> proyectar;

		public RioWin(Interfaz ui, System.Func<IReadOnlyList<NodoRio>> trazo, System.Func<NodoRio, (int X, int Y)> proyectar)
			: base(ui, 0, 0, 0, 0, 0, 0, 0, 6, ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde)
			=> (this.trazo, this.proyectar) = (trazo, proyectar);

		/// <summary>vslot 0x18 (FUN_0043c2ea).</summary>
		public override void Dibujar(IPintor p) => Rio.Dibujar(trazo(), proyectar, (x0, y0, x1, y1) => p.Rectangulo(x0, y0, x1, y1, Ui.Azul));
	}
}
