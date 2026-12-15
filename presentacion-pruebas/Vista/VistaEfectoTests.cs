using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Efecto contra el exe: datos/efecto.json lo genera `herramientas/vista-capas.py <exe> efecto … --casos 120 --semilla 12` (FUN_00446558
	// con tipo, posición, capa y dueño al azar, unos ticks de FUN_004461ea; FUN_0046fb19 + el cuadro FUN_004690b8 con el arnés de la vista:
	// proyección sin envolver con el centro en 0 y el último renglón en 0x7fff).
	public class VistaEfectoTests
	{
		sealed record Caso(int tipo, int x, int y, int capa, int dueno, int sprite, int[][] dibujados);

		[Fact]
		public void ElEfectoSeDibujaConSuCuadroPosicionYColorComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "efecto.json")));
			Assert.NotEmpty(casos);
			Assert.True(casos.Select(c => c.capa).Distinct().Count() > 4);
			var cam = new CamaraVista(256 * 24, 256 * 24, 0x7fff, 0x7fff, 0, 0, 0, 0, 0, 0, 0x7fff, 456);
			foreach (var c in casos)
			{
				var (x, y, _) = Perspectiva.Proyectar(null, false, c.x, c.y, cam);
				var p = VistaEfecto.Pieza(c.capa, c.sprite, x, y, c.dueno);
				Assert.Equal(c.dibujados.Select(d => string.Join(",", d)), new[] { $"{p.Frame},{p.X},{p.Y},{p.Color}" });
			}
		}

		sealed record CasoRecorte(int tipo, int x, int y, int capa, int dueno, int sprite, int[][] dibujados, int[] cabecera, int[] limites, int[] punto);

		/// <summary>Con la vista acotada, el efecto se dibuja solo si su cuadro toca la vista en su punto proyectado; igual que el exe.</summary>
		[Fact]
		public void ElEfectoFueraDeLaVistaNoSeDibujaComoEnElExe()
		{
			// datos/efecto-recorte.json: `vista-capas.py <exe> efecto-recorte … --casos 300 --semilla 12` (cabecera de su cuadro y bordes de la
			// vista al azar alrededor del punto proyectado)
			var casos = JsonSerializer.Deserialize<CasoRecorte[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "efecto-recorte.json")));
			int dentro = 0, fuera = 0;
			foreach (var c in casos)
			{
				var p = VistaEfecto.PiezaEnVista(c.capa, c.sprite, c.punto[0], c.punto[1], c.dueno, (f, x, y) => VistaEdificio.EnVista((short)c.cabecera[0],
					(short)c.cabecera[1], (short)c.cabecera[2], (short)c.cabecera[3], (short)x, (short)y, (short)c.limites[0], (short)c.limites[1],
					(short)c.limites[2], (short)c.limites[3]));
				Assert.Equal(c.dibujados.Select(d => string.Join(",", d)), p is { } q ? new[] { $"{q.Frame},{q.X},{q.Y},{q.Color}" } : System.Array.Empty<string>());
				if (p == null) fuera++; else dentro++;
			}
			Assert.True(dentro > 30 && fuera > 30, $"sin ejercer: {dentro} dentro, {fuera} fuera");
		}
	}
}
