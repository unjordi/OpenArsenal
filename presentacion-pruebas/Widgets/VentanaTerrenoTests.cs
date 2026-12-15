using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>La ventana que abre FUN_0043bc84 y el botón X (FUN_0047d49a) contra el exe: Widgets/datos/ventana-terreno.json lo vuelca herramientas/widgets-exe.py ventana-terreno.</summary>
public class VentanaTerrenoTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "ventana-terreno.json"))).RootElement;
	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	sealed class Grabador : IPintor
	{
		public readonly List<string> Ops = new();
		public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add($"h {x0} {y} {x1} {c}");
		public void Vertical(int x, int y0, int y1, uint c) => Ops.Add($"v {x} {y0} {y1} {c}");
		public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r {x0} {y0} {x1} {y1} {c}");
		public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add($"f {x0} {y0} {x1} {y1}");
		public void Texto(int x, int y, string t, byte f, uint c, byte m) { }
		public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
		public void Sprite(int i, int x, int y, byte m) { }
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) { }
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
		public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
		public void SpriteRaton(int i, int x, int y, byte m) { }
		public void Linea(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"l {x0} {y0} {x1} {y1} {c}");
	}

	static string Describir(JsonElement e)
	{
		var r = Ints(e.GetProperty("rect")); var k = Ints(e.GetProperty("colores"));
		string s = $"{e.GetProperty("clase").GetString()} {e.GetProperty("id").GetInt32()} e{e.GetProperty("estado").GetInt32()} s{e.GetProperty("estilo").GetInt32()} a{e.GetProperty("ayuda").GetInt32()} [{r[0]} {r[1]} {r[2]} {r[3]}] c{k[0]}/{k[1]}/{k[2]}/{k[3]}/{k[4]}/{k[5]}/{k[6]}";
		if (e.TryGetProperty("contador", out var c)) { var v = Ints(c); s += $" n{v[0]},{v[1]},{v[2]},{v[3]},{v[4]},{v[5]},{v[6]}"; }
		else if (e.TryGetProperty("boton", out var b)) { var v = Ints(b); s += $" b{v[0]},{v[1]},{v[2]}"; }
		return s;
	}

	/// <summary>Marca el widget 0x5f, crea la ventana solo si no había una 0x11c (una segunda llamada no cambia nada) con el botón X, la ventana de eco, el contador y el botón en
	/// su orden y con sus rectángulos, colores y funciones; la X se dibuja (en reposo y hundida) y cierra a su padre como en el exe.</summary>
	[ConRecursosFact]
	public void LaVentanaDelGeneradorEsComoLaDelExe()
	{
		int k = 0, conX = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = PantallaGeneradorTests.NuevaInterfaz();
			var raiz = (Panel)ui.Raiz;
			var w5f = new Panel(ui, 0x5f, 5, 5, 20, 20, 0x50, 1, 2, 3, 6);
			raiz.Agregar(w5f);
			if (c.GetProperty("previa").GetInt32() != 0)
				raiz.Agregar(new Panel(ui, 0x11c, 1, 1, 30, 30, 0x50, 4, 5, 6, 6));
			var o = new PantallaGeneradorTests.Opciones { Valor4bbe70 = (byte)c.GetProperty("b70").GetInt32() };
			Assert.Equal(c.GetProperty("antes5f").GetInt32(), w5f.Estado);
			PantallaGenerador.AbrirVentanaTerreno(ui, o);
			Assert.Equal(c.GetProperty("raiz_hijos1").GetInt32(), raiz.Hijos.Valores().Count());
			PantallaGenerador.AbrirVentanaTerreno(ui, o);
			Assert.Equal(c.GetProperty("despues5f").GetInt32(), w5f.Estado);
			Assert.Equal(c.GetProperty("raiz_hijos").GetInt32(), raiz.Hijos.Valores().Count());
			var v = (Panel)ui.BuscarId(0x11c);
			Assert.Equal(Describir(c.GetProperty("ventana")), PantallaGeneradorTests.Describir(v, o));
			var hijos = v.Hijos.Valores().ToList();
			var esperado = c.GetProperty("arbol").EnumerateArray().Select(Describir).ToList();
			Assert.Equal(esperado.Count, hijos.Count);
			for (int i = 0; i < esperado.Count; i++)
				Assert.True(esperado[i] == PantallaGeneradorTests.Describir(hijos[i], o), $"caso {k} hijo {i}:\n exe {esperado[i]}\n rem {PantallaGeneradorTests.Describir(hijos[i], o)}");
			if (c.GetProperty("previa").GetInt32() == 0)
			{
				var x = Assert.IsType<BotonCerrar>(hijos[0]);
				int h = 0;
				foreach (var d in c.GetProperty("x_dibujo").EnumerateArray())
				{
					x.Estado = (ushort)(x.Estado & ~0x20 | (h == 1 ? 0x20 : 0));
					var g = new Grabador();
					x.Dibujar(g);
					var ed = d.GetProperty("ops").EnumerateArray().Select(e => string.Join(" ", e.EnumerateArray().Select(a => a.ValueKind == JsonValueKind.String ? a.GetString() : a.GetInt64().ToString()))).ToList();
					Assert.True(ed.SequenceEqual(g.Ops), $"caso {k} X {h}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", g.Ops)}");
					Assert.Equal((uint)d.GetProperty("fondo").GetInt64(), x.Fondo());
					h++;
				}

				v.Estado = 0;
				x.Accion();
				Assert.Equal(c.GetProperty("x_accion").GetInt32(), v.Estado);
				conX++;
			}

			k++;
		}

		Assert.True(conX >= 6, $"sin ejercer: {conX} ventanas nuevas");
	}
}
