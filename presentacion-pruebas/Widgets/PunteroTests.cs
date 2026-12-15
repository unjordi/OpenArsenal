using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Cursor y recuadro de ayuda contra el exe: Widgets/datos/puntero.json lo vuelca herramientas/widgets-exe.py puntero
/// (FUN_00446987, FUN_0044682c y FUN_0044673c con un banco del ratón sintético y las fuentes cargadas).</summary>
public class PunteroTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "puntero.json"))).RootElement;

	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
	static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

	sealed class Grabador : IPintor
	{
		public readonly List<string> Ops = new();
		public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add($"h {x0} {y} {x1} {c}");
		public void Vertical(int x, int y0, int y1, uint c) => Ops.Add($"v {x} {y0} {y1} {c}");
		public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r {x0} {y0} {x1} {y1} {c}");
		public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add($"f {x0} {y0} {x1} {y1}");
		public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add($"t {x} {y} {f} {c} {m}");
		public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add($"b {x} {y} {t} {c} {m} {f}");
		public void Sprite(int i, int x, int y, byte m) => Ops.Add($"banco4 {i} {x} {y} {m}");
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a}");
		public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
		public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
	}

	static byte[] Pcx()
	{
		for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
		{
			var p = Path.Combine(d.FullName, "recursos", "V2", "graficos", "fuentes", "arsfonts.pcx");
			if (File.Exists(p)) return File.ReadAllBytes(p);
		}
		throw new FileNotFoundException("[PunteroTests] falta recursos/V2/graficos/fuentes/arsfonts.pcx: inicializa el submódulo recursos/");
	}

	/// <summary>Con el ratón encendido el cursor se dibuja en su posición y, si hay texto de ayuda, el recuadro sale a la derecha del
	/// cuadro del cursor con el tamaño, el corte en líneas y los colores del exe; apagado no se dibuja nada.</summary>
	[ConRecursosFact]
	public void ElCursorYSuAyudaSeDibujanComoEnElExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		var rojos = Ints(Datos.GetProperty("rojos")).Select(v => (uint)v).ToArray();
		var cab = Datos.GetProperty("cabeceras").EnumerateArray().Select(Ints).ToArray();
		var ui = new Interfaz
		{
			Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Granate = rojos[0], Fuentes = Fuentes.Cargar(Pcx()),
			CuadroRaton = i => ((short)cab[i][0], (short)cab[i][1], (short)cab[i][2], (short)cab[i][3]),
		};
		int ayudas = 0, apagados = 0, k = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var texto = Ints(c.GetProperty("texto")).Select(v => (byte)v).ToArray();
			ui.Raton.Palabra = (ushort)(c.GetProperty("visible").GetInt32() != 0 ? 0x400 : 0);
			ui.Raton.X = (short)c.GetProperty("x").GetInt32(); ui.Raton.Y = (short)c.GetProperty("y").GetInt32();
			ui.Raton.CursorCuadro = (ushort)c.GetProperty("cuadro").GetInt32();
			ui.BorrarAyuda();
			if (texto.Length > 0)
			{
				ui.CortarAyuda(texto.Append((byte)0).ToArray());
				Assert.Equal(Ints(c.GetProperty("caja")), new int[] { ui.AnchoAyuda, ui.AltoAyuda });
				Assert.Equal(c.GetProperty("cortado").GetString(), ui.AyudaCortada);
			}
			var p = new Grabador();
			ui.Raton.Dibujar(p, ui);
			var e = c.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
			Assert.True(e.SequenceEqual(p.Ops), $"caso {k}:\n exe {string.Join(" | ", e)}\n rem {string.Join(" | ", p.Ops)}");
			if (e.Any(o => o[0] == 'c')) ayudas++;
			if (e.Count == 0) apagados++;
			k++;
		}
		Assert.True(ayudas > 150 && apagados > 30, $"sin ejercer: {ayudas} ayudas, {apagados} apagados");
	}
}
