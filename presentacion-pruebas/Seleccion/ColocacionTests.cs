using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador;

/// <summary>Fin de la colocación contra el exe: Seleccion/datos/colocacion.json lo vuelca herramientas/widgets-exe.py colocacion (FUN_00458cba
/// con DAT_004d6678 y DAT_004d35ff al azar).</summary>
public class ColocacionTests
{
	/// <summary>Al terminar de colocar quedan las mismas banderas que en el exe: se apagan los bits de la colocación y nada más.</summary>
	[Fact]
	public void TerminarDeColocarDejaLasBanderasComoElExe()
	{
		var casos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Seleccion", "datos", "colocacion.json"))).RootElement.EnumerateArray()
			.Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()).ToList();
		Assert.NotEmpty(casos);
		// el volcado recorre las cuatro combinaciones de «colocando / opción 2» y ejerce las dos salidas del minimapa (el bit se apaga o no)
		Assert.Equal(4, casos.Select(v => v[0] & 3).Distinct().Count());
		Assert.Contains(casos, v => (v[1] & 4) != 0 && (v[3] & 4) == 0);
		Assert.Contains(casos, v => (v[1] & 4) == (v[3] & 4));
		foreach (var v in casos)
		{
			int p = v[0], q = v[1];
			var g = new GruposDeControl { Colocando = (p & 1) != 0, Opcion2 = (p & 2) != 0 };
			g.MostrarMinimapa = () => q &= 0xfb;   // el minimapa vuelve: DAT_004d35ff &= ~4 (0x443f9e)
			g.TerminarColocar();
			p = (p & 0xfc) | (g.Colocando ? 1 : 0) | (g.Opcion2 ? 2 : 0);
			Assert.Equal((v[2], v[3]), (p, q));
		}
	}
}
