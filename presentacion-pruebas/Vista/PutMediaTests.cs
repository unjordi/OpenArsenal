using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// datos/put-media.json: `vista-capas.py <exe> put-media … --casos 300 --semilla 3`: la vslot 0x18 real del PutMediaObj (FUN_00474db1 → FUN_0043f169) con la
	// celda del ratón y el tile del pincel al azar, vista plana con la cámara al azar (a veces junto al borde del mundo); anotadas FUN_0042096a (baldosa, x, y,
	// ancho, alto) y la lista de dibujo del objeto. El remake: PutMedia.Colocar con Perspectiva.Proyectar (FUN_0047acb2).
	public class PutMediaTests
	{
		sealed record Camara(int mundo_ancho, int mundo_alto, int media_x, int media_y, int izq, int der, int arriba, int abajo, int centro_x,
			int pantalla_centro, int pantalla_abajo, int vista_alto);
		sealed record Caso(int tile, int[] celda, int[] mundo, Camara camara, int capa, int[][] llamadas);

		/// <summary>Con el pincel de terreno del editor, la baldosa bajo el ratón se dibuja donde y como en el exe, en la capa 5, también cerca del borde del mundo.</summary>
		[Fact]
		public void LaBaldosaDelPincelSeDibujaComoEnElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "put-media.json")));
			Assert.True(casos.Select(c => c.tile).Distinct().Count() > 5, "sin ejercer: pocas baldosas distintas");
			Assert.NotEmpty(casos);
			foreach (var c in casos)
			{
				Assert.Equal(PutMedia.Capa, c.capa);
				var g = c.camara;
				var cam = new CamaraVista(g.mundo_ancho, g.mundo_alto, g.media_x, g.media_y, g.izq, g.der, g.arriba, g.abajo, g.centro_x,
					g.pantalla_centro, g.pantalla_abajo, g.vista_alto);
				var d = PutMedia.Colocar((c.celda[0], c.celda[1]), (byte)c.tile, (x, y) =>
				{
					var (px, py, _) = Perspectiva.Proyectar(null, false, (short)x, (short)y, cam);
					return (px, py);
				});
				var exe = Assert.Single(c.llamadas);
				Assert.Equal(new[] { exe[0], exe[1], exe[2] }, new[] { d.Indice, d.X, d.Y });
				Assert.Equal(new[] { PutMedia.Lado, PutMedia.Lado }, new[] { exe[3], exe[4] });
				Assert.Equal(Pieza.Tile, d.Pieza);
			}
		}
	}
}
