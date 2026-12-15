using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica.Interfaz;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// La bolsa del {blup} (FUN_004647b0) contra el exe: datos/blup.json es el volcado de presentacion-pruebas/Sonido/datos/blup.json
	// (`herramientas/sonido-exe.py <exe> blup presentacion-pruebas/Sonido/datos/blup.json --casos 300`): por semilla del rand() del CRT, los ids
	// que el exe saca de su bolsa en llamadas seguidas.
	public class BolsaSonidosTests
	{
		sealed record Caso(uint semilla, int[] ids);

		/// <summary>Cada {blup} saca el siguiente sonido de la bolsa 0x16–0x1d sin repetir dentro de una ronda de ocho, y la bolsa se rellena al
		/// vaciarse: la secuencia de ids es la del exe para 300 semillas.</summary>
		[Fact]
		public void LaBolsaDelBlupSacaLosIdsDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "blup.json")));
			Assert.Contains(casos, c => c.ids.Length > 8);                    // se rellenó al menos una vez
			Assert.Contains(casos, c => c.ids.Length > 0 && c.ids.Length <= 8);
			foreach (var c in casos)
			{
				var bolsa = new BolsaSonidos();
				var crt = new RandCrt(c.semilla);
				Assert.Equal(c.ids, c.ids.Select(_ => bolsa.Siguiente(crt)).ToArray());
			}
		}
	}
}
