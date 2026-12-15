using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Clip, Bar, Rectangle, Text y la etiqueta de Win (0x40) contra el exe: Widgets/datos/capas.json lo vuelca
/// herramientas/widgets-exe.py capas con los constructores reales, su dibujo y el vaciado de las capas FUN_00469120.</summary>
public class CapasTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "capas.json"))).RootElement;

	sealed class Grabador : IPintor
	{
		public readonly List<string> Ops = new();
		public byte UltimaFuente = 255;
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
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { Ops.Add($"a {x} {y} {t} {c} {a}"); UltimaFuente = f; }
	}

	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
	static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

	/// <summary>Cada objeto de capa nace en su capa con la bandera de destruirse, ordena sus esquinas como el exe y dibuja lo mismo (el
	/// recorte de Clip queda fijado); la etiqueta de un Win deja un Bar y un Text en la capa 7 con las vslots del exe; y vaciar las capas
	/// deja vacías las 0–7 y no toca la 8.</summary>
	[Fact]
	public void LosObjetosDeCapaSonComoLosDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4] };
		var traza = new List<string>();
		ui.Traza = (id, s) => traza.Add($"{id}:{s}");
		var porTipo = new Dictionary<string, int>();
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var a = Ints(c.GetProperty("args"));
			string tipo = c.GetProperty("tipo").GetString();
			porTipo[tipo] = porTipo.GetValueOrDefault(tipo) + 1;
			var g = new Grabador();
			traza.Clear();
			if (tipo == "etiqueta")
			{
				var w = new Win(ui, 9, (short)a[0], (short)a[1], (short)(System.Math.Abs(a[2]) % 200 + 1), (short)(System.Math.Abs(a[3]) % 100 + 1), 0, 0, 6, 1, 2, 3, 4, 5, 6);
				int antes = ui.Capas[7].Count;
				w.Etiqueta("Hola mundo", (uint)a[4], (byte)a[6]);
				var creados = ui.Capas[7].Skip(antes).ToList();
				Assert.Equal(c.GetProperty("creados").GetInt32(), creados.Count);
				foreach (var s in creados)
					if (s is Bar b) b.Dibujar(g); else ((Text)s).Dibujar(g);
				Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(Op), g.Ops);
				Assert.Equal((byte)a[6], g.UltimaFuente);
				continue;
			}
			ui.Recorte = new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = 639, Y1 = 479 };
			Show o;
			switch (tipo)
			{
				case "clip": var cl = new Clip(ui, (short)a[0], (short)a[1], (short)a[2], (short)a[3], (byte)a[7]); cl.Dibujar(g); o = cl; break;
				case "bar": var br = new Bar(ui, (short)a[0], (short)a[1], (short)a[2], (short)a[3], (uint)a[4], (byte)a[7]); br.Dibujar(g); o = br; break;
				case "rect": var rc = new Rectangle(ui, (short)a[0], (short)a[1], (short)a[2], (short)a[3], (uint)a[4], (byte)a[7]); rc.Dibujar(g); o = rc; break;
				default: var tx = new Text(ui, (short)a[0], (short)a[1], "Hola mundo", (uint)a[4], (byte)a[5], (byte)a[6], (byte)a[7]); tx.Dibujar(g); o = tx; break;
			}
			Assert.Equal(c.GetProperty("banderas").GetInt32(), (int)o.Banderas);
			Assert.Equal(c.GetProperty("capa").GetInt32(), (int)o.Capa);
			Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(Op), g.Ops);
			Assert.Equal(Ints(c.GetProperty("clip")), new[] { ui.Recorte.X0, ui.Recorte.Y0, ui.Recorte.X1, ui.Recorte.Y1 });
			if (c.GetProperty("fuente").GetInt32() >= 0) Assert.Equal(c.GetProperty("fuente").GetInt32(), (int)g.UltimaFuente);
		}
		Assert.Equal(Ints(Datos.GetProperty("capas_antes")), ui.Capas.Select(l => l.Count).ToArray());
		Capas.Vaciar(ui);
		Assert.Equal(Ints(Datos.GetProperty("capas_despues")), ui.Capas.Select(l => l.Count).ToArray());
		foreach (var capa in new byte[] { 2, 6, 6 }) new Bar(ui, 0, 0, 1, 1, 7, capa);
		Assert.Equal(Ints(Datos.GetProperty("raiz_antes")), ui.Capas.Select(l => l.Count).ToArray());
		ui.PonerRaiz(null);   // cambiar de pantalla vacía las capas
		Assert.Equal(Ints(Datos.GetProperty("raiz_despues")), ui.Capas.Select(l => l.Count).ToArray());
		Assert.True(porTipo.Count == 5 && porTipo.Values.All(n => n > 10), $"sin ejercer: {string.Join(", ", porTipo.Select(p => $"{p.Key} {p.Value}"))}");
	}

	/// <summary>Una capa con altas y bajas mezcladas: lo nuevo entra tras el cursor de la capa (al final si quedó en el fin; tras el que
	/// siguió a uno destruido, si no) y el vaciado la deja en el fin, así que el orden de dibujo es el del exe paso a paso.</summary>
	[Fact]
	public void ElOrdenDeUnaCapaEsElDelExe()
	{
		var ui = new Interfaz();
		var vivos = new Dictionary<int, Bar>();
		int fueraDelFinal = 0;
		foreach (var paso in Datos.GetProperty("orden").EnumerateArray())
		{
			var op = paso.GetProperty("op");
			switch (op[0].GetString())
			{
				case "alta": vivos[op[1].GetInt32()] = new Bar(ui, 0, 0, 1, 1, (uint)op[1].GetInt32(), 5); break;
				case "baja": vivos[op[1].GetInt32()].Destruir(); vivos.Remove(op[1].GetInt32()); break;
				default: Capas.Vaciar(ui); vivos.Clear(); break;
			}
			var orden = Ints(paso.GetProperty("orden"));
			Assert.Equal(orden, ui.Capas[5].Cast<Bar>().Select(b => (int)b.Color).ToArray());
			if (op[0].GetString() == "alta" && orden[^1] != op[1].GetInt32()) fueraDelFinal++;
		}
		Assert.True(fueraDelFinal > 20, $"{fueraDelFinal} altas fuera del final");
	}
}
