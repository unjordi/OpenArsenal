using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Límites y posición del ratón contra el exe: Widgets/datos/raton.json lo vuelca herramientas/widgets-exe.py raton (FUN_00446a02
/// Dentro, FUN_00446a3b Limitar, FUN_00446a68 SinLimites) con posiciones y rectángulos al azar, también por encima de 0x7fff.</summary>
public class RatonTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "raton.json"))).RootElement;

	[Fact]
	public void LaPruebaDePosicionYLosLimitesSonLosDelExe()
	{
		int dentro = 0, fuera = 0, sin = 0;
		foreach (var c in Datos.EnumerateArray())
		{
			var r = new Raton { X = (short)c.GetProperty("x").GetInt32(), Y = (short)c.GetProperty("y").GetInt32() };
			var q = c.GetProperty("rect").EnumerateArray().Select(v => (short)v.GetInt32()).ToArray();
			bool d = r.Dentro(q[0], q[1], q[2], q[3]);
			Assert.Equal(c.GetProperty("dentro").GetInt32() != 0, d);
			if (d) dentro++; else fuera++;
			var l = c.GetProperty("lim").EnumerateArray().Select(v => (ushort)v.GetInt32()).ToArray();
			if (c.GetProperty("sin").GetInt32() != 0) { r.SinLimites(); sin++; } else r.Limitar(l[0], l[1], l[2], l[3]);
			Assert.Equal(c.GetProperty("limites").EnumerateArray().Select(v => v.GetInt32()), new int[] { r.MinX, r.MinY, r.MaxX, r.MaxY });
		}
		Assert.True(dentro > 100 && fuera > 100 && sin > 100, $"dentro {dentro} · fuera {fuera} · sin límites {sin}");
	}
}
