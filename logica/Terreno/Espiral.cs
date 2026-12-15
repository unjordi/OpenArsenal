using System.Collections.Generic;

namespace OpenArsenal.Logica.Terreno
{
	// Tabla de recorrido en espiral del exe (961 celdas = radio 15): centro, luego cada anillo r empezando arriba a la derecha y girando
	// a la izquierda (arriba, izquierda, abajo, derecha). La usan la obra del bulldozer, la nivelación y las búsquedas por cercanía.
	public static class Espiral
	{
		// FUN_0043091d llena la tabla DAT_004c9978 (pares x,y con signo)
		public static readonly (int X, int Y)[] Celdas = Crear();

		// BÚSQUEDA HACIA DENTRO (FUN_00432bd9, la usa el carro de bomberos con la bandera 0x400 = fuego): desde el índice dado baja por la
		// espiral hasta la primera celda (x, y) + Celdas[i] que cumpla; si la halla deja el índice en ella y devuelve true; si llega a −1,
		// false y el índice no cambia.
		public static bool BuscarHaciaDentro(int x, int y, ref int indice, System.Func<int, int, bool> cumple)
		{
			for (var i = (short)indice; i >= 0; i--)
				if (cumple(x + Celdas[i].X, y + Celdas[i].Y))
				{
					indice = i;
					return true;
				}

			return false;
		}

		static (int, int)[] Crear()
		{
			var o = new List<(int, int)> { (0, 0) };
			for (var r = 1; r <= 15; r++)
			{
				for (var x = r - 1; x >= -r; x--) o.Add((x, -r));
				for (var y = 1 - r; y <= r; y++) o.Add((-r, y));
				for (var x = 1 - r; x <= r; x++) o.Add((x, r));
				for (var y = r - 1; y >= -r; y--) o.Add((r, y));
			}

			return o.ToArray();
		}
	}
}
