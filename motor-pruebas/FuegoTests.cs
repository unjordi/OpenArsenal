using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// El fuego de los edificios en el recuento (0x324 = FUN_0040bf01 con +0x32 & 0x180) en la partida 04: el búnker 2326 (dueño 7) llega con
	// vida 16 y fuego grande (−8 por recuento) y el 2076 (dueño 2) con vida 102 y fuego chico (−4), que en el primer recuento baja de la
	// cuarta parte de su vida máxima y se vuelve grande. Valores medidos en el exe con diferencial/partida_exe.py.
	public class FuegoTests
	{
		[ConRecursosFact]
		public void LosBunkeresArdenHastaDestruirseComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			Unidades.Edificio b1 = p.EdificiosPorId[2326], b2 = p.EdificiosPorId[2076];
			for (var t = 0; t < 26; t++)
				p.Tick();
			Assert.Equal((8, 0x11800100u, 98, 0x11800100u), ((int)b1.Vida, b1.Banderas, (int)b2.Vida, b2.Banderas));
			for (var t = 26; t < 52; t++)
				p.Tick();
			Assert.Equal((0, false, 90), ((int)b1.Vida, p.Edificios.Contains(b1), (int)b2.Vida));
			Assert.Equal(5, p.Proyectiles.Count);   // los fragmentos de la destrucción
			Assert.Contains((847, 7, 5, 50086, 0), p.AvisosDelTick);
			for (var t = 52; t < 364; t++)
				p.Tick();
			Assert.Equal((0, false, 12), ((int)b2.Vida, p.Edificios.Contains(b2), p.Proyectiles.Count));
			Assert.Equal(new[] { (838, 2, 3, 16764, 0), (847, 2, 5, 17021, 0) }, p.AvisosDelTick);
		}
	}
}
