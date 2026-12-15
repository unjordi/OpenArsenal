using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// El Truck PRODUCIDO corre como camión: la fábrica 2434 del humano (ociosa) con el encargo 1 (diferencial: FABRICA_ENCARGO=2434,1)
	// produce en 25 pasos el camión 2466, que entra, sale y queda ocioso en (115,53). Valores medidos en el exe con diferencial/partida_exe.py.
	public class TruckProducidoTests
	{
		[ConRecursosFact]
		public void ElTruckProducidoEsUnCamionComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			p.EdificiosPorId[2434].Encargo = 1;
			for (var t = 0; t < 1000; t++)
				p.Tick();
			var c = p.Tierra.OfType<Camion>().Single(x => x.Id == 2466);
			var m = c.Movil;
			Assert.Equal((115, 53, 2748, 1260, 2000, 512), (m.Celda & 0xff, m.Celda >> 8, (int)m.Px, (int)m.Py, (int)m.Combustible, (int)m.Banderas));
			Assert.Equal((50, 1176, 96), ((int)c.Cuerpo.Vida, c.Cuerpo.Sprite, c.Cuerpo.Nombre));
			Assert.Same(p.EdificiosPorId[2434], c.Trabajos.Enlace<Unidades.Edificio>(4));
			Assert.DoesNotContain(c, p.Camiones);   // la sección de camiones de la fila es la de los del archivo
		}
	}
}
