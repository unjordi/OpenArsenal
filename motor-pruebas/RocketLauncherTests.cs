using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	// Rocket Launcher (13) contra un Tank (9), medido con prueba_duelo.py … 1500 13 9 (1500 ticks iguales): el 13 del dueño 4 en (13, 8) y el
	// 9 del 3 en (15, 8), en guerra y cada uno con el otro en el enlace 0. Su 0x330 = FUN_0047132e es la ráfaga 0x340 (FUN_0041a1bc,
	// Logica.Rafaga.RocketLauncher) del arma 0x17 con el rumbo de la torreta (+0x70): 2 tiros cada 5 ticks desde la boca (8, −3, −6).
	public class RocketLauncherTests
	{
		// en el tick 37 la cuenta de la ráfaga (+0x54) va en 88 y el primer cohete ya le bajó la vida al Tank a 75; en el 44, el segundo, a 72
		[ConRecursosFact]
		public void ElRocketLauncherDisparaSuRafagaComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var a = ((IPartidaFabrica)p).CrearUnidad(13, 4, 4, 13 | 8 << 8, 0);
			var b = ((IPartidaFabrica)p).CrearUnidad(9, 3, 3, 15 | 8 << 8, 0);
			p.Diplomacia[3 * 8 + 4] |= 2;
			p.Diplomacia[4 * 8 + 3] |= 2;
			a.Trabajos.Enlazar(0, b.Movil);
			b.Trabajos.Enlazar(0, a.Movil);
			for (var t = 0; t < 37; t++)
				p.Tick();
			Assert.Equal((88, 2, 75), (a.Recarga, p.Proyectiles.Count, b.Vida));
			for (var t = 37; t < 44; t++)
				p.Tick();
			Assert.Equal((81, 72), (a.Recarga, b.Vida));
			Assert.Equal(0, p.FronteraCombate);
		}
	}
}
