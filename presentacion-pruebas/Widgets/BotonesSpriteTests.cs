using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>ToggleButton (FUN_00456186) y SprButton (vtable 0x496968) contra el exe: Widgets/datos/sprites.json lo vuelca
/// herramientas/widgets-exe.py sprites con los colores globales sembrados con valores distintos.</summary>
public class BotonesSpriteTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "sprites.json"))).RootElement;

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

	/// <summary>El botón de producción y el de sprite nacen con el rectángulo, estado y ayuda del exe y dibujan lo mismo en cada estado
	/// (sombra o fondo corrido, ícono, nombre con contorno y su color, doble marco bajo el ratón, fondo repuesto si está oculto).</summary>
	[Fact]
	public void LosBotonesDeSpriteSonComoLosDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Texto = id => $"#{id}" };
		int toggles = 0, sprs = 0, hundidos = 0, marcos = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var a = Ints(c.GetProperty("args"));
			Button b;
			if (c.GetProperty("tipo").GetString() == "toggle")
			{
				b = new ToggleButton(ui, (short)a[0], (short)a[1], (ushort)a[2], (ushort)a[3], null, a[4] != 0, a[5] != 0, (ushort)a[6]);
				toggles++;
			}
			else
			{
				b = new SprButton(ui, 3, (short)a[0], (short)a[1], (short)a[2], (short)a[3], null, (ushort)a[4], (ushort)a[5], (ushort)a[6],
					(byte)a[7], 0, a[8] != 0, 1, 2, 3, 4, 5, 6);
				sprs++;
			}
			var ct = c.GetProperty("ctor");
			Assert.Equal(ct.GetProperty("estado").GetInt32(), (int)b.Estado);
			Assert.Equal(Ints(ct.GetProperty("rect")), new int[] { b.X0, b.Y0, b.X1, b.Y1 });
			Assert.Equal(c.GetProperty("ayuda").GetInt32(), (int)b.Ayuda);
			b.Estado = (ushort)c.GetProperty("estado").GetInt32();
			var g = new Grabador();
			b.Dibujar(g);
			Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(Op), g.Ops);
			if ((b.Estado & 0x20) != 0) hundidos++;
			if (b is ToggleButton && (b.Estado & 4) != 0) marcos++;
		}
		Assert.True(toggles == 40 && sprs == 40 && hundidos > 15 && marcos > 5, $"sin ejercer: {toggles} toggles, {sprs} spr, {hundidos} hundidos, {marcos} con marco");
	}
}
