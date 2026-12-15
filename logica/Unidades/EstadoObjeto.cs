namespace OpenArsenal.Logica.Unidades
{
	// ESTADO DEL OBJETO en dos palabras de 16 bits: +0x20 = ACTUAL (este recuento) y +0x22 = ANTERIOR (lo que vale para quien lo lee).
	// Las banderas de "ya atendido" de la IA viven aquí (0x200 = en repostaje, lo pone FuelAtak; 0x400 = apagando, lo pone WaterAtak) y
	// el nibble bajo es un CONTADOR 0..15 (significado por identificar).
	//  · Pasar de recuento (FUN_004547cf, vslot 0xf0): anterior = actual, actual = 0.
	//  · Poner / quitar banderas (FUN_004547ea 0xf8 / FUN_004547f9 0xfc): en las DOS palabras.
	//  · Subir el contador (FUN_00454822, 0x100): si el actual no está en 15 sube 1, y el anterior sube 1 si queda por debajo del actual.
	//  · Bajar el contador (FUN_0045484c, 0x104): cada palabra baja 1 si su contador no está en 0.
	public struct EstadoObjeto
	{
		public ushort Actual, Anterior;

		public void PasarRecuento() { Anterior = Actual; Actual = 0; }
		public void Poner(ushort b) { Actual |= b; Anterior |= b; }
		public void Quitar(ushort b) { Actual &= (ushort)~b; Anterior &= (ushort)~b; }

		public void Subir()
		{
			if ((Actual & 0xf) == 0xf)
				return;
			Actual++;
			if ((Anterior & 0xf) < (Actual & 0xf))
				Anterior++;
		}

		public void Bajar()
		{
			if ((Actual & 0xf) != 0) Actual--;
			if ((Anterior & 0xf) != 0) Anterior--;
		}

		// consulta (FUN_004547dd, vslot 0xf4): lee la palabra ANTERIOR (+0x22)
		public bool Tiene(ushort b) => (Anterior & b) != 0;
	}
}
