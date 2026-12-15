using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>ScrollPanel y ScrollBtn contra el exe: Widgets/datos/lista.json lo vuelca herramientas/widgets-exe.py lista
/// (FUN_0047cfb4, FUN_0047d303) con listas horizontal y vertical que sobran, flechas y operaciones de la lista.</summary>
public class ListaTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "lista.json"))).RootElement;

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

	/// <summary>Un jugador recorre listas con las flechas, salta a un elemento, arrastra y las ve entrar: la posición, el tope, la
	/// dirección, el destino, las velocidades y el desvío de cada cuadro, el lugar de cada elemento, las flechas que se ocultan en el
	/// extremo, el cursor, la secuencia de vslots y el dibujo recortado son los del exe.</summary>
	[Fact]
	public void LaListaEsComoLaDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		int moviendo = 0, entrando = 0, ocultas = 0;
		foreach (var esc in Datos.GetProperty("escenarios").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Texto = id => $"#{id}" };
			var traza = new List<string>();
			var P = new Panel(ui, 1, 0, 0, 320, 240, 0x50, 10, 11, 12, 6);
			var listas = new List<ScrollPanel>();
			foreach (var l in Datos.GetProperty("listas").EnumerateArray())
			{
				var a = Ints(l);
				var L = new ScrollPanel(ui, (ushort)a[0], (short)a[1], (short)a[2], (short)a[3], (short)a[4], (short)a[5], (short)a[6], a[7] != 0);
				P.Agregar(L);
				for (int i = 0; i < 8; i++)
				{
					int x = a[7] == 0 ? i * a[9] : 2, y = a[7] == 0 ? 2 : i * a[9];
					L.Agregar(new Win(ui, (ushort)(a[8] + i), (short)x, (short)y, (short)(a[9] - 4), (short)(a[9] - 4), 0x50, 0, 6, 1, 2, 3, 4, 5, 6));
				}
				L.Recalcular();
				listas.Add(L);
			}
			var flechas = new List<ScrollBtn>();
			foreach (var f in Datos.GetProperty("flechas").EnumerateArray())
			{
				var a = Ints(f);
				var b = new ScrollBtn(ui, listas[a[1]], (ushort)a[0], (short)a[2], (short)a[3], 20, 20, (ushort)a[4]);
				P.Agregar(b);
				flechas.Add(b);
			}
			ui.Raiz = P;
			ui.Traza = (id, s) => traza.Add($"{id}:{s}");
			int k = 0;
			foreach (var c in esc.GetProperty("cuadros").EnumerateArray())
			{
				traza.Clear();
				foreach (var op in c.GetProperty("ops").EnumerateArray())
				{
					var L = listas[op[1].GetInt32()];
					switch (op[0].GetString())
					{
						case "ir": L.IrA((short)op[2].GetInt32()); break;
						case "entrar": L.Activar(); break;
						case "arrastrar": L.ArrastrarA(op[2].GetInt32()); break;
						default: L.Recalcular(); break;
					}
				}
				ui.Animar = c.GetProperty("animar").GetInt32() != 0;
				var e = Ints(c.GetProperty("entrada"));
				ui.Raton.CrudoX = (short)e[0]; ui.Raton.CrudoY = (short)e[1]; ui.Raton.CrudoBotones = (ushort)(e[2] | 0x400);
				ui.Cuadro(40);
				var g = new Grabador();
				P.Dibujar(g);
				Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(Op), g.Ops);
				var ls = c.GetProperty("listas");
				for (int i = 0; i < listas.Count; i++)
				{
					var L = listas[i];
					Assert.Equal(Ints(ls[i]), new[] { L.Direccion, L.Posicion, L.Destino, L.Tope, L.Velocidad, L.Desvio, L.VelDesvio, L.TopeDesvio });
				}
				Assert.Equal(Ints(c.GetProperty("estados")), listas.Cast<Win>().Concat(flechas).Select(w => (int)w.Estado).ToArray());
				Assert.Equal(c.GetProperty("rects").EnumerateArray().Select(r => string.Join(",", Ints(r))),
					listas.SelectMany(L => L.Hijos.Valores()).Select(w => $"{w.X0},{w.Y0},{w.X1},{w.Y1}"));
				Assert.Equal(c.GetProperty("cursor").GetInt32(), (int)ui.Raton.Cursor);
				if (listas.Any(L => L.Velocidad != 0)) moviendo++;
				if (listas.Any(L => L.VelDesvio != 0)) entrando++;
				if (flechas.Any(b => (b.Estado & 0x10) != 0)) ocultas++;
				k++;
			}
		}
		Assert.True(moviendo > 100 && entrando > 10 && ocultas > 100, $"sin ejercer: {moviendo} cuadros desplazando, {entrando} entrando, {ocultas} con una flecha oculta");
	}
}
