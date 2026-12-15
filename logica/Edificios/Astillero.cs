using System;

namespace OpenArsenal.Logica.Edificios
{
	// GRÚA DEL ASTILLERO (ShipYard). Del exe:
	//  · al quedar construido (vslot 0x298 = FUN_0040d1e2) crea UNA parte animada (vslot 0x220): con variante costera (+0x4c) 1 o 2, la
	//    grúa tipo 5 (sprites 2306–2329, tabla de efectos 0x4bca18) en (0x34, 0x25) px desde la esquina de la huella; si no, la tipo 6
	//    (2330–2353) en (0x27, 0x1a). El exe les resta 12·n (n = huella, vslot 0xa4) porque la posición del edificio es su CENTRO.
	//  · cada paso de producción cobrado (vslot 0x2ec = FUN_0040d7cc, tras FUN_0040aead) con pasos pagados (var 9) % 5 == 4 la anima UNA
	//    vez (~FUN_00446073(parte, 1, 0): 24 frames hacia adelante; la busca por tipo con vslot 0x224, primero la 5 y luego la 6).
	//  · la animación avanza un frame cada 3 ticks (temporizador 2 de la tabla, FUN_004461ea).
	public static class Astillero
	{
		public const int FramesGrua = 24, TicksPorFrame = 3;

		public static (int Parte, int X, int Y) Grua(int variante) => variante is 1 or 2 ? (5, 0x34, 0x25) : (6, 0x27, 0x1a);

		// FRENTE DEL ASTILLERO (FUN_00436604, vslot 0x330), por variante: 0 → (x + 3, y − 1), 1 → (x − 1, y + 3), 2 → (x, y + 4),
		// 3 → (x + 4, y) (envuelta); otra variante, null.
		public static (int X, int Y)? Frente(int variante, int x, int y) => (byte)variante switch
		{
			0 => (x + 3, y - 1),
			1 => (x - 1, y + 3),
			2 => (x, y + 4),
			3 => (x + 4, y),
			_ => null,
		};

		// ENTORNO DEL ASTILLERO (FUN_00436694, vslot 0x338): cada celda del cuadrado huella (vslot 0xa4) ampliado una celda por lado, salvo
		// el borde del lado del agua y la fila/columna del agua de la huella (variante 0: filas 1..n, columnas −1..n · 1: filas −1..n,
		// columnas 1..n · 2: filas −1..n−2, columnas −1..n · 3: filas −1..n, columnas −1..n−2), tiene su tile (rejilla & 0xff) en el
		// conjunto 0x4c8c40; otra variante, falso.
		public static bool Entorno(int variante, int huella, Func<int, int, bool> enConjunto8c40)
		{
			var n = (short)huella;
			int f0, f1, c0, c1;
			switch ((byte)variante)
			{
				case 0: (f0, f1, c0, c1) = (1, n + 1, -1, n + 1); break;
				case 1: (f0, f1, c0, c1) = (-1, n + 1, 1, n + 1); break;
				case 2: (f0, f1, c0, c1) = (-1, n - 1, -1, n + 1); break;
				case 3: (f0, f1, c0, c1) = (-1, n + 1, -1, n - 1); break;
				default: return false;
			}

			for (var dy = f0; dy < f1; dy++)
				for (var dx = c0; dx < c1; dx++)
					if (!enConjunto8c40(dx, dy))
						return false;
			return true;
		}
	}
}
