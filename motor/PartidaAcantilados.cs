namespace OpenArsenal.Motor
{
	/// <summary>Las transiciones de relieve del generador (FUN_0043dc09): suaviza al azar las esquinas de acantilado de las bandas 4 y 7 (tiles 0x20–0x48, 0x83–0x8e y
	/// 0xd0–0xfd) rellenando la pieza vecina de la transición.</summary>
	public sealed partial class Partida
	{
		void Dos(int x, int y, int v1, int x2, int y2, int v2)
		{
			PonerTile(x, y, v1);
			PonerTile(x2, y2, v2);
		}

		/// <summary>FUN_0043dc09: por celda (fila a fila) y según su tile T, con la celda de la derecha o de abajo y los tiles construibles vecinos (FUN_0043dbea) y rand() % 100
		/// contra 50 u 80 (FUN_0043dbd6), reescribe la celda y su vecina con las piezas de la transición. El azar solo se consume cuando las condiciones
		/// anteriores se cumplen.</summary>
		public void TransicionesDeRelieve()
		{
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
				{
					int d;
					switch (T(x, y))
					{
						case 0x8e:
							if (T(x + 1, y) == 0x8e && TileConstruible(x, y + 1) && TileConstruible(x + 1, y + 1))
								Dos(x, y, 0, x + 1, y, 0x20);
							break;
						case 0x20:
							if (T(x + 1, y) == 0x8e && TileConstruible(x + 1, y + 1) && AzarMenorQue(0x32))
								Dos(x, y, 0x10, x + 1, y, 0x20);
							break;
						case 0x42:
							if (T(x + 1, y) == 0x8b && TileConstruible(x + 1, y - 1) && AzarMenorQue(0x32))
								Dos(x, y, 0x41, x + 1, y, 0x42);
							break;
						case 0x45:
							d = T(x, y + 1);
							if (d == 0x43)
							{
								if (AzarMenorQue(0x32)) Dos(x, y, 0x44, x, y + 1, 0x44);
							}
							else if (d == 0x44 || d == 0x89)
							{
								if (AzarMenorQue(0x50)) PonerTile(x, y, 0x44);
							}
							else if (d == 0x8d && AzarMenorQue(0x50))
								Dos(x, y, 0x44, x, y + 1, 0x45);
							break;
						case 0x48:
							d = T(x, y + 1);
							if (d == 0x46)
							{
								if (AzarMenorQue(0x32)) Dos(x, y, 0x47, x, y + 1, 0x47);
							}
							else if (d == 0x47 || d == 0x83)
							{
								if (AzarMenorQue(0x50)) PonerTile(x, y, 0x47);
							}
							else if (d == 0x87 && AzarMenorQue(0x50))
								Dos(x, y, 0x47, x, y + 1, 0x48);
							break;
						case 0x87:
							if (TileConstruible(x - 1, y))
							{
								d = T(x, y + 1);
								if (d == 0x46)
								{
									if (AzarMenorQue(0x32)) Dos(x, y, 0x46, x, y + 1, 0x47);
								}
								else if (d == 0x47 || d == 0x83)
								{
									if (AzarMenorQue(0x50)) PonerTile(x, y, 0x47);
								}
								else if (d == 0x87 && TileConstruible(x - 1, y + 1))
									Dos(x, y, 0x46, x, y + 1, 0x48);
							}
							break;
						case 0x8b:
							if (T(x + 1, y) == 0x8b && TileConstruible(x, y - 1) && TileConstruible(x + 1, y - 1))
								Dos(x, y, 0x40, x + 1, y, 0x42);
							break;
						case 0x8d:
							if (TileConstruible(x + 1, y))
							{
								d = T(x, y + 1);
								if (d == 0x43)
								{
									if (AzarMenorQue(0x32)) Dos(x, y, 0x43, x, y + 1, 0x44);
								}
								else if (d == 0x44 || d == 0x89)
								{
									if (AzarMenorQue(0x50)) PonerTile(x, y, 0x44);
								}
								else if (d == 0x8d && TileConstruible(x + 1, y + 1))
									Dos(x, y, 0x43, x, y + 1, 0x45);
							}
							break;
						case 0xd2:
							if (T(x + 1, y) == 0xfb && AzarMenorQue(0x32))
								Dos(x, y, 0xd1, x + 1, y, 0xd2);
							break;
						case 0xd5:
							d = T(x, y + 1);
							if (d == 0xd3)
							{
								if (AzarMenorQue(0x32)) Dos(x, y, 0xd4, x, y + 1, 0xd4);
							}
							else if (d == 0xd4 || d == 0xf9)
							{
								if (AzarMenorQue(0x32)) PonerTile(x, y, 0xd4);
							}
							else if (d == 0xfd && AzarMenorQue(0x32))
								Dos(x, y, 0xd4, x, y + 1, 0xd5);
							break;
						case 0xd8:
							d = T(x, y + 1);
							if (d == 0xd6)
							{
								if (AzarMenorQue(0x32)) Dos(x, y, 0xd7, x, y + 1, 0xd7);
							}
							else if (d == 0xd7 || d == 0xf3)
							{
								if (AzarMenorQue(0x32)) PonerTile(x, y, 0xd7);
							}
							else if (d == 0xf7 && AzarMenorQue(0x32))
								Dos(x, y, 0xd7, x, y + 1, 0xd8);
							break;
						case 0xf7:
							d = T(x, y + 1);
							if (d == 0xd6)
							{
								if (AzarMenorQue(0x32)) Dos(x, y, 0xd6, x, y + 1, 0xd7);
							}
							else if (d == 0xd7 || d == 0xf3)
							{
								if (AzarMenorQue(0x32)) PonerTile(x, y, 0xd7);
							}
							else if (d == 0xf7 && AzarMenorQue(0x32))
								Dos(x, y, 0xd6, x, y + 1, 0xd8);
							break;
						case 0xfb:
							if (T(x + 1, y) == 0xfb && AzarMenorQue(0x32))
								Dos(x, y, 0xd0, x + 1, y, 0xd2);
							break;
						case 0xfd:
							d = T(x, y + 1);
							if (d == 0xd3)
							{
								if (AzarMenorQue(0x32)) Dos(x, y, 0xd3, x, y + 1, 0xd4);
							}
							else if (d == 0xd4 || d == 0xf9)
							{
								if (AzarMenorQue(0x32)) PonerTile(x, y, 0xd4);
							}
							else if (d == 0xfd && AzarMenorQue(0x32))
								Dos(x, y, 0xd3, x, y + 1, 0xd5);
							break;
					}
				}
		}
	}
}
