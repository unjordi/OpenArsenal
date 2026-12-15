using OpenArsenal.Logica.Terreno;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class ZonaMinaTests
	{
		sealed class Mapa : IMapaTerreno
		{
			public readonly int[,] T;
			public int Escrituras;
			public Mapa(int w, int h, int fondo) { T = new int[w, h]; for (var x = 0; x < w; x++) for (var y = 0; y < h; y++) T[x, y] = fondo; }
			public int Ancho => T.GetLength(0);
			public int Alto => T.GetLength(1);
			public bool Dentro(int x, int y) => x >= 0 && y >= 0 && x < Ancho && y < Alto;
			public int Tile(int x, int y) => T[System.Math.Clamp(x, 0, Ancho - 1), System.Math.Clamp(y, 0, Alto - 1)];
			public void Poner(int x, int y, int c) { T[x, y] = c; Escrituras++; }
		}

		// FUN_0043d369 contra el exe: datos/zona-mina.json lo vuelca `VOLCAR=logica-pruebas/datos/zona-mina.json python3 diferencial/prueba_zona_mina.py $EXE`
		// ([n, tiles de la ventana (n+14)², bit construible de la ventana (n+12)², bit erodible, tiles tras la restauración]; la zona va en (7, 7) de la ventana).
		/// <summary>Restaurar la zona de una mina demolida deja el terreno como estaba, recalcula la erosión de todo el cuadrado y marca como construibles las celdas del
		/// cuadrado interior que, tras bajar el terreno cuatro pasadas, quedan en pasto: igual que el exe sobre tiles al azar.</summary>
		[Fact]
		public void RestaurarLaZonaDeUnaMinaEsComoElExe()
		{
			var casos = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement[][]>(System.IO.File.ReadAllText(
				System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "zona-mina.json")));
			Assert.NotEmpty(casos);
			static int[] V(System.Text.Json.JsonElement e) => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(e.EnumerateArray(), v => v.GetInt32()));
			var conAlgunaConstruible = 0;
			foreach (var c in casos)
			{
				int n = c[0].GetInt32(), s = n + 14, w = n + 12;
				var ven = V(c[1]); var cons = V(c[2]); var ero = V(c[3]); var til = V(c[4]);
				var m = new Mapa(s, s, 0);
				for (var j = 0; j < s; j++)
					for (var i = 0; i < s; i++)
						m.T[i, j] = ven[i + j * s];
				var t = new TerrenoMutable(m);
				var construible = t.RestaurarZonaMina(7, 7, n);
				var donde = $"n {n}, ventana {string.Join(",", System.Linq.Enumerable.Select(ven, v => v.ToString("x")))}";
				for (var j = 0; j < w; j++)
					for (var i = 0; i < w; i++)
					{
						Assert.True(m.T[1 + i, 1 + j] == til[i + j * w], $"{donde}: tile ({i},{j}) 0x{m.T[1 + i, 1 + j]:x}, exe 0x{til[i + j * w]:x}");
						Assert.True(t.Erodible(1 + i, 1 + j) == (ero[i + j * w] != 0), $"{donde}: erodible ({i},{j}), exe {ero[i + j * w]}");
						if (i >= 4 && i < w - 4 && j >= 4 && j < w - 4)
							Assert.True(construible[(1 + i, 1 + j)] == (cons[i + j * w] != 0), $"{donde}: construible ({i},{j}), exe {cons[i + j * w]}");
					}

				if (System.Linq.Enumerable.Any(construible.Values, v => v))
					conAlgunaConstruible++;
			}

			Assert.True(conAlgunaConstruible > 20, $"sin ejercer: {conAlgunaConstruible} ventanas con una celda construible");
			Assert.Equal(5, System.Linq.Enumerable.Count(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(casos, c => c[0].GetInt32()))));   // los cinco tamaños
		}

		[Fact]
		public void FueraDelMapaNoSeToca()
		{
			var m = new Mapa(10, 10, 0x8f);
			var c = new TerrenoMutable(m).RestaurarZonaMina(0, 0, 1);
			Assert.Equal(9, c.Count);                  // (0..2)² dentro
			Assert.Equal(7 * 7, m.Escrituras);         // foto: (0..6)²
		}
	
	}
}
