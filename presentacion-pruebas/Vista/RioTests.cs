using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Trazo del río contra el exe: datos/rio.json lo genera `herramientas/vista-capas.py <exe> rio … --casos 60 --semilla 2` (FUN_0043c2ea
	// sobre una lista sembrada con celdas y bordes al azar; la proyección de cada celda sale del exe, FUN_0047adbf; color 0x3cb8).
	public class RioTests
	{
		sealed record Caso(int[][] nodos, int[][] proyeccion, int[][] llamadas);

		[Fact]
		public void ElTrazoDelRioDibujaCuadrosYBrazosComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "rio.json")));
			Assert.Contains(casos, c => c.nodos.Length == 0);
			Assert.Contains(casos, c => c.nodos.Any(n => (n[2] | n[3]) == 0));
			Assert.Contains(casos, c => c.nodos.Any(n => (n[2] | n[3]) == 15));
			foreach (var c in casos)
			{
				var trazo = c.nodos.Select(n => new NodoRio((byte)n[0], (byte)n[1], (byte)n[2], (byte)n[3])).ToList();
				var salida = new List<int[]>();
				var k = 0;
				Rio.Dibujar(trazo, _ => (c.proyeccion[k][0], c.proyeccion[k++][1]), (x0, y0, x1, y1) => salida.Add(new[] { x0, y0, x1, y1, 0x3cb8 }));
				Assert.Equal(c.llamadas.Select(l => string.Join(",", l)), salida.Select(l => string.Join(",", l)));
			}
		}
	}
}
