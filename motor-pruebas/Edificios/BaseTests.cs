using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/base (docs/tabla-edificios.csv idx 10). Las partes animadas que crea cada cuartel general de la partida 04 al cargarse (todas sus
	/// variantes y su fuego) son las del exe (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class BaseTests
	{
		[ConRecursosFact]
		public void LasCuartelesGeneralesDeLaPartida04CarganSusPartesComoElExe() => CapturaEdificios.ComparaPartes(10);
	}
}
