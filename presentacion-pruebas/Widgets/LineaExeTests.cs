using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Quien ve una línea de la interfaz (ruta del grupo, equis del botón de cerrar) ve los mismos píxeles que el exe: Bresenham con el recorte
/// al rectángulo vigente. Widgets/datos/linea.json lo vuelca herramientas/widgets-exe.py linea (FUN_0042041c emulada sobre una pantalla de 64 de ancho).</summary>
public class LineaExeTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "linea.json"))).RootElement;
	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	static List<(int Y, int X)> Pixeles(int[] l, int[] r)
	{
		var px = new List<(int Y, int X)>();
		LineaExe.Trazar(l[0], l[1], l[2], l[3], r[0], r[1], r[2], r[3], (x, y) => px.Add((y, x)));
		px.Sort();
		return px;
	}

	[Fact]
	public void LosPixelesSonLosDelExeConSuRecorte()
	{
		var vistos = 0;
		foreach (var c in Datos.EnumerateArray())
		{
			var esperado = c.GetProperty("pixeles").EnumerateArray().Select(p => (Y: p[1].GetInt32(), X: p[0].GetInt32())).ToList();
			var l = Ints(c.GetProperty("linea"));
			var r = Ints(c.GetProperty("recorte"));
			Assert.True(esperado.SequenceEqual(Pixeles(l, r).Distinct()), $"línea {string.Join(",", l)} recorte {string.Join(",", r)}");
			vistos += esperado.Count > 0 ? 1 : 0;
		}

		Assert.True(vistos >= 300, $"casos con píxeles: {vistos}");
	}

	/// <summary>Una línea que cae fuera del recorte no dibuja nada y una diagonal pura toca un píxel por paso (no los centros intermedios de Godot).</summary>
	[Fact]
	public void UnaDiagonalPuraTocaUnPixelPorPasoYLoDeFueraNoSeDibuja()
	{
		Assert.Equal(new[] { (0, 0), (1, 1), (2, 2), (3, 3) }, Pixeles(new[] { 0, 0, 3, 3 }, new[] { 0, 0, 63, 47 }));
		Assert.Empty(Pixeles(new[] { 100, 100, 120, 130 }, new[] { 0, 0, 63, 47 }));
	}
}
