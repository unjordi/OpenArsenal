using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/refinery (docs/tabla-edificios.csv idx 5). Las partes animadas que crea cada refinería de la partida 04 al cargarse (todas sus
	/// variantes y su fuego) son las del exe (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class RefineryTests
	{
		[ConRecursosFact]
		public void LasRefineriasDeLaPartida04CarganSusPartesComoElExe() => CapturaEdificios.ComparaPartes(5);
	}
}
