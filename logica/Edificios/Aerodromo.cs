using System;

namespace OpenArsenal.Logica.Edificios
{
	public static class Aerodromo
	{
		public const int CadaPlazas = 0x3c, VariablePlazas = 0x1d;

		// PUNTO 0xc0 del aeródromo (FUN_0040d8f6): (x + 2, y + 1), envuelto.
		public static (int X, int Y) Punto(int x, int y) => ((byte)x + 2, (byte)y + 1);

		// TICK DEL AERÓDROMO (FUN_0040dd74, vslot 0x1a8): el despacho de todo edificio (FUN_0040c178) y, fuera del editor (0x4d6678 & 8):
		// baja el terreno de su punto de reunión (vslot 0xc4 → 0xb4 = (x + 3, y + 2), FUN_004329fc: solo actúa en celda erosionable, así
		// la salida de la pista queda nivelada), busca blancos (vslot 0x160) y cada 61 ticks reparte las plazas (variable 0x1d: en 0 vuelve
		// a 60 y llama a vslot 0x338; si no, baja 1).
		public static void Tick(bool editor, Action despachar, (int X, int Y) reunion, Action<int, int> bajarTerreno, Action blancos,
			ref int contador, Action plazas)
		{
			despachar();
			if (editor)
				return;
			bajarTerreno((byte)reunion.X, (byte)reunion.Y);
			blancos();
			if ((short)contador == 0)
			{
				contador = CadaPlazas;
				plazas();
			}
			else
				contador = (short)(contador - 1);
		}
	}
}
