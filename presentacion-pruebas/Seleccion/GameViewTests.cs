using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/gameview.json: `seleccion-exe.py gameview … --casos 400 --semilla 2` (FUN_0047481a con rectángulo y ratón al azar y en los
	// bordes; FUN_00474811 con el cursor que pone).
	public class GameViewTests
	{
		sealed record Caso(int[] rect, int[] raton, int dentro, int[] cursor);

		/// <summary>La vista del mapa toma el ratón solo con un margen de 1 dentro de su rectángulo y pone el cursor de mira, como el exe.</summary>
		[Fact]
		public void LaVistaTomaElRatonConMargenYPoneLaMira()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "gameview.json")));
			Assert.True(casos.Count(c => c.dentro != 0) > 30 && casos.Count(c => c.dentro == 0) > 30);
			// el borde: ratón a 1 del lado, que no está dentro
			Assert.Contains(casos, c => c.dentro == 0 && c.raton[0] == c.rect[0] + 1 && c.raton[1] > c.rect[1] + 1 && c.raton[1] < c.rect[3] - 1);
			var ui = new Interfaz();
			foreach (var c in casos)
			{
				var v = new GameView(ui, 0x1d, (short)c.rect[0], (short)c.rect[1], (short)(c.rect[2] - c.rect[0] + 1), (short)(c.rect[3] - c.rect[1] + 1));
				v.X0 = (short)c.rect[0]; v.Y0 = (short)c.rect[1]; v.X1 = (short)c.rect[2]; v.Y1 = (short)c.rect[3];
				ui.Raton.X = (short)c.raton[0]; ui.Raton.Y = (short)c.raton[1];
				Assert.Equal(c.dentro != 0, v.RatonDentro());
				v.CursorPorEstilo();
				Assert.Equal(c.cursor.Single(), ui.Raton.Cursor);
			}
		}
	}
}
