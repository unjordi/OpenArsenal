namespace OpenArsenal.Motor.Generador
{
	/// <summary>Operaciones entre rejillas de palabras (u16, fila mayor) del generador.</summary>
	public static class Rejillas
	{
		/// <summary>FUN_00430f6a: a cada celda de <paramref name="destino"/> le pone los bits de <paramref name="mascara"/> de la celda igual de <paramref name="origen"/> y
		/// conserva los demás (destino = (origen &amp; mascara) | (destino &amp; ~mascara)). El generador la usa para guardar y devolver tiles y banderas (0x5ff).</summary>
		public static void ActualizarBits(ushort[] destino, ushort[] origen, int mascara)
		{
			for (var i = 0; i < destino.Length; i++)
				destino[i] = (ushort)((origen[i] & mascara) | (destino[i] & ~mascara));
		}
	}
}
