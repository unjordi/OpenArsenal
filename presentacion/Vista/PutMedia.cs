using System;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Capa PutMedia del editor (clase PutMediaObj, FUN_00474d8a, lista de dibujo 5; la crea FUN_00474b6d en el modo de terreno del editor): la
	/// baldosa del pincel (DAT_004c4f04) bajo el ratón.</summary>
	public static class PutMedia
	{
		public const int Capa = 5;
		public const int Lado = 24;

		/// <summary>Vslot 0x18 (FUN_00474db1): la celda bajo el ratón (FUN_0047abd4) y la baldosa del pincel a <see cref="Dibujar"/>.</summary>
		public static Dibujo Colocar((int X, int Y) celdaDelRaton, byte baldosaDelPincel, Func<int, int, (int, int)> proyectar) =>
			Dibujar(celdaDelRaton.X, celdaDelRaton.Y, baldosaDelPincel, proyectar);

		/// <summary>FUN_0043f169: la esquina de la celda en px de mundo (16 bits) proyectada (FUN_0047acb2) y la baldosa (DAT_004ca314[k]) de 24×24 ahí.</summary>
		public static Dibujo Dibujar(int celdaX, int celdaY, int baldosa, Func<int, int, (int, int)> proyectar)
		{
			var (x, y) = proyectar((short)celdaX * Lado, (short)celdaY * Lado);
			return new Dibujo(Pieza.Tile, (ushort)baldosa, (short)x, (short)y, 0);
		}
	}
}
