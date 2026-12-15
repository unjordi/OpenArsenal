using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Lista de mensajes del HUD contra el exe: Widgets/datos/mensajes.json lo vuelca herramientas/widgets-exe.py mensajes
/// (FUN_00442ba9, FUN_00442bea, FUN_00442c26 y MessageObj FUN_00442dcc/FUN_00442eab/FUN_00442e8b).</summary>
public class MensajesTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "mensajes.json"))).RootElement;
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
		public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a}");
		public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
		public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"raton {i} {x} {y} {m}");
	}

	static byte[] Pcx()
	{
		for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
		{
			var p = Path.Combine(d.FullName, "recursos", "V2", "graficos", "fuentes", "arsfonts.pcx");
			if (File.Exists(p)) return File.ReadAllBytes(p);
		}
		throw new FileNotFoundException("[MensajesTests] falta recursos/V2/graficos/fuentes/arsfonts.pcx: inicializa el submódulo recursos/");
	}

	/// <summary>Los mensajes nuevos entran arriba de la lista y se dibujan de abajo hacia arriba en renglones de la fuente 1 (el primero y
	/// los resaltados en fuente 6, el gris claro en blanco), los que no caben se destruyen, y la tecla espacio lleva la vista a la celda
	/// del primero si tiene, como en el exe.</summary>
	[ConRecursosFact]
	public void LaListaDeMensajesEsComoLaDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		var fuentes = Fuentes.Cargar(Pcx());
		int destruidos = 0, centrados = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Fuentes = fuentes };
			var cen = new List<string>();
			ui.CentrarVista = (x, y) => cen.Add($"{x} {y}");
			ushort sinCelda = (ushort)c.GetProperty("sinCelda").GetInt32();
			var l = Ints(c.GetProperty("lista"));
			var lista = new MessageList(ui, (short)l[0], 0x96, 0x28, (short)l[1]);
			Assert.Equal(c.GetProperty("estado").GetInt32(), lista.Estado);
			var traza = new List<string>();
			ui.Traza = (id, s) => traza.Add($"{id}:{s}");
			int j = 0;
			foreach (var cu in c.GetProperty("cuadros").EnumerateArray())
			{
				foreach (var a in cu.GetProperty("altas").EnumerateArray())
				{
					var t = System.Text.Encoding.Latin1.GetString(Ints(a.GetProperty("texto")).Select(v => (byte)v).ToArray());
					var cm = Ints(a.GetProperty("campos"));
					var m = new MessageObj(ui, t, (ushort)cm[0], (ushort)cm[1], (ushort)cm[2], (uint)a.GetProperty("color").GetInt32(), (ushort)a.GetProperty("celda").GetInt32(), sinCelda);
					Assert.Equal(a.GetProperty("estado").GetInt32(), m.Estado);
					Assert.Equal(a.GetProperty("ayuda").GetInt32(), m.Ayuda);
					lista.Agregar(m);
				}
				var res = Ints(cu.GetProperty("resaltados"));
				int i = 0;
				foreach (var w in lista.Hijos.Valores().ToList()) { w.Estado = (ushort)(w.Estado & ~4 | res[i++]); }
				ui.Tecla = (ushort)cu.GetProperty("tecla").GetInt32();
				traza.Clear(); cen.Clear();
				int antes = lista.Hijos.Cuenta;
				var p = new Grabador();
				lista.Dibujar(p);
				string donde = $"cuadro {j}";
				var ed = cu.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(cu.GetProperty("centrados").EnumerateArray().Select(v => $"{v[0].GetInt32()} {v[1].GetInt32()}"), cen);
				Assert.Equal(cu.GetProperty("quedan").GetInt32(), lista.Hijos.Cuenta);
				Assert.Equal(cu.GetProperty("rects").EnumerateArray().Select(Ints).SelectMany(v => v), lista.Hijos.Valores().SelectMany(w => new int[] { w.X0, w.Y0, w.X1, w.Y1 }));
				destruidos += antes - lista.Hijos.Cuenta;
				centrados += cen.Count;
				j++;
			}
		}
		Assert.True(destruidos > 10 && centrados > 5, $"sin ejercer: {destruidos} destruidos, {centrados} centrados");
	}
}
