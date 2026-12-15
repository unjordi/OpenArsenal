using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Producción del búnker en el recuento (0x1a8 = FUN_0040c178 con 0x2ec = FUN_0040aead, el mismo paso que la fábrica): en la partida 04
	// los búnkeres 2288 y 2326 del dueño 7 (CPU, sin arma montada) producen una Battery (39); el 2288 termina hacia el tick 2184 y su
	// entrega (0x2e4 = FUN_004164ec) crea la Battery en su celda y vacía sus variables. Valores medidos en el exe con diferencial/partida_exe.py.
	public class BatteryTests
	{
		[ConRecursosFact]
		public void LosBunkeresProducenComoElExe()
		{
			var p = PartidaDelExe.Cargar();
			var b = p.EdificiosPorId[2288];
			for (var t = 0; t < 26; t++)
				p.Tick();
			Assert.Equal((83, 1556, 900), (b.Trabajos.Leer(9), b.Trabajos.Leer(0xf), b.Trabajos.Leer(0x10)));
			Assert.Equal((55, 2704, 1600), (p.EdificiosPorId[2326].Trabajos.Leer(9), p.EdificiosPorId[2326].Trabajos.Leer(0xf), p.EdificiosPorId[2326].Trabajos.Leer(0x10)));
			Assert.Equal(114566, p.Metal[7]);
			for (var t = 26; t < 2210; t++)
				p.Tick();
			Assert.Empty(b.Trabajos.Pila());
			Assert.Equal((0, 0, 0, 0), (b.Trabajos.Leer(9), b.Trabajos.Leer(0xf), b.Trabajos.Leer(0x10), b.Frontera));   // entregó (0x1f0 vacía sus variables)
			Assert.Equal(113920, p.Metal[7]);
		}
	}
}
