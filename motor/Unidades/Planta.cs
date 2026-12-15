namespace OpenArsenal.Motor.Unidades
{
	/// <summary>Una PLANTA de la lista DAT_004d6610 (objeto de 0x28 bytes, vtable 0x4b1e80): px +0x10/+0x12, base de cuadros +0x14, especie
	/// +0x1c, etapa +0x1d, cuadro +0x1e, banderas +0x1f (&amp; 3 semillas, &amp; 4 subiendo, &amp; 8 muerta), vaivén +0x20, espera +0x22, celda
	/// +0x24/+0x25.</summary>
	public sealed class Planta
	{
		public int X, Y, Px, Py, Base14, Especie, Etapa, Cuadro, B1f, Vaiven, Espera;
		public byte[] Raiz;   // los 8 B de la raíz que se escriben al guardar (+4…+7 los fija el dibujo del exe; la partida sin pantalla no los cambia)
	}
}
