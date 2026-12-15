using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/factory (docs/tabla-edificios.csv idx 1). Las partes de la fábrica (vslot 0x298: puerta, chimenea y humo) de las
	/// fábricas de la partida 04 son las que el exe crea (datos/edificios.json).</summary>
	public class FactoryTests
	{
		[ConRecursosFact]
		public void LaFabricaCreaPuertaChimeneaYHumoComoElExe() => CapturaEdificios.ComparaPartes(1);
	}
}
