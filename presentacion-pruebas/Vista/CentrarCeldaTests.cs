using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// datos/centrar-celda.json: `vista-capas.py <exe> centrar-celda … --casos 400 --semilla 7` (FUN_0047aeaf con la vista y el mundo al
	// azar y la celda dentro, en el borde o fuera del mundo; FUN_0047ae8c con un punto cualquiera en 16 bits).
	public class CentrarCeldaTests
	{
		sealed record Caso(int[] vista, int[] mundo, int[] celda, int[] camara, int[] punto, int[] centro);

		/// <summary>Centrar la vista en una celda deja la cámara del exe (bordes, centro y celdas), y el centro de una celda en píxeles es
		/// el del exe.</summary>
		[Fact]
		public void CentrarEnUnaCeldaYSuCentroSonLosDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "centrar-celda.json")));
			// la celda envuelve por los dos lados en algún caso (la esquina sale del mundo)
			Assert.Contains(casos, c => c.celda[0] * 24 - c.vista[0] / 2 < 0);
			Assert.Contains(casos, c => c.celda[0] * 24 - c.vista[0] / 2 >= c.mundo[0]);
			foreach (var c in casos)
			{
				var cam = new Camara { Ancho = c.vista[0], Alto = c.vista[1], AnchoMundo = c.mundo[0], AltoMundo = c.mundo[1] };
				Minimapa.CentrarEnCelda(cam, (short)c.celda[0], (short)c.celda[1]);
				Assert.Equal(c.camara, new[] { cam.Izquierda, cam.Arriba, cam.Derecha, cam.Abajo, cam.CentroX, cam.CentroY, cam.CeldaIzq, cam.CeldaArriba,
					cam.CeldaDer, cam.CeldaAbajo, cam.CeldaX, cam.CeldaY });
				var (x, y) = Minimapa.CentroDeCelda((short)c.punto[0], (short)c.punto[1]);
				Assert.Equal((c.centro[0], c.centro[1]), ((int)x, (int)y));
			}
		}
	}
}
