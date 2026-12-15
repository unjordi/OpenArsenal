using System.Linq;
using System.Collections.Generic;
using OpenArsenal.Logica.Terreno;
using OpenArsenal.Logica.Unidades;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class RumboSombraPlantaTests
	{

		[Theory]
		[InlineData(0, 2, 2)]
		[InlineData(9, 5, 14)]
		[InlineData(10, 5, 15)]
		[InlineData(-6, 0, -6)]
		[InlineData(0xff, 2, 1)]
		public void Sombra(int altura, int dx, int dy) => Assert.Equal((dx, dy), OrdenesVuelo.Sombra(altura));

		sealed class Cola : IAzar
		{
			readonly Queue<int> q;
			public readonly List<int> Pedidos = new();
			public Cola(params int[] v) { q = new Queue<int>(v); }
			public int Siguiente(int max) { Pedidos.Add(max); return q.Dequeue(); }
		}

		// FUN_004722cd contra el exe: datos/planta-nace.json lo vuelca `VOLCAR=logica-pruebas/datos/planta-nace.json python3 diferencial/prueba_planta_nace.py $EXE`
		// ([x, y, espera base, semilla del CRT, banda de la celda, bandera +0x1f, px, py, variante, espera, tile de semilla que deja o −1]).
		/// <summary>Una planta que nace en una celda toma del azar del exe, en este orden, su bandera, su posición dentro de la celda, su variante y su espera, y deja el
		/// tile de semilla de la banda de la celda (bandas 4, 5 y 6; las demás no cambian el tile): como el exe.</summary>
		[Fact]
		public void LaPlantaQueNaceEsLaDelExe()
		{
			var casos = System.Text.Json.JsonSerializer.Deserialize<int[][]>(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "planta-nace.json")));
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				var p = Planta.Nacer(new AzarExe(c[3]), c[0], c[1], c[4], c[2]);
				Assert.True((p.Bandera1f, p.X, p.Y, p.Variante, p.Espera) == (c[5], c[6], c[7], c[8], c[9]), $"({c[0]},{c[1]}) semilla {c[3]} espera {c[2]}: remake ({p.Bandera1f},{p.X},{p.Y},{p.Variante},{p.Espera}), exe ({c[5]},{c[6]},{c[7]},{c[8]},{c[9]})");
				Assert.True((p.Tile ?? -1) == c[10] || (p.Tile != null && c[10] == -1), $"banda {c[4]}: tile 0x{p.Tile:x}, exe {c[10]}");
			}

			foreach (var banda in new[] { 4, 5, 6 })
				Assert.Contains(casos, c => c[4] == banda && c[10] != -1);
			Assert.Contains(casos, c => c[4] is not (4 or 5 or 6) && c[10] == -1);
		}

	}
}
