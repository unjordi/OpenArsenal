using System.Collections.Generic;

namespace OpenArsenal.Logica.Interfaz
{
	// SONIDO {blup} de los documentos (FUN_004647b0, desde la maqueta FUN_00464805 cuando la máquina de escribir alcanza el token, en el
	// pulso de 4 cs): una BOLSA sin repetición de los sonidos 0x16–0x1d (22 gun06 … 29 atomic; se rellena al vaciarse, DAT_004d4280);
	// saca uno al azar (FUN_00411515 con FUN_00471bd9) y lo quita (FUN_0040f723); suena centrado a volumen 0x80 (~FUN_0046b202).
	public sealed class BolsaSonidos
	{
		public const int Primero = 0x16, Ultimo = 0x1d;
		readonly List<int> bolsa = new List<int>();

		public int Siguiente(IAzar azar)
		{
			if (bolsa.Count == 0)
				for (var i = Primero; i <= Ultimo; i++)
					bolsa.Add(i);
			var k = azar.Siguiente(bolsa.Count);
			var v = bolsa[k];
			bolsa.RemoveAt(k);
			return v;
		}
	}
}
