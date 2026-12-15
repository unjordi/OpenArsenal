namespace OpenArsenal.Motor
{
	/// <summary>Los muelles de la costa del generador de mapas ("draw beaches"): piezas 0x49–0x54 sobre los tiles de orilla 0x87, 0x8b, 0x8d y 0x8e.</summary>
	public sealed partial class Partida
	{
		/// <summary>FUN_0043d855: ¿las <paramref name="n"/> celdas desde (x, y), avanzando (dx, dy), tienen el mismo tile (palabra &amp; 0x1ff) que la primera?</summary>
		public bool LineaUniforme(int x, int y, int n, int dx, int dy)
		{
			var tile = Mundo.Celda(x, y) & 0x1ff;
			for (var i = 1; i < n; i++)
			{
				x += dx;
				y += dy;
				if ((Mundo.Celda(x, y) & 0x1ff) != tile)
					return false;
			}

			return true;
		}

		int T(int x, int y) => Mundo.Celda(x, y) & 0x1ff;

		/// <summary>FUN_0043d8bb: por celda (fila a fila), según su tile y con rand() % 100 del CRT: una orilla recta de 7 celdas (0x87 vertical, 0x8b y 0x8e
		/// horizontales, 0x8d vertical) se vuelve un muelle de 7 piezas con 30 %; una pieza de muelle (0x4a, 0x4e, 0x50, 0x53) con la orilla dos celdas más allá
		/// se prolonga con 50 %.</summary>
		public void DibujarMuelles()
		{
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
				{
					switch (T(x, y))
					{
						case 0x87:
							if (LineaUniforme(x, y, 7, 0, 1) && Crt.Siguiente(100) < 0x1e)
							{
								PonerTile(x, y, 0x52);
								for (var k = 1; k < 6; k++) PonerTile(x, y + k, 0x53);
								PonerTile(x, y + 6, 0x54);
							}
							break;
						case 0x4a:
							if (T(x + 2, y) == 0x8b && Crt.Siguiente(100) < 0x32)
							{
								PonerTile(x + 1, y, 0x4a);
								PonerTile(x + 2, y, 0x4b);
							}
							break;
						case 0x4e:
							if (T(x + 1, y) == 0x8e && Crt.Siguiente(100) < 0x32)
							{
								PonerTile(x, y, 0x4d);
								PonerTile(x + 1, y, 0x4e);
							}
							break;
						case 0x50:
							if (T(x, y + 2) == 0x8d && Crt.Siguiente(100) < 0x32)
							{
								PonerTile(x, y + 1, 0x50);
								PonerTile(x, y + 2, 0x51);
							}
							break;
						case 0x53:
							if (T(x, y + 2) == 0x87 && Crt.Siguiente(100) < 0x32)
							{
								PonerTile(x, y + 1, 0x53);
								PonerTile(x, y + 2, 0x54);
							}
							break;
						case 0x8b:
							if (LineaUniforme(x, y, 7, 1, 0) && Crt.Siguiente(100) < 0x1e)
							{
								PonerTile(x, y, 0x49);
								for (var k = 1; k < 6; k++) PonerTile(x + k, y, 0x4a);
								PonerTile(x + 6, y, 0x4b);
							}
							break;
						case 0x8d:
							if (LineaUniforme(x, y, 7, 0, 1) && Crt.Siguiente(100) < 0x1e)
							{
								PonerTile(x, y, 0x4f);
								for (var k = 1; k < 6; k++) PonerTile(x, y + k, 0x50);
								PonerTile(x, y + 6, 0x51);
							}
							break;
						case 0x8e:
							if (LineaUniforme(x, y, 7, 1, 0) && Crt.Siguiente(100) < 0x1e)
							{
								PonerTile(x, y, 0x4c);
								for (var k = 1; k < 6; k++) PonerTile(x + k, y, 0x4d);
								PonerTile(x + 6, y, 0x4e);
							}
							break;
					}
				}
		}

		/// <summary>FUN_004373b0: las piezas de muelle 0x49–0x54 vuelven a su orilla recta: 0x49–0x4b → 0x8b, 0x4c–0x4e → 0x8e, 0x4f–0x51 → 0x8d, 0x52–0x54 → 0x87.</summary>
		public void QuitarMuelles()
		{
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
				{
					var t = T(x, y);
					if (t is >= 0x49 and <= 0x54)
						PonerTile(x, y, t <= 0x4b ? 0x8b : t <= 0x4e ? 0x8e : t <= 0x51 ? 0x8d : 0x87);
				}
		}

		/// <summary>FUN_0047699b: el terreno de una ciudad: depósitos, llanuras, rocas, bosque y, si se pide, los muelles.</summary>
		public void GenerarTerrenoCiudad(bool muelles)
		{
			AgregarRecursos();
			AplanarLlanuras();
			SembrarRocas();
			PlantarBosque();
			if (muelles)
				DibujarMuelles();
		}
	}
}
