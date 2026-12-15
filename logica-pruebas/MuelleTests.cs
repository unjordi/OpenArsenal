using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica.Terreno;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// FUN_00467005 contra el exe: datos/muelle.json lo vuelca `VOLCAR=logica-pruebas/datos/muelle.json python3 diferencial/prueba_muelle.py $EXE`
	// ([tile, x, y, x del exe, y del exe] con el tile de la celda al azar entre los cuatro muelles, sus vecinos y otros).
	public class MuelleTests
	{
		/// <summary>Un muelle devuelve la celda de agua de enfrente según su tile (0x4a abajo, 0x4d arriba, 0x50 izquierda, 0x53 derecha) y cualquier otro
		/// tile devuelve la misma celda, como el exe.</summary>
		[Fact]
		public void ElFrenteDeUnMuelleEsElDelExe()
		{
			var casos = JsonSerializer.Deserialize<int[][]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "muelle.json")));
			Assert.NotEmpty(casos);
			foreach (var c in casos)
				Assert.True(Muelle.Frente(c[0], c[1], c[2]) == (c[3], c[4]), $"tile 0x{c[0]:x} en ({c[1]},{c[2]}): exe ({c[3]},{c[4]})");
			foreach (var t in new[] { 0x4a, 0x4d, 0x50, 0x53 })
				Assert.Contains(casos, c => c[0] == t && (c[3], c[4]) != (c[1], c[2]));   // cada muelle mueve la celda
			Assert.Contains(casos, c => !Muelle.EsMuelle(c[0]) && (c[3], c[4]) == (c[1], c[2]));
			Assert.All(casos, c => Assert.Equal(Muelle.EsMuelle(c[0]), (c[3], c[4]) != (c[1], c[2])));
		}
	}
}
