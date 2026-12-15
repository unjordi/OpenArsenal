using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// motor-pruebas/datos/edificio-getters.json: `tabla-mascaras.py <exe> --getters …`: cada edificio 0–12 de la fábrica con su +0x4c en
	// 0–4 y lo que dan sus vslots 0xa4, 0x260, 0x274, 0x278 y 0x27c.
	public class EdificioGettersTests
	{
		sealed record Caso(int tipo, int variante, int huella, string mascara, int rumbo, int sprite, int demolicion);

		static string Raiz()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "motor-pruebas", "datos", "edificio-getters.json")))
					return d.FullName;
			return null;
		}

		/// <summary>Huella, máscara, rumbo de la unidad que sale, sprite y efecto de demolición de cada edificio y variante son los del exe.</summary>
		[Fact]
		public void LoQueDicenLasVslotsDelEdificioEsLoDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(Raiz(), "motor-pruebas", "datos", "edificio-getters.json")));
			Assert.NotEmpty(casos);
			// el astillero y la refinería tienen 4 variantes (la 4 queda fuera de su tabla de máscaras); el HQ, 5 naciones
			foreach (var c in casos.Where(c => !(c.tipo is 3 or 5 && c.variante == 4)))
			{
				var e = new Edificio(c.tipo, 0, 0) { Variante = c.variante };
				Assert.Equal(c.huella, Datos.Edificios.Huella[c.tipo]);
				Assert.Equal(c.mascara, System.Convert.ToHexString(Datos.Edificios.Mascara(c.tipo, c.variante)).ToLowerInvariant());
				Assert.Equal(c.rumbo, e.RumboSalida);
				Assert.Equal(c.sprite, Datos.Clases.SpriteEdificio[c.tipo][c.variante]);
				Assert.Equal(c.demolicion, Edificio.IdDemolicion(c.tipo, c.variante));
			}
			Assert.Contains(casos, c => c.tipo == 3 && c.rumbo == 2);
			Assert.Contains(casos, c => c.tipo == 3 && c.rumbo == 10);
		}
	}
}
