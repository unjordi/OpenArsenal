using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>El cuadro para escribir un mensaje en la partida contra el exe: Widgets/datos/charla.json lo vuelca
/// herramientas/widgets-exe.py charla (FUN_0044e20e con y sin un widget 0x100 previo, y tres cuadros de dibujo).</summary>
public class CharlaTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "charla.json"))).RootElement;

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
		public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
	}

	sealed class Entrada : IEntradaPartida
	{
		public int Estado { get; set; }
		public uint Banderas => 0;
		public ushort OpcionesPartida { get; set; }
		public bool TeclaEditor() => false;
		public void Llamar(uint f, int a = 0) { }
	}

	static string Arbol(Win w)
	{
		var s = $"{w.Nombre()} {w.Id} {w.Estado} {w.Estilo} {w.X0} {w.Y0} {w.X1} {w.Y1}";
		if (w is Panel p) s += " (" + string.Join(", ", p.Hijos.Valores().Select(Arbol)) + ")";
		return s;
	}

	static string Arbol(JsonElement e)
	{
		var a = e.EnumerateArray().ToList();
		var s = string.Join(" ", a.Take(8).Select(v => v.ToString()));
		if (a.Count > 8) s += " (" + string.Join(", ", a[8].EnumerateArray().Select(Arbol)) + ")";
		return s;
	}

	/// <summary>Sin un widget 0x100 abre el cuadro con su texto y su campo, que toma el foco, con el búfer vacío y la tecla borrada, y se
	/// dibuja como en el exe; con uno previo no hace nada.</summary>
	[ConRecursosFact]
	public void ElCuadroDeMensajeEsComoElDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		var r = Ints(Datos.GetProperty("rojos")).Select(v => (uint)v).ToArray();
		var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
		int abiertos = 0, previos = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], RojoClaro = r[0], RojoOscuro = r[1],
				Granate = r[2], Rojo = r[3], Fuentes = fuentes, Animar = false };
			ui.Texto = id => $"T{id}";
			var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
			ui.Raiz = raiz;
			var d = new Entrada { Estado = 0x103 };
			if (c.GetProperty("previo").GetInt32() != 0) { raiz.Agregar(new Panel(ui, 0x100, 10, 10, 40, 40, 0x50, 1, 2, 3, 6)); previos++; } else abiertos++;
			var bufer = new byte[0x28]; bufer[0] = 0x41;
			Charla.Abrir(ui, d, bufer, () => { });
			Assert.Equal(c.GetProperty("arbol").EnumerateArray().Select(Arbol), raiz.Hijos.Valores().Select(Arbol));
			Assert.Equal(c.GetProperty("foco").GetInt32(), ui.Foco?.Id ?? 0);
			Assert.Equal(c.GetProperty("estado").GetInt32() == 0x100, d.Estado == 0x100);
			Assert.Equal(c.GetProperty("bufer").GetInt32(), bufer[0]);
			int j = 0;
			foreach (var q in c.GetProperty("cuadros").EnumerateArray())
			{
				var p = new Grabador();
				raiz.Dibujar(p);
				var ed = q.EnumerateArray().Select(Op).ToList();
				Assert.True(ed.SequenceEqual(p.Ops), $"cuadro {j}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
				j++;
			}
		}
		Assert.True(abiertos > 4 && previos > 2, $"sin ejercer: {abiertos} abiertos, {previos} previos");
	}
}
