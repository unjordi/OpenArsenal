using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Paneles de recursos del HUD contra el exe: Widgets/datos/suministro.json lo vuelca herramientas/widgets-exe.py suministro
/// (FUN_00476140 en una raíz de varios anchos y jugador local, y cuadros de dibujo FUN_00476310 con cantidades, topes, tendencias,
/// intermitencia y animación al azar).</summary>
public class SuministroTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "suministro.json"))).RootElement;

	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
	static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

	sealed class Grabador : IPintor
	{
		public readonly List<string> Ops = new();
		public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add($"h {x0} {y} {x1} {c}");
		public void Vertical(int x, int y0, int y1, uint c) => Ops.Add($"v {x} {y0} {y1} {c}");
		public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r {x0} {y0} {x1} {y1} {c}");
		public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add($"f {x0} {y0} {x1} {y1}");
		public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add($"t {x} {y} {t} {f} {c} {m}");
		public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add($"b {x} {y} {t} {c} {m} {f}");
		public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a}");
		public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
		public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"raton {i} {x} {y} {m}");
	}

	sealed class Tablas : IDatosSuministro
	{
		public byte Local { get; set; }
		public Dictionary<string, uint> Camp = new();
		public Dictionary<string, int> Reg = new();
		public uint Campamento(int c, int d) => Camp[$"{c},{d}"];
		public int Registro(int c, int d) => Reg[$"{c},{d}"];
	}

	/// <summary>El armado marca los paneles que ya tenían esos ids y pone los tres paneles con su id, posición por tercios del ancho, ícono y destinos del exe, leyendo el
	/// campamento que era local; cada cuadro se deslizan y dibujan panel (normal o intermitente bajo 5000), ícono, cantidad con su
	/// color por umbral, tope y barra de tendencia acotada a ±17 iguales al exe.</summary>
	[Fact]
	public void LosPanelesDeRecursosSonComoLosDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		int rearmados = 0, intermitentes = 0, rojos = 0, verdes = 0, blancos = 0, topadas = 0, negativas = 0, k = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Rojo = col[5] };
			ui.AnchoPantalla = (short)c.GetProperty("ancho").GetInt32();
			var traza = new List<int[]>();
			ui.Traza = (id, s) => traza.Add(new[] { (int)id, s });
			var raiz = new Panel(ui, 1, 0, 0, ui.AnchoPantalla, 480, 0x50, 10, 11, 12, 6);
			ui.Raiz = raiz;
			var t = new Tablas { Local = (byte)c.GetProperty("local").GetInt32() };
			SupplyPanel.Armar(ui, t);
			if (c.GetProperty("rearma").GetInt32() != 0) { SupplyPanel.Armar(ui, t); rearmados++; }
			var todos = raiz.Hijos.Valores().Cast<SupplyPanel>().ToList();
			var paneles = todos.Skip(todos.Count - 3).ToList();
			Assert.Equal(Ints(c.GetProperty("viejos")), todos.Take(todos.Count - 3).Select(q => (int)q.Estado).ToArray());
			Assert.Equal(Ints(c.GetProperty("paneles")), paneles.Select(q => (int)q.Id).ToArray());
			foreach (var (e, q) in c.GetProperty("creados").EnumerateArray().Zip(paneles))
			{
				Assert.Equal(e.GetProperty("estado").GetInt32(), q.Estado);
				Assert.Equal(e.GetProperty("estilo").GetInt32(), q.Estilo);
				Assert.Equal(e.GetProperty("fondo").GetInt32(), q.SpriteFondo);
				Assert.Equal(Ints(e.GetProperty("rect")), new int[] { q.X0, q.Y0, q.X1, q.Y1 });
				Assert.Equal(Ints(e.GetProperty("destinos")), new int[] { q.ActivoX, q.ActivoY, q.ReposoX, q.ReposoY, q.VelX, q.VelY });
			}
			foreach (var f in c.GetProperty("cuadros").EnumerateArray())
			{
				t.Camp = f.GetProperty("campamentos").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetUInt32());
				t.Reg = f.GetProperty("registros").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32());
				ui.Intermitencia = f.GetProperty("intermitencia").GetInt32() != 0;
				ui.Animar = f.GetProperty("animar").GetInt32() != 0;
				int orden = f.GetProperty("orden").GetInt32();
				var elegido = paneles[f.GetProperty("cual").GetInt32()];
				if (orden == 0x68) elegido.Activar(); else if (orden == 0x6c) elegido.Desactivar();
				traza.Clear();
				var p = new Grabador();
				foreach (var q in paneles) q.Dibujar(p);
				var esperado = f.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				foreach (var (e, q) in f.GetProperty("despues").EnumerateArray().Zip(paneles))
				{
					Assert.Equal(e.GetProperty("estado").GetInt32(), q.Estado);
					Assert.Equal(Ints(e.GetProperty("rect")), new int[] { q.X0, q.Y0, q.X1, q.Y1 });
				}
				intermitentes += p.Ops.Count(o => o.StartsWith("s 5824 "));
				rojos += p.Ops.Count(o => o.StartsWith("t ") && o.EndsWith($" {col[5]} 5"));
				verdes += p.Ops.Count(o => o.StartsWith("t ") && o.EndsWith($" {col[3]} 5"));
				blancos += p.Ops.Count(o => o.StartsWith("t ") && o.EndsWith($" {col[2]} 5"));
				topadas += p.Ops.Count(o => o.StartsWith("r ") && System.Math.Abs(int.Parse(o.Split(' ')[3]) - int.Parse(o.Split(' ')[1])) == 17);
				negativas += p.Ops.Count(o => o.StartsWith("r ") && o.EndsWith($" {col[5]}"));
			}
			k++;
		}
		Assert.True(rearmados > 10 && intermitentes > 50 && rojos > 100 && verdes > 100 && blancos > 100 && topadas > 100 && negativas > 100,
			$"sin ejercer: {intermitentes} intermitentes, {rojos}/{verdes}/{blancos} colores, {topadas} topadas, {negativas} negativas");
	}
}
