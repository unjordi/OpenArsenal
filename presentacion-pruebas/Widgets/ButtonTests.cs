using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Button contra el exe: Widgets/datos/boton.json lo vuelca herramientas/widgets-exe.py boton con botones reales
/// (FUN_0047bc31) en un panel, ratón al azar, dibujo y búsqueda por clave (FUN_0047d85a).</summary>
public class ButtonTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "boton.json"))).RootElement;

	sealed class Grabador : IPintor
	{
		public readonly List<string> Ops = new();
		public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add($"h {x0} {y} {x1} {c}");
		public void Vertical(int x, int y0, int y1, uint c) => Ops.Add($"v {x} {y0} {y1} {c}");
		public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r {x0} {y0} {x1} {y1} {c}");
		public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add($"f {x0} {y0} {x1} {y1}");
		public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add($"t {x} {y} {f} {c} {m}");
		public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add($"b {x} {y} {t} {c} {m} {f}");
		public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
		public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
		public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a} {f}");
	}

	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
	static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

	/// <summary>Un jugador pulsa botones de cada modo y estilo: la acción se dispara cuando el exe la dispara, el sonido es el del
	/// botón, el estado, la secuencia de vslots y el dibujo (sprite y texto centrados, desplazados al hundirse, sprite siguiente con el
	/// estilo 4, color de texto alterno) son los del exe, y la búsqueda por id y texto encuentra al mismo botón.</summary>
	[Fact]
	public void ElBotonEsComoElDelExe()
	{
		int acciones = 0, dibujos = 0, claves = 0, hundidosDibujados = 0;
		foreach (var esc in Datos.GetProperty("escenarios").EnumerateArray())
		{
			var ui = new Interfaz { Negro = 0, Gris = 0, Blanco = 0, Verde = 0, Texto = id => $"#{id}" };
			var traza = new List<string>();
			var disparos = new List<int>();
			var P = new Panel(ui, 1, 0, 0, 320, 240, 0x50, 10, 11, 12, 6);
			var todos = new List<Win> { P };
			foreach (var b in Datos.GetProperty("botones").EnumerateArray())
			{
				var a = Ints(b);
				var w = new Button(ui, (ushort)a[0], (short)a[1], (short)a[2], (short)a[3], (short)a[4], x => disparos.Add(x.Id), (ushort)a[5],
					(ushort)a[6], (ushort)a[7], (byte)a[8], (ushort)a[9], a[10] != 0, 1, 2, 3, 4, 5, 6);
				P.Agregar(w);
				todos.Add(w);
			}
			ui.Raiz = P;
			ui.Traza = (id, s) => traza.Add($"{id}:{s}");
			int k = 0;
			foreach (var c in esc.GetProperty("cuadros").EnumerateArray())
			{
				var e = Ints(c.GetProperty("entrada"));
				ui.Raton.CrudoX = (short)e[0]; ui.Raton.CrudoY = (short)e[1]; ui.Raton.CrudoBotones = (ushort)(e[2] | 0x400);
				traza.Clear(); ui.Sonidos.Clear(); ui.Ayudas.Clear(); disparos.Clear();
				ui.Cuadro(40);
				Assert.Equal(Ints(c.GetProperty("acciones")), disparos.ToArray());
				Assert.Equal(c.GetProperty("sonidos").EnumerateArray().Select(s => (s[0].GetInt32(), s[1].GetInt32())), ui.Sonidos.Select(s => ((int)s.Id, s.X)));
				Assert.Equal(Ints(c.GetProperty("ayudas")), ui.Ayudas.Select(a => (int)a).ToArray());
				Assert.Equal(Ints(c.GetProperty("widgets")), todos.Select(w => (int)w.Estado).ToArray());
				int Id(Win x) => x == null ? 0 : x.Id;
				Assert.Equal(Ints(c.GetProperty("gestor")), new[] { Id(ui.Bajo), Id(ui.Capturado), Id(ui.Foco), (int)ui.Ayuda, (int)ui.Repeticion });
				if (c.TryGetProperty("dibujo", out var d))
				{
					var g = new Grabador();
					P.Dibujar(g);
					Assert.Equal(d.EnumerateArray().Select(Op), g.Ops);
					dibujos++;
					hundidosDibujados += todos.Skip(1).Count(w => (w.Estado & 0x20) != 0 && (w.Estilo & 0x84) != 0);
				}
				if (c.TryGetProperty("clave", out var cl))
				{
					var v = Ints(cl);
					var w = ui.BuscarClave((uint)v[0], (uint)v[1]);
					Assert.Equal(v[2], w == null ? 0 : w.Id);
					claves++;
				}
				acciones += disparos.Count;
				k++;
			}
		}
		Assert.True(acciones > 5 && dibujos == 300 && claves == 30 && hundidosDibujados > 50, $"sin ejercer: {acciones} acciones, {dibujos} dibujos, {claves} claves, {hundidosDibujados} hundidos dibujados");
	}
}
