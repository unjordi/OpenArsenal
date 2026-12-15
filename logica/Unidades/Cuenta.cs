namespace OpenArsenal.Logica.Unidades
{
	// CUENTA ATRÁS de un objeto (variables 10 = total y 9 = restante; la barra de avance del panel es 9 de 10).
	public static class Cuenta
	{
		// INICIAR (FUN_00455c98, vslot 0x230 de todo objeto): total = t; restante = t, 0 en el editor (0x4d6678 & 8), o t / 2 (u16) si
		// la bandera 0x4c835b & 1 está puesta, el objeto es del jugador local y DAT_004d342a = 1.
		public static (int Total, int Restante) Iniciar(int t, bool editor, bool bandera835b1, bool local, int d342a)
		{
			var restante = t;
			if (editor)
				restante = 0;
			else if (bandera835b1 && local && (byte)d342a == 1)
				restante = (ushort)t >> 1;
			return (t, restante);
		}
	}
}
