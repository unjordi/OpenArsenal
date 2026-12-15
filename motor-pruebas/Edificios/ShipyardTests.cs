using System.Linq;
using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/shipyard (docs/tabla-edificios.csv idx 3). La grúa del astillero depende de la variante costera: los astilleros de
	/// la partida 04 con sus cuatro variantes tienen las partes que el exe crea (datos/edificios.json).</summary>
	public class ShipyardTests
	{
		[ConRecursosFact]
		public void LaGruaDelAstilleroDependeDeLaVarianteCosteraComoElExe()
		{
			Assert.Equal(new[] { 0, 1, 2, 3 }, CapturaEdificios.Edificios().Where(f => f.Tipo == 3).Select(f => f.Variante).Distinct().OrderBy(v => v));
			CapturaEdificios.ComparaPartes(3);
		}
	}
}
