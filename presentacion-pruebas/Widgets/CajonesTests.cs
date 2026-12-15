using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Carpetas y cajones del HUD contra el exe: Widgets/datos/cajones.json lo vuelca herramientas/widgets-exe.py cajones
/// (FUN_00478773 y su cajón, índices, botones, interruptores y radios como los arma FUN_00477879, y cuadros de uso).</summary>
public class CajonesTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "cajones.json"))).RootElement;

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

	/// <summary>La carpeta del HUD arma su cajón, índices, botones, interruptores y radios como el exe; resaltar un índice abre el cajón
	/// con los botones de su id, el cajón dibuja solo esos y encima la pestaña de la carpeta, tocar devuelve el botón bajo el ratón, y
	/// los radios levantan a sus vecinos al elegirse; vslots, dibujo, acciones, estados y posiciones iguales cuadro a cuadro.</summary>
	[Fact]
	public void LasCarpetasYSusCajonesSonComoLosDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		int abiertos = 0, tocados = 0, elegidos = 0, k = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Granate = 0x888, Crema = 0xddd, Animar = false };
			ui.Texto = id => $"T{id}";
			var acciones = new List<int>();
			Action<Button> accion = b => acciones.Add(b.Id);
			var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
			ui.Raiz = raiz;
			var ew = c.GetProperty("widgets").EnumerateArray().ToList();
			var f = new Folder(ui, 0xac, 0x5a, 0x7e, 0x17c);
			raiz.Agregar(f);
			var todos = new List<Win> { f, f.Cajon };
			var indices = new List<Win>(); var botones = new List<Win>(); var toggles = new List<Win>();
			ushort[][] defs = { new ushort[] { 0xae, 0x34, 0x253 }, new ushort[] { 0xad, 0x42, 0x252 } };
			for (int idx = 0; idx < 2; idx++)
			{
				var q = new FolderIndex(ui, defs[idx][0], (short)defs[idx][1], defs[idx][2]); f.Agregar(q); indices.Add(q);
				for (int j = 0; j < 3; j++) { var b = new DrawerButton(ui, defs[idx][0], (short)(0xf + 0xe * j), accion, (ushort)(0x17f + j + 3 * idx)); f.AgregarAlCajon(b); botones.Add(b); }
			}
			var q2 = new FolderIndex(ui, 0xc2, 0x26, 0x407); f.Agregar(q2); indices.Add(q2);
			for (int j = 0; j < 2; j++)
			{
				bool hundido = (ew[2 + 3 + 6 + j].GetProperty("estado").GetInt32() & 0x20) != 0;
				var t = new DrawerToggle(ui, 0xc2, (short)(0xf + 0xe * j), (ushort)(0x408 + j), accion, hundido); f.AgregarAlCajon(t); toggles.Add(t);
			}
			for (int j = 0; j < 3; j++) { var t = new DrawerRadio(ui, 0xc2, (short)(0x2b + 0xe * j), (ushort)(0x3f5 + j), accion, j == 0); f.AgregarAlCajon(t); toggles.Add(t); }
			todos.AddRange(indices); todos.AddRange(botones); todos.AddRange(toggles);
			Assert.Equal(ew.Count, todos.Count);
			for (int i = 0; i < todos.Count; i++)
			{
				var e = ew[i]; var w = todos[i];
				Assert.True(e.GetProperty("clase").GetString() == w.GetType().Name, $"caso {k} widget {i}: clase");
				Assert.True(e.GetProperty("id").GetInt32() == w.Id && e.GetProperty("estado").GetInt32() == w.Estado && e.GetProperty("estilo").GetInt32() == w.Estilo
					&& e.GetProperty("fuente").GetInt32() == w.Fuente, $"caso {k} widget {i}: id/estado/estilo/fuente");
				Assert.True(Ints(e.GetProperty("rect")).SequenceEqual(new int[] { w.X0, w.Y0, w.X1, w.Y1 }), $"caso {k} widget {i}: rect");
				Assert.True(Ints(e.GetProperty("colores")).Select(v => (uint)v).SequenceEqual(new[] { w.ColorFondo, w.ColorBordeAlt, w.ColorBorde, w.ColorFondoAlt, w.ColorTexto, w.ColorTextoAlt }), $"caso {k} widget {i}: colores");
				if (w is Button b) Assert.Equal(e.GetProperty("w40").GetInt32(), b.Texto);
				if (w is Button b2) Assert.Equal(e.GetProperty("w42").GetInt32(), b2.Sprite);
				if (w is FolderIndex fi) Assert.Equal(e.GetProperty("w40").GetInt32(), fi.Texto);
			}
			var traza = new List<string>();
			ui.Traza = (id, s) => traza.Add($"{id}:{s}");
			int j2 = 0;
			foreach (var cu in c.GetProperty("cuadros").EnumerateArray())
			{
				traza.Clear(); acciones.Clear();
				ui.Animar = cu.GetProperty("animar").GetInt32() != 0;
				string op = cu.GetProperty("op").GetString()!;
				var arg = cu.GetProperty("arg");
				switch (op)
				{
					case "resaltar": indices[arg.GetInt32()].Resaltar(); break;
					case "apagar": indices[arg.GetInt32()].Apagar(); break;
					case "abrir": f.Activar(); break;
					case "cerrar": f.Desactivar(); break;
					case "folderApagar": f.Apagar(); break;
					case "resaltarFolder": f.Resaltar(); break;
					case "resaltarCajon": f.Cajon.Resaltar(); break;
					case "cajonApagar": f.Cajon.Apagar(); break;
					case "cerrarCajon": f.CerrarCajon(); break;
					case "reposo": f.Cajon.AlLlegarReposo(); break;
					case "elegir": toggles[arg.GetInt32()].Elegir(); break;
					case "soltar": toggles[arg.GetInt32()].Soltar(); break;
					case "accion": toggles[arg.GetInt32()].Accion(); break;
					case "estados":
					{
						var es = Ints(arg); var bt = botones.Concat(toggles).ToList();
						for (int i = 0; i < bt.Count; i++) bt[i].Estado = (ushort)(bt[i].Estado & ~0x26 | es[i]);
						break;
					}
					case "tocar":
					{
						var a = Ints(arg);
						ui.Raton.X = (short)a[0]; ui.Raton.Y = (short)a[1];
						var r = f.Cajon.Tocar();
						Assert.Equal(a[3], r == null ? -1 : todos.IndexOf(r));
						if (r != null && r != f.Cajon) tocados++;
						break;
					}
				}
				var p = new Grabador();
				f.Dibujar(p);
				string donde = $"caso {k} cuadro {j2} ({op})";
				var ed = cu.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(Ints(cu.GetProperty("acciones")), acciones.ToArray());
				var fotos = cu.GetProperty("fotos").EnumerateArray().Select(Ints).ToList();
				for (int i = 0; i < todos.Count; i++)
					Assert.True(fotos[i].SequenceEqual(new int[] { todos[i].Id, todos[i].Estado, todos[i].X0, todos[i].Y0, todos[i].X1, todos[i].Y1 }), $"{donde}: widget {i} exe [{string.Join(",", fotos[i])}]");
				if (f.Cajon.Id != 0x82) abiertos++;
				if (op == "elegir" && toggles[arg.GetInt32()] is DrawerRadio) elegidos++;
				j2++;
			}
			k++;
		}
		Assert.True(abiertos > 50 && tocados > 3 && elegidos > 10, $"sin ejercer: {abiertos} cuadros con el cajón abierto, {tocados} toques a un botón, {elegidos} radios elegidos");
	}
}
