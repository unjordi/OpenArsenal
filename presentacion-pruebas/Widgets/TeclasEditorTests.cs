using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>El teclado del editor (FUN_0047a06d) contra el exe: Widgets/datos/teclado-editor.json lo vuelca herramientas/widgets-exe.py teclado-editor (2500 casos al azar de
/// modo, tecla, modificadoras, pincel y objeto elegido, con lo que llama cada tecla anotado).</summary>
public class TeclasEditorTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "teclado-editor.json"))).RootElement;

	sealed class Objeto : IObjetoDelEditor
	{
		readonly Entrada e;
		public Objeto(Entrada e) => this.e = e;
		public bool Valido() => e.valido != 0;
		public int Tipo() => e.tipo;
		public int Dueno => e.dueno;
		public void Vslot2c0(int local) => e.Llamadas.Add("o2c0 " + (local & 0xff));
		public void Vslot188(int arg) => e.Llamadas.Add("o188 " + (arg & 0xff));
	}

	sealed record Entrada(int opciones, int tecla, int banderas, int pincel, int local, int hay, int valido, int tipo, int dueno)
	{
		public readonly List<string> Llamadas = new();
	}

	sealed class Teclas : IEditorTeclas
	{
		readonly Entrada e;
		public Teclas(Entrada e) { this.e = e; Pincel = (byte)e.pincel; Elegido = e.hay != 0 ? new Objeto(e) : null; }
		public byte Opciones => (byte)e.opciones;
		public int Tecla => e.tecla;
		public byte Banderas => (byte)e.banderas;
		public byte Pincel { get; set; }
		public IObjetoDelEditor Elegido { get; }
		public int Local => e.local;
		public void Llamar(uint f, params int[] a) => e.Llamadas.Add($"{f & 0xfffff} " + string.Join(" ", a.Select(x => x & 0xff)));
	}

	/// <summary>Cada tecla llama lo mismo que en el exe y con los mismos argumentos, devuelve lo mismo y deja el mismo pincel; con el modo editor apagado o ocupado no hace nada.</summary>
	[Fact]
	public void ElTecladoDelEditorEsComoElDelExe()
	{
		int tomadas = 0, rechazadas = 0, objeto = 0;
		var vistas = new HashSet<string>();
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var j = c.GetProperty("entrada");
			int G(string n) => j.GetProperty(n).GetInt32();
			var e = new Entrada(G("opciones"), G("tecla"), G("banderas"), G("pincel"), G("local"), G("hay"), G("valido"), G("tipo"), G("dueno"));
			var d = new Teclas(e);
			bool r = TeclasEditor.Tecla(d);
			var esperado = c.GetProperty("llamadas").EnumerateArray().Select(l =>
				l[0].ValueKind == JsonValueKind.String ? l[0].GetString() + " " + l[1].GetInt32() : $"{l[0].GetInt32() & 0xfffff:D0} " + string.Join(" ", l.EnumerateArray().Skip(1).Select(v => v.GetInt32()))).ToList();
			var real = e.Llamadas.Select(s => s.TrimEnd()).ToList();
			esperado = esperado.Select(s => s.TrimEnd()).ToList();
			Assert.True(esperado.SequenceEqual(real, System.StringComparer.OrdinalIgnoreCase), $"tecla {e.tecla:x} opciones {e.opciones:x}: exe [{string.Join(" | ", esperado)}] · remake [{string.Join(" | ", real)}]");
			Assert.Equal(c.GetProperty("ret").GetInt32() != 0, r);
			Assert.Equal(c.GetProperty("pincel").GetInt32(), d.Pincel);
			if (r) { tomadas++; foreach (var l in real) vistas.Add(l.Split(' ')[0]); } else rechazadas++;
			if (real.Any(l => l.StartsWith("o"))) objeto++;
		}

		Assert.True(tomadas > 150 && rechazadas > 150 && objeto > 5 && vistas.Count >= 8, $"sin ejercer: {tomadas} tomadas, {rechazadas} rechazadas, {objeto} con objeto, {vistas.Count} llamadas distintas");
	}
}
