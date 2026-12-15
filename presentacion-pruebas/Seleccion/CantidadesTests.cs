using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador;

/// <summary>Panel de cantidades contra el exe: Seleccion/datos/cantidades.json lo vuelca herramientas/seleccion-exe.py cantidades
/// (FUN_00457d66 con sus nueve FUN_00457de1 en un panel raíz; banderas 0x20 y 4 de cada botón al azar por cuadro).</summary>
public class CantidadesTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Seleccion", "datos", "cantidades.json"))).RootElement;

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

	/// <summary>El panel de cantidades se arma en su lugar con sus nueve botones (el de la cantidad elegida hundido), y cada cuadro dibuja
	/// su sombra, su fondo y cada botón granate o blanco según esté hundido, con su número y, si está marcado, el doble marco blanco;
	/// creación, dibujo y vslots iguales al exe.</summary>
	[Fact]
	public void ElPanelDeCantidadesEsComoElDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		int hundidos = 0, marcados = 0, k = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Granate = col[5] };
			var traza = new List<string>();
			ui.Traza = (id, s) => traza.Add($"{id}:{s}");
			var raiz = new Panel(ui, 1, 0, 400, 640, 80, 0x50, 10, 11, 12, 6);
			var q = new QtyPanel(ui, (short)c.GetProperty("x").GetInt32(), (short)c.GetProperty("y").GetInt32());
			raiz.Agregar(q);
			int elegida = c.GetProperty("elegida").GetInt32();
			for (byte i = 0; i < 9; i++)
				q.Agregar(new QtyButton(ui, i, elegida == i + 1, null));
			var botones = q.Hijos.Valores().Cast<QtyButton>().ToList();
			var pe = c.GetProperty("panel");
			Assert.True(pe.GetProperty("estado").GetInt32() == q.Estado && pe.GetProperty("id").GetInt32() == q.Id
				&& Ints(pe.GetProperty("rect")).SequenceEqual(new int[] { q.X0, q.Y0, q.X1, q.Y1 }), $"caso {k}: panel");
			foreach (var (e, b) in c.GetProperty("botones").EnumerateArray().Zip(botones))
				Assert.True(Ints(e.GetProperty("rect")).SequenceEqual(new int[] { b.X0, b.Y0, b.X1, b.Y1 }) && e.GetProperty("estado").GetInt32() == b.Estado
					&& e.GetProperty("id").GetInt32() == b.Id && e.GetProperty("texto").GetInt32() == b.Texto && e.GetProperty("estilo").GetInt32() == b.Estilo,
					$"caso {k}: botón");
			foreach (var f in c.GetProperty("cuadros").EnumerateArray())
			{
				foreach (var (e, b) in f.GetProperty("estados").EnumerateArray().Zip(botones)) b.Estado = (ushort)e.GetInt32();
				traza.Clear();
				var p = new Grabador();
				q.Dibujar(p);
				var esperado = f.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(f.GetProperty("traza").EnumerateArray().Select(Ints).Select(a => $"{a[0]}:{a[1]}"), traza);
				hundidos += botones.Count(b => (b.Estado & 0x20) != 0);
				marcados += botones.Count(b => (b.Estado & 4) != 0);
			}
			k++;
		}
		Assert.True(k > 0 && hundidos > 200 && marcados > 200, $"sin ejercer: {k} casos, {hundidos} hundidos, {marcados} marcados");
	}
}
