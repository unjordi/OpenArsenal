using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using OpenArsenal.Logica.Construccion;
using OpenArsenal.Logica.Edificios;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	/// <summary>Banco modulo-reglas/construccion: las reglas de colocación y de la rotonda que el juego llama (Colocacion.Variante,
	/// CeldaEdificio, CeldaPlataforma, CeldaMina; ArmaMontada.RumboAlActivar). datos/variante.json: `diferencial/captura_variante.py <exe>`,
	/// 6000 cuadrados de 2 a 5 celdas con el tile de sus cuatro esquinas y la variante de costa que da FUN_0040c87f. La huella entera la fija
	/// Mundo.Huella en motor-pruebas/RutasYMundo; las celdas por clase y el rumbo de la rotonda son valores escritos a mano, sin captura.</summary>
	public class ConstruccionTests
	{
		sealed class Mapa : IMapaColocacion
		{
			public readonly Dictionary<(int, int), int> Tiles = new();
			public int Tile(int x, int y) => Tiles.TryGetValue((x, y), out var t) ? t : 0x30;
			public bool Libre(int x, int y) => true;
			public bool Explorada(int x, int y) => true;
		}

		sealed class Fijo : IAzar { public int Max; public int Siguiente(int max) { Max = max; return 11; } }

		[Fact]
		public void LaVarianteDeCostaEsLaDelExeEnCadaEsquina()
		{
			var casos = JsonDocument.Parse(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "variante.json"))).RootElement;
			Assert.NotEmpty(casos.EnumerateArray());
			var vistas = new HashSet<int>();
			foreach (var c in casos.EnumerateArray())
			{
				var n = c.GetProperty("n").GetInt32();
				var t = new List<int>();
				foreach (var v in c.GetProperty("tiles").EnumerateArray())
					t.Add(v.GetInt32());
				var m = new Mapa();
				(m.Tiles[(10, 20)], m.Tiles[(10 + n - 1, 20)], m.Tiles[(10, 20 + n - 1)], m.Tiles[(10 + n - 1, 20 + n - 1)]) = (t[0], t[1], t[2], t[3]);
				var esperado = c.GetProperty("variante").GetInt32();
				Assert.True(esperado == Colocacion.Variante(m, 10, 20, n), $"n={n} tiles={string.Join(",", t)}: exe {esperado}, remake {Colocacion.Variante(m, 10, 20, n)}");
				vistas.Add(esperado);
			}

			Assert.Equal(5, vistas.Count);   // las cuatro variantes y «no se puede» (255) están en el escenario
		}

		[Fact]
		public void CadaClaseDeEdificioPruebaSuCeldaPorSuTile()
		{
			Assert.True(Colocacion.CeldaEdificio(0x08ff));
			Assert.True(Colocacion.CeldaEdificio(0x0900));      // el bit 0x100 (ocupada) no entra en la máscara 0xf800
			Assert.False(Colocacion.CeldaEdificio(0x1800));     // bits altos (niebla)
			Assert.False(Colocacion.CeldaEdificio(0x00ff));
			Assert.True(Colocacion.CeldaPlataforma(0x1f));
			Assert.True(Colocacion.CeldaPlataforma(0x1001f));   // short
			Assert.False(Colocacion.CeldaPlataforma(0x20));
			Assert.True(Colocacion.CeldaMina(0x5a, t => t == 0x5a));
			Assert.False(Colocacion.CeldaMina(0x5b, t => t == 0x5a));
		}

		[Fact]
		public void LaRotondaGiraAlAzarUnRumboDeDieciseis()
		{
			var a = new Fijo();
			Assert.Equal(11, ArmaMontada.RumboAlActivar(a));
			Assert.Equal(16, a.Max);
		}
	}
}
