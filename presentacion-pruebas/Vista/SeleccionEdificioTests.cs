using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Selección del edificio contra el exe: datos/seleccion-edificio.json lo genera `herramientas/vista-capas.py <exe> seleccion-edificio
	// … --casos 156 --semilla 10` (FUN_0040f45f + FUN_0040f4fa sobre edificios 0–12 de la fábrica con posición, escala, vida y dueño al azar).
	public class SeleccionEdificioTests
	{
		sealed record Caso(int tipo, int x, int y, float escala, int vida, int color, int radio, int barra, JsonElement[][] dibujados);

		[Fact]
		public void LasEsquinasElCorazonYLaBarraDelEdificioSonLasDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "seleccion-edificio.json")));
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.escala != 1f);
			Assert.Contains(casos, c => c.barra is > 0 and < 28);
			foreach (var c in casos)
			{
				var salida = new List<string>();
				Seleccion.Edificio(c.x, c.y, Motor.Datos.Edificios.Huella[c.tipo], c.escala, c.vida, Motor.Datos.Edificios.VidaMax[c.tipo], c.color,
					(f, x, y, col) => salida.Add($"{f} {x} {y} {col}"), (x0, y0, x1, y1, _) => salida.Add($"r {x0} {y0} {x1} {y1} {0x39ac}"));
				Assert.Equal(c.dibujados.Select(l => string.Join(" ", l.Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString()))), salida);
			}
		}
	}
}
