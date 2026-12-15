using System.Linq;
using OpenArsenal.Logica.Terreno;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class TerrenoTests
	{
		sealed class Mapa : IMapaTerreno
		{
			public readonly int[,] T;
			public Mapa(int w, int h, int fondo) { T = new int[w, h]; for (var x = 0; x < w; x++) for (var y = 0; y < h; y++) T[x, y] = fondo; }
			public int Ancho => T.GetLength(0);
			public int Alto => T.GetLength(1);
			public bool Dentro(int x, int y) => x >= 0 && y >= 0 && x < Ancho && y < Alto;
			public int Tile(int x, int y) => T[System.Math.Clamp(x, 0, Ancho - 1), System.Math.Clamp(y, 0, Alto - 1)];
			public void Poner(int x, int y, int c) => T[x, y] = c;
		}

		sealed class AzarFijo : IAzar { readonly int v; public AzarFijo(int v) { this.v = v; } public int Siguiente(int max) => v % max; }

		// FUN_0043203e contra el exe: datos/banda.json lo vuelca `VOLCAR=logica-pruebas/datos/banda.json python3 diferencial/prueba_terreno.py $EXE`
		// ([tile, banda de altura del exe] de los 256 tiles).
		/// <summary>La banda de altura de cada uno de los 256 tiles es la del exe.</summary>
		[Fact]
		public void LaBandaDeCadaTileEsLaDelExe()
		{
			var casos = System.Text.Json.JsonSerializer.Deserialize<int[][]>(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "banda.json")));
			Assert.NotEmpty(casos);
			foreach (var c in casos)
				Assert.True(TerrenoMutable.Banda(c[0]) == c[1], $"tile 0x{c[0]:x}: exe {c[1]}");
			Assert.Equal(8, casos.Select(c => c[1]).Distinct().Count());   // las ocho bandas aparecen
		}

		// FUN_00432823 contra el exe: datos/erodible.json lo vuelca `VOLCAR=logica-pruebas/datos/erodible.json python3 diferencial/prueba_marcar_erodible.py $EXE`
		// ([tile del centro, tile de la vecina N, E, S, O, ¿erodible según el exe?] sobre una rejilla real, con los conjuntos de tiles del exe).
		/// <summary>Una celda es erodible (bit 0x400) según su tile, su banda y los tiles de sus cuatro vecinas, como el exe.</summary>
		[Fact]
		public void LaErosionDeUnaCeldaEsLaDelExe()
		{
			var casos = System.Text.Json.JsonSerializer.Deserialize<int[][]>(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "erodible.json")));
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				var m = new Mapa(3, 3, 0);
				m.T[1, 1] = c[0]; m.T[1, 0] = c[1]; m.T[2, 1] = c[2]; m.T[1, 2] = c[3]; m.T[0, 1] = c[4];
				var t = new TerrenoMutable(m);
				t.Marcar(1, 1);
				Assert.True(t.Erodible(1, 1) == (c[5] != 0), $"centro 0x{c[0]:x}, vecinas 0x{c[1]:x} 0x{c[2]:x} 0x{c[3]:x} 0x{c[4]:x}: exe {c[5]}");
			}

			Assert.Contains(casos, c => c[5] != 0 && TerrenoMutable.Elemento.Contains(c[0]));          // elemento (planta, roca…): siempre
			Assert.Contains(casos, c => c[5] != 0 && !TerrenoMutable.Elemento.Contains(c[0]));         // colina que rodea una vecina más baja
			Assert.Contains(casos, c => c[5] == 0 && TerrenoMutable.Bajable.Contains(c[0]));
			Assert.Contains(casos, c => c[5] == 0 && !TerrenoMutable.Bajable.Contains(c[0]));
		}

		// FUN_004329fc contra el exe: datos/bajar.json lo vuelca `VOLCAR=logica-pruebas/datos/bajar.json python3 diferencial/prueba_bajar_terreno.py $EXE`
		// ([25 tiles de la ventana 5×5, 9 bits erodibles antes, ¿bajó?, 9 tiles de las nueve celdas centrales después, 9 bits después]).
		/// <summary>Bajar una celda erodible baja una banda su tile y re-tesela las vecinas (o rasura el elemento que la cubre) y deja el terreno y la erosión de las
		/// nueve celdas como el exe; una celda que no es erodible no cambia nada.</summary>
		[Fact]
		public void BajarUnaCeldaDejaElTerrenoComoElExe()
		{
			var casos = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement[][]>(System.IO.File.ReadAllText(
				System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "bajar.json")));
			Assert.NotEmpty(casos);
			static int[] V(System.Text.Json.JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
			foreach (var c in casos)
			{
				var ven = V(c[0]); var antes = V(c[1]); var exe = c[2].GetInt32(); var tiles = V(c[3]); var bits = V(c[4]);
				var m = new Mapa(5, 5, 0);
				for (var j = 0; j < 5; j++)
					for (var i = 0; i < 5; i++)
						m.T[i, j] = ven[i + j * 5];
				var t = new TerrenoMutable(m);
				for (var j = 0; j < 3; j++)
					for (var i = 0; i < 3; i++)
					{
						t.Marcar(1 + i, 1 + j);   // la erosión de partida, calculada como al cargar el escenario
						Assert.True(t.Erodible(1 + i, 1 + j) == (antes[i + j * 3] != 0), "la erosión inicial ya difiere del exe");
					}
				var hecho = t.Bajar(2, 2);
				var donde = $"ventana {string.Join(",", ven.Select(v => v.ToString("x")))}";
				Assert.True((hecho != null) == (exe != 0), $"{donde}: exe {exe}, remake {hecho}");
				for (var j = 0; j < 3; j++)
					for (var i = 0; i < 3; i++)
					{
						Assert.True(m.T[1 + i, 1 + j] == tiles[i + j * 3], $"{donde}: celda ({i},{j}) tile 0x{m.T[1 + i, 1 + j]:x}, exe 0x{tiles[i + j * 3]:x}");
						Assert.True(t.Erodible(1 + i, 1 + j) == (bits[i + j * 3] != 0), $"{donde}: celda ({i},{j}) erodible, exe {bits[i + j * 3]}");
					}
			}

			Assert.Contains(casos, c => c[2].GetInt32() == 0);
			Assert.Contains(casos, c => c[2].GetInt32() != 0 && V(c[0])[12] is var t && TerrenoMutable.Elemento.Contains(t));    // rasura un elemento
			Assert.Contains(casos, c => c[2].GetInt32() != 0 && V(c[0])[12] is var t && !TerrenoMutable.Elemento.Contains(t));   // baja una banda
		}

		// FUN_0043291c contra el exe: datos/crater.json lo vuelca `VOLCAR=logica-pruebas/datos/crater.json python3 diferencial/prueba_craterizar.py $EXE`
		// ([tile antes, semilla del azar del exe, tile después, ¿erodible después?] en una rejilla real, con el centro de una ventana 3×3 de pasto).
		/// <summary>Una explosión sobre suelo pleno, tocón o bosque templado deja un cráter del conjunto elegido con el rand() del CRT y recalcula la erosión; sobre
		/// cualquier otro terreno no cambia nada: igual que el exe.</summary>
		[Fact]
		public void ElCraterDeUnaExplosionEsElDelExe()
		{
			var casos = System.Text.Json.JsonSerializer.Deserialize<int[][]>(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "crater.json")));
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				var m = new Mapa(3, 3, 0x8f);
				m.T[1, 1] = c[0];
				var t = new TerrenoMutable(m);
				var cambio = t.Craterizar(1, 1, new AzarExe(c[1]));
				Assert.True(m.T[1, 1] == c[2], $"tile 0x{c[0]:x}, semilla {c[1]}: tile 0x{m.T[1, 1]:x}, exe 0x{c[2]:x}");
				Assert.True(cambio == (c[2] != c[0]), $"tile 0x{c[0]:x}: cambio {cambio}");
				Assert.True(t.Erodible(1, 1) == (c[3] != 0), $"tile 0x{c[0]:x}: erodible, exe {c[3]}");
			}

			Assert.Contains(casos, c => c[2] == c[0]);                                             // terreno que no cambia
			Assert.Equal(6, casos.Where(c => c[2] != c[0]).Select(c => c[2]).Distinct().Count());   // los seis tiles del conjunto aparecen
		}

		[Fact]
		public void ColinaAisladaBajaUnaBandaYRasurarQuitaElemento()
		{
			var m = new Mapa(5, 5, 0x8f);
			m.T[2, 2] = 0xaf;                         // colina (banda 5) rodeada de pasto
			var t = new TerrenoMutable(m);
			Assert.True(t.Erodible(2, 2));
			Assert.Equal("baja", t.Bajar(2, 2));
			Assert.Equal(0x8f, m.T[2, 2]);
			Assert.Null(t.Bajar(2, 2));
			m.T[0, 0] = 0x5f;                          // planta sobre pasto
			var t2 = new TerrenoMutable(m);
			Assert.Equal("rasura", t2.Bajar(0, 0));
			Assert.Equal(0x8f, m.T[0, 0]);
		}
	}
}
