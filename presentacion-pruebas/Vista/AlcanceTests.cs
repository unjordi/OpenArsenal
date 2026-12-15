using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Cuadro del alcance contra el exe: datos/alcance.json lo genera `herramientas/vista-capas.py <exe> alcance … --casos 80 --semilla 6`
	// (FUN_0041844f con el arnés de la vista: proyección sin envolver con el centro en (0, 0) y el último renglón en 0x7fff; textos "T<id>";
	// color 0x3fc8).
	public class AlcanceTests
	{
		sealed record Caso(int[] punto, int arma, int alcance, int texto_id, JsonElement[][] llamadas);

		[Fact]
		public void ElCuadroDelAlcanceYElNombreDelArmaSonLosDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "alcance.json")));
			Assert.Contains(casos, c => c.arma == 0);
			Assert.Contains(casos, c => c.arma != 0 && c.alcance > 1);
			var cam = new CamaraVista(256 * 24, 256 * 24, 0x7fff, 0x7fff, 0, 0, 0, 0, 0, 0, 0x7fff, 456);
			foreach (var c in casos)
			{
				var salida = new List<string>();
				Alcance.Dibujar(c.punto[0], c.punto[1], c.arma, c.alcance, c.texto_id, (x, y) =>
					{
						var (px, py, _) = Perspectiva.Proyectar(null, false, x, y, cam);
						return (px, py);
					},
					(x0, y0, x1, y1) => salida.Add($"l {x0} {y0} {x1} {y1} {0x3fc8} {Alcance.Ancho}"),
					(x, y, id) => salida.Add($"texto {x} {y} T{id} {0x3fc8} {Alcance.Alineacion} {Alcance.Fuente}"));
				Assert.Equal(c.llamadas.Select(l => string.Join(" ", l.Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : e.ToString()))), salida);
			}
		}
	}
}
