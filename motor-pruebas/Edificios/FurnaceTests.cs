using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/furnace (docs/tabla-edificios.csv idx 2). Las partes animadas que crea cada fundición de la partida 04 al cargarse (todas sus
	/// variantes y su fuego) son las del exe (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class FurnaceTests
	{
		[ConRecursosFact]
		public void LasFundicionesDeLaPartida04CarganSusPartesComoElExe() => CapturaEdificios.ComparaPartes(2);
	}
}
