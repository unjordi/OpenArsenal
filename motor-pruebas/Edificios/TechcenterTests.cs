using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/techcenter (docs/tabla-edificios.csv idx 9). Las partes animadas que crea cada centro tecnológico de la partida 04 al cargarse (todas sus
	/// variantes y su fuego) son las del exe (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class TechcenterTests
	{
		[ConRecursosFact]
		public void LasCentrosTecnologicosDeLaPartida04CarganSusPartesComoElExe() => CapturaEdificios.ComparaPartes(9);
	}
}
