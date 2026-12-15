using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/airfield (docs/tabla-edificios.csv idx 4). Las partes animadas que crea cada aeródromo de la partida 04 al cargarse (todas sus
	/// variantes y su fuego) son las del exe (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class AirfieldTests
	{
		[ConRecursosFact]
		public void LasAerodromosDeLaPartida04CarganSusPartesComoElExe() => CapturaEdificios.ComparaPartes(4);
	}
}
