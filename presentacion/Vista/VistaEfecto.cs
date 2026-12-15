namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Efecto en la vista (clase de vtable 0x4abfc8 que crea FUN_00446558 / FUN_004465bc).</summary>
	public static class VistaEfecto
	{
		/// <summary>Vslot 0x14 = FUN_0046fb19 (proyecta +0x10/+0x12 a +10/+0xc con FUN_0046f9f4 y encola en la capa +9 por su y) y la
		/// vslot 0x18 que llama la lista = FUN_00446036: el cuadro +0x14 del banco de sprites (vslot 0x1c = ~FUN_0046fb32: el normal en
		/// plano) en su posición con el color +0x1f (dueño). (x, y) ya proyectados.</summary>
		public static SpriteEnCapa Pieza(int capa, int sprite, int x, int y, int dueno) => new(capa, (ushort)sprite, x, y, false, (byte)dueno);

		/// <summary>FUN_0046fb19 con el recorte: el efecto entra a su lista solo si su cuadro +0x14 en el punto proyectado toca la vista
		/// (<paramref name="enVista"/>(cuadro, x, y) = FUN_0046f992); si no, nada.</summary>
		public static SpriteEnCapa? PiezaEnVista(int capa, int sprite, int x, int y, int dueno, System.Func<int, int, int, bool> enVista) =>
			enVista((ushort)sprite, x, y) ? Pieza(capa, sprite, x, y, dueno) : null;
	}
}
