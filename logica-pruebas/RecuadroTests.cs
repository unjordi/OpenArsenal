using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Interfaz;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	public class RecuadroTests
	{
		sealed record CasoImpactos(int tipo, int impactos, int escala, int vida, uint maximo, int devuelve, string linea);

		/// <summary>La línea de impactos del recuadro de cada clase de unidad (FUN_00419a57, vslot 0x364): con vida, "Hit i of m" con los
		/// impactos +0x24 y el máximo de su vslot 0x110 corrido por la escala +0x1e; sin vida, ninguna; igual al exe.</summary>
		[Fact]
		public void LaLineaDeImpactosEsLaDelExe()
		{
			// datos/recuadro-impactos.json: `herramientas/recuadro-exe.py <exe> impactos … --casos 550 --semilla 1` (unidades de la fábrica
			// de los 55 tipos con +0x24 y +0x1e al azar y en los bordes; lo que dan sus vslots 0x8c y 0x110 y la cadena del exe)
			var casos = System.Text.Json.JsonSerializer.Deserialize<CasoImpactos[]>(System.IO.File.ReadAllText(
				System.IO.Path.Combine(System.AppContext.BaseDirectory, "datos", "recuadro-impactos.json")));
			foreach (var c in casos)
				Assert.Equal(c.linea, Recuadro.LineaImpactos(c.vida != 0, c.impactos, (int)c.maximo, c.escala));
			Assert.True(casos.Count(c => c.linea != null) > 100 && casos.Count(c => c.linea == null) > 50
				&& casos.Count(c => c.impactos == 0xffff && c.linea != null) > 10 && casos.Select(c => c.escala).Distinct().Count() == 4,
				"sin ejercer alguna rama");
		}
	}
}
