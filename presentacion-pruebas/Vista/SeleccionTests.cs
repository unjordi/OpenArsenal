using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Indicador de selección contra el exe: datos/seleccion.json lo genera `herramientas/vista-capas.py <exe> seleccion … --casos 400
	// --semilla 8` (DeviceFocus principal y secundario con vida, combustible, máximos, color, rango, marcas, DAT_004d4b5e y umbral de
	// reparación al azar; colores marcados verde 0x39ac, rojo 0x3fc8, azul 0x3cb8, amarillo 0x3990, blanco 0x3988).
	public class SeleccionTests
	{
		sealed record Caso(bool principal, int x, int y, int vida, int combustible, int vida_max, int combustible_max, int color, int rango,
			int marcas, int siempre, int umbral, JsonElement[][] dibujados);

		static readonly Dictionary<ColorSeleccion, int> Marca = new()
		{
			[ColorSeleccion.Verde] = 0x39ac, [ColorSeleccion.Rojo] = 0x3fc8, [ColorSeleccion.Azul] = 0x3cb8,
			[ColorSeleccion.Amarillo] = 0x3990, [ColorSeleccion.Blanco] = 0x3988,
		};

		[Fact]
		public void ElIndicadorDeSeleccionSeDibujaComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Vista", "datos", "seleccion.json")));
			Assert.NotEmpty(casos);
			// las dos direcciones de cada barra: se ve y no se ve (por umbral o por la mitad del depósito), y el depósito vacío
			var e = casos.Select(c => new Enfoque(c.x, c.y, c.vida, c.combustible, c.vida_max, c.combustible_max, c.color, c.rango, c.marcas)).ToArray();
			Assert.Contains(casos.Zip(e), p => p.First.siempre == 0 && !Seleccion.MuestraVida(p.Second, p.First.umbral));
			Assert.Contains(casos.Zip(e), p => p.First.siempre == 0 && Seleccion.MuestraVida(p.Second, p.First.umbral));
			Assert.Contains(casos.Zip(e), p => p.First.siempre == 0 && p.First.combustible > 0 && !Seleccion.MuestraCombustible(p.Second));
			Assert.Contains(casos, c => c.siempre == 1 && c.combustible == 0);
			for (var i = 0; i < casos.Length; i++)
			{
				var c = casos[i];
				var salida = new List<string>();
				Seleccion.Dibujar(e[i], c.principal, c.siempre != 0, c.umbral, (f, x, y, col) => salida.Add($"{f} {x} {y} {col}"),
					(x0, y0, x1, y1, col) => salida.Add($"r {x0} {y0} {x1} {y1} {Marca[col]}"));
				Assert.Equal(c.dibujados.Select(l => string.Join(" ", l.Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString()))), salida);
			}
		}
	}
}
