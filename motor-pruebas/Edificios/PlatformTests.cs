using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/platform (docs/tabla-edificios.csv idx 11). Las partes animadas que crea cada plataforma de la partida 04 al cargarse (todas sus
	/// variantes y su fuego) son las del exe (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class PlatformTests
	{
		[ConRecursosFact]
		public void LasPlataformasDeLaPartida04CarganSusPartesComoElExe() => CapturaEdificios.ComparaPartes(11);
	}
}
