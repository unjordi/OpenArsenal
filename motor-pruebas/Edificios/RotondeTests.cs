using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/rotonde (docs/tabla-edificios.csv idx 8). La rotonda 1710 de la partida 04 (dueño 7, CPU) trae montada la Super Gun 1765.
	/// Un golpe de 1000 sin atacante a la Super Gun (0x178 = FUN_00416a84) la mata y deja la rotonda en 100; la rotonda recupera sus celdas y crea su
	/// parte 0x7f con el rumbo del arma (0x334 = FUN_004167bc); en el siguiente recuento arranca (FUN_0041665e) y la CPU elige del plan de su
	/// campamento la Super Gun. Valores del exe tras 30 ticks (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class RotondeTests
	{
		[ConRecursosFact]
		public void SinSuArmaLaRotondaVuelveAEncargarlaComoElExe()
		{
			var exe = CapturaEdificios.Rotonda();
			var p = Partida04.Cargar();
			var rotonda = p.EdificiosPorId[1710];
			Assert.Equal(exe.ProduccionAntes, CapturaEdificios.Produccion(rotonda));   // con el arma montada no arranca
			p.GolpearObjeto(1765, 1000);
			for (var t = 0; t < 30; t++)
				p.Tick();
			Assert.Equal(exe.Vida, rotonda.Vida);
			Assert.Equal(exe.Partes, CapturaEdificios.Partes(rotonda));
			Assert.Equal(exe.Produccion, CapturaEdificios.Produccion(rotonda));
			Assert.Equal(0, p.FronteraCombate);
		}
	}
}
