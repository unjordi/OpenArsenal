using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>La celda de colocación del editor contra el exe: Widgets/datos/celda-brocha.json lo vuelca herramientas/widgets-exe.py celda-brocha.</summary>
public class CeldaBrochaTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "celda-brocha.json"))).RootElement;
	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	sealed class D : IColocacionEditor
	{
		public Raton Raton { get; } = new();
		public (short, short, short, short) V; public (short X0, short Y0, short X1, short Y1) Vista => V;
		public (short, short) C; public bool Puede; public byte Tipo;
		public readonly List<string> Anotado = new();
		public void CrearHuella() => Anotado.Add("huella");
		public (short X, short Y) CeldaRaton() { Anotado.Add("celda"); return C; }
		public bool PuedeColocar(short x, short y) { Anotado.Add($"puede,{(ushort)x},{(ushort)y}"); return Puede; }
		public byte TipoPrototipo => Tipo;
	}

	/// <summary>Con el ratón fuera de la vista no pasa nada; dentro crea la huella, toma la celda y solo devuelve el tipo si se puede colocar y está el
	/// botón 8; las celdas de salida solo cambian dentro de la vista.</summary>
	[Fact]
	public void LaCeldaDeColocacionEsComoLaDelExe()
	{
		int fuera = 0, tipos = 0, negadas = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var r = Ints(c.GetProperty("rect")); var m = Ints(c.GetProperty("raton")); var ce = Ints(c.GetProperty("celda"));
			var d = new D { V = ((short)r[0], (short)r[1], (short)r[2], (short)r[3]), C = ((short)ce[0], (short)ce[1]), Puede = c.GetProperty("puede").GetInt32() != 0, Tipo = (byte)c.GetProperty("tipo").GetInt32() };
			d.Raton.X = (short)m[0]; d.Raton.Y = (short)m[1]; d.Raton.Palabra = (ushort)c.GetProperty("botones").GetInt32();
			short x = 0x5555, y = 0x5555;
			var ret = ColocacionEditor.Celda(d, ref x, ref y);
			Assert.Equal(c.GetProperty("ret").GetInt32(), ret);
			Assert.Equal(Ints(c.GetProperty("salida")), new int[] { x, y });
			Assert.Equal(c.GetProperty("anotado").EnumerateArray().Select(a => string.Join(",", a.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt32().ToString()))).ToList(), d.Anotado);
			if (d.Anotado.Count == 0) fuera++; else if (ret != 0xff) tipos++; else negadas++;
		}
		Assert.True(fuera > 10 && tipos > 10 && negadas > 10, $"sin ejercer: {fuera}/{tipos}/{negadas}");
	}
}
