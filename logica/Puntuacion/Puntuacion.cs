using System;

namespace OpenArsenal.Logica.Puntuacion
{
	// PUNTUACIÓN Y RANGO (docs/diseno-juego.md §Rangos).
	//  · puntos base FUN_00462683(cat, sub): 2/5 = XP base de la unidad; 4/6 = puntos del edificio; 2/4/8 en negativo.
	//  · escala por nivel FUN_004627d4: puntos·num/den de la tabla 0x4c3ed0; con puntos < 0 y nivel < 7 se invierte la fracción.
	//  · rango FUN_00462588 = mayor i con umbral (tabla 0x4c3b48) ≤ puntos.
	public static class Tablas
	{
		public static readonly (int Num, int Den)[] Multiplicador = { (1, 8), (1, 4), (1, 2), (1, 1), (2, 1), (4, 1), (8, 1), (1, 10) };

		public static readonly int[] Umbrales =
		{
			0, 2000, 5000, 10000, 20000, 50000, 100000, 150000, 200000, 250000, 500000, 750000, 1000000, 1500000, 2500000,
			5000000, 7500000, 10000000, 20000000, 50000000, 100000000
		};

		public static int Puntos(int cat, int sub)
		{
			switch (cat)
			{
				case 2: case 4: case 8: return -sub;
				case 5: case 6: case 7: return sub;
				case 9: return -10 * sub;
				case 10: return 2000;
				case 11: case 20: return -2000;
				case 12: case 18: return -1000;
				case 13: case 21: return -500;
				case 14: return -100;
				case 15: return -50;
				case 16: case 19: return 500;
				case 17: return 1000;
				default: return 0;
			}
		}

		// texto del evento FUN_00462808: 2 → 0x75 + tipo, 4 → 0xac + tipo, 8 → 0x270, 9 → 0x271, 0xb → 0x272, 0xc–0x15 → 0x274…0x27d; 0 el resto
		public static int Texto(int cat, int sub) => cat switch
		{
			2 => sub + 0x75,
			4 => sub + 0xac,
			8 => 0x270,
			9 => 0x271,
			0xb => 0x272,
			>= 0xc and <= 0x15 => 0x274 + cat - 0xc,
			_ => 0,
		};

		public static int Escalar(int nivel, int puntos)
		{
			var n = Math.Max(0, Math.Min(7, nivel));
			var (a, b) = Multiplicador[n];
			if (puntos < 0 && n < 7)
				(a, b) = (b, a);
			return puntos * a / b;
		}

		public static int RangoDe(int puntos)
		{
			var r = 0;
			for (var i = 0; i < Umbrales.Length; i++)
				if (Umbrales[i] <= puntos)
					r = i;
			return r;
		}
	}

	// Marcador de un jugador: el humano acumula lo positivo en un PENDIENTE que se vierte de 1 en 1 cada 2 ticks; lo negativo y todo lo
	// de la CPU va directo a la partida.
	// FUN_004628d2: el humano suma lo positivo a DAT_004c9144 (pendiente) y lo negativo directo a la partida (0x4c8770); la CPU, directo
	public sealed class Marcador
	{
		int toggle;
	}
}
