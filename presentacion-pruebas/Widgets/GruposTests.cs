using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Pestañas de los grupos de control contra el exe: Widgets/datos/grupos.json lo vuelca herramientas/widgets-exe.py grupos
/// (FUN_00422450 con sus botones de elegir y de formar/disolver; miembros, selección, grupo elegido y dominios al azar por cuadro).</summary>
public class GruposTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "grupos.json"))).RootElement;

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

	sealed class Grupos : IGruposControl
	{
		public int[] M = new int[10];
		public int[] Sin = new int[3];
		public byte Propio;
		public int Seleccionadas { get; set; }
		public byte Elegido { get; set; }
		public readonly List<string> Acciones = new();
		public int Miembros(byte g) => M[g];
		public bool ConDominio(byte g, int d) => g == Propio && Sin[d] == 0;
		public void Formar(byte g) => Acciones.Add($"formar {g}");
		public void Disolver(byte g) => Acciones.Add($"disolver {g}");
		public void Elegir(byte g) => Acciones.Add($"elegir {g}");
	}

	/// <summary>La pestaña de un grupo se crea con su posición, pestaña, ayuda y dos botones como en el exe; cada cuadro se desliza, dibuja
	/// su pestaña marcada si es el grupo elegido con las marcas de los dominios que tiene, y abierta su fondo y sus botones, que se
	/// muestran u ocultan según el grupo, cambian de texto y, al pulsarse, forman, disuelven o eligen el grupo; vslots, dibujo y
	/// estados iguales cuadro a cuadro.</summary>
	[Fact]
	public void LasPestanasDeLosGruposSonComoLasDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		int abiertos = 0, ocultos = 0, marcas = 0, elegidos = 0, k = 0;
		var acciones = new Dictionary<string, int>();
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Granate = 0x888, Crema = 0xddd };
			ui.Texto = id => $"T{id}";
			var traza = new List<string>();
			ui.Traza = (id, s) => traza.Add($"{id}:{s}");
			var raiz = new Panel(ui, 1, 0, 400, 640, 80, 0x50, 10, 11, 12, 6);
			byte n = (byte)c.GetProperty("grupo").GetInt32();
			var gr = new Grupos { Propio = n };
			var g = new GroupPanel(ui, gr, n);
			raiz.Agregar(g);
			var botones = g.Hijos.Valores().Cast<BotonDeGrupo>().ToList();
			var cr = c.GetProperty("creado");
			Assert.Equal(cr.GetProperty("estado").GetInt32(), g.Estado);
			Assert.Equal(Ints(cr.GetProperty("rect")), new int[] { g.X0, g.Y0, g.X1, g.Y1 });
			Assert.Equal(cr.GetProperty("ayuda").GetInt32(), g.Ayuda);
			Assert.Equal(cr.GetProperty("pestana").GetInt32(), g.PestanaSprite);
			foreach (var (e, b) in c.GetProperty("botones").EnumerateArray().Zip(botones))
			{
				Assert.Equal(Ints(e.GetProperty("rect")), new int[] { b.X0, b.Y0, b.X1, b.Y1 });
				Assert.True(e.GetProperty("estado").GetInt32() == b.Estado && e.GetProperty("id").GetInt32() == b.Id && e.GetProperty("texto").GetInt32() == b.Texto
					&& e.GetProperty("estilo").GetInt32() == b.Estilo && e.GetProperty("grupo").GetInt32() == b.Grupo, $"caso {k}: botón");
			}
			foreach (var f in c.GetProperty("cuadros").EnumerateArray())
			{
				gr.M = Ints(f.GetProperty("miembros"));
				gr.Seleccionadas = f.GetProperty("seleccionadas").GetInt32();
				gr.Elegido = (byte)f.GetProperty("elegido").GetInt32();
				gr.Sin = Ints(f.GetProperty("sin"));
				foreach (var (e, b) in f.GetProperty("estados").EnumerateArray().Zip(botones)) b.Estado = (ushort)e.GetInt32();
				ui.Animar = f.GetProperty("animar").GetInt32() != 0;
				int orden = f.GetProperty("orden").GetInt32();
				if (orden == 0x68) g.Activar(); else if (orden == 0x6c) g.Desactivar();
				gr.Acciones.Clear();
				int pulsa = f.GetProperty("pulsa").GetInt32();
				if (pulsa >= 0) botones[pulsa].Accion(); else if (pulsa == -2) g.Accion();
				Assert.Equal(f.GetProperty("acciones").EnumerateArray().Select(a => $"{a[0].GetString()} {a[1].GetInt32()}"), gr.Acciones);
				foreach (var a in gr.Acciones) { var t = a.Split(' ')[0]; acciones[t] = acciones.GetValueOrDefault(t) + 1; }
				traza.Clear();
				var p = new Grabador();
				g.Dibujar(p);
				var esperado = f.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				var todos = new List<Win> { g }; todos.AddRange(botones);
				foreach (var (e, w) in f.GetProperty("despues").EnumerateArray().Zip(todos))
				{
					Assert.Equal(e.GetProperty("estado").GetInt32(), w.Estado);
					Assert.Equal(Ints(e.GetProperty("rect")), new int[] { w.X0, w.Y0, w.X1, w.Y1 });
				}
				Assert.Equal(Ints(f.GetProperty("textos")), botones.Select(b => (int)b.Texto).ToArray());
				if (!g.PuedeActivarseSinTraza) abiertos++;
				ocultos += botones.Count(b => (b.Estado & 0x10) != 0);
				marcas += p.Ops.Count(o => o.StartsWith("s 15"));
				if (gr.Elegido == n) elegidos++;
			}
			k++;
		}
		Assert.True(abiertos > 100 && ocultos > 100 && marcas > 100 && elegidos > 100 && acciones.Count == 3 && acciones.Values.All(v => v > 50),
			$"sin ejercer: {abiertos} abiertos, {ocultos} ocultos, {marcas} marcas, {elegidos} elegidos, {string.Join(",", acciones)}");
	}
}
