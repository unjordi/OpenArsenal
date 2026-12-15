using System.IO;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Embarque del camión (vslot 0x468 del Truck = FUN_0042f30e): el 1470 de la partida 04 (dueño 2, sin mina ni fundición, ocioso, var 8 en
	// 0) con el enlace 0x12 al grupo 1214 de su dueño sigue al grupo; posiciones medidas en el exe con diferencial/partida_exe.py
	// (CAMION_GRUPO=1470,1214).
	public class TruckCamionGrupoTests
	{
		[ConRecursosFact]
		public void ElCamionOciosoSigueASuGrupoComoElExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
				raiz = raiz.Parent;
			Assert.NotNull(raiz);
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")), new[] { Camion.RolMina, Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")));
			var c = p.Camiones.Find(x => x.Id == 1470);
			c.Trabajos.Enlazar(0x12, p.EdificiosPorId[1214]);
			for (var t = 0; t <= 100; t++)
				p.Tick();
			var m = c.Movil;
			Assert.Equal((85, 133, 2036, 3220), (m.Celda & 0xff, m.Celda >> 8, (int)m.Px, (int)m.Py));
			for (var t = 101; t <= 299; t++)
				p.Tick();
			Assert.Equal((78, 128, 1884, 3084, 33554432), (m.Celda & 0xff, m.Celda >> 8, (int)m.Px, (int)m.Py, (int)m.Banderas & 0x3f3412f));
		}
	}
}
