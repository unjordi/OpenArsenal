using System.Linq;
using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/bunker (docs/tabla-edificios.csv idx 6). Los búnkeres sanos no tienen partes y los que arden al cargar la partida 04
	/// (fuego chico y fuego grande) crean las del exe (datos/edificios.json).</summary>
	public class BunkerTests
	{
		[ConRecursosFact]
		public void ElBunkerArdiendoCreaSuFuegoYSanoNoTienePartesComoElExe()
		{
			var bunkers = CapturaEdificios.Edificios().Where(f => f.Tipo == 6).ToArray();
			Assert.Contains(bunkers, f => f.Fuego && !f.FuegoGrande);
			Assert.Contains(bunkers, f => f.Fuego && f.FuegoGrande);
			Assert.Contains(bunkers, f => !f.Fuego && f.Partes == "");
			CapturaEdificios.ComparaPartes(6);
		}
	}
}
