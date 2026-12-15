using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>La ventana de opciones del editor que abre FUN_00476a94 contra el exe: Widgets/datos/ventana-editor.json lo vuelca herramientas/widgets-exe.py ventana-editor.</summary>
public class VentanaEditorTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "ventana-editor.json"))).RootElement;
	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	sealed class Valores : IDatosOpcionesEditor
	{
		readonly PantallaGeneradorTests.Opciones o;
		readonly JsonElement g;
		public Valores(PantallaGeneradorTests.Opciones o, JsonElement g) { this.o = o; this.g = g; }
		public byte Valor11d => (byte)g.GetProperty("c11d").GetInt32();
		public byte ProbSiembra(int i) => (byte)g.GetProperty("p" + i).GetInt32();
		public byte Densidad(int i) => (byte)g.GetProperty("r" + i).GetInt32();
		public bool Bit6 => g.GetProperty("bit6").GetInt32() != 0;
		public System.Action<Button> Accion(uint f) => o.Accion(f);
		public System.Action<int> AlCambiar(uint f) => o.AlCambiar(f);
	}

	static string Describir(JsonElement e)
	{
		var r = Ints(e.GetProperty("rect")); var k = Ints(e.GetProperty("colores"));
		string s = $"{e.GetProperty("clase").GetString()} {e.GetProperty("id").GetInt32()} e{e.GetProperty("estado").GetInt32()} s{e.GetProperty("estilo").GetInt32()} a{e.GetProperty("ayuda").GetInt32()} [{r[0]} {r[1]} {r[2]} {r[3]}] c{k[0]}/{k[1]}/{k[2]}/{k[3]}/{k[4]}/{k[5]}/{k[6]}";
		if (e.TryGetProperty("contador", out var c)) { var v = Ints(c); s += $" n{v[0]},{v[1]},{v[2]},{v[3]},{v[4]},{v[5]},{v[6]}"; }
		else if (e.TryGetProperty("boton", out var b)) { var v = Ints(b); s += $" b{v[0]},{v[1]},{v[2]}"; }
		return s;
	}

	/// <summary>La ventana se crea solo si no había una 0xe8, con el botón X, los ocho contadores (valor, paso, límites, rótulo y función), la casilla y los tres botones, en el
	/// orden, con los rectángulos, colores y estados del exe; una segunda llamada no agrega nada.</summary>
	[ConRecursosFact]
	public void LaVentanaDeOpcionesDelEditorEsComoLaDelExe()
	{
		int k = 0, nuevas = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = PantallaGeneradorTests.NuevaInterfaz();
			var raiz = (Panel)ui.Raiz;
			if (c.GetProperty("previa").GetInt32() != 0)
				raiz.Agregar(new Panel(ui, 0xe8, 1, 1, 30, 30, 0x50, 4, 5, 6, 6));
			var o = new PantallaGeneradorTests.Opciones();
			var d = new Valores(o, c.GetProperty("globales"));
			PantallaGenerador.AbrirVentanaOpciones(ui, d);
			Assert.Equal(c.GetProperty("raiz_hijos1").GetInt32(), raiz.Hijos.Valores().Count());
			PantallaGenerador.AbrirVentanaOpciones(ui, d);
			Assert.Equal(c.GetProperty("raiz_hijos").GetInt32(), raiz.Hijos.Valores().Count());
			var v = (Panel)ui.BuscarId(0xe8);
			Assert.Equal(Describir(c.GetProperty("ventana")), PantallaGeneradorTests.Describir(v, o));
			var hijos = v.Hijos.Valores().ToList();
			var esperado = c.GetProperty("arbol").EnumerateArray().Select(Describir).ToList();
			Assert.Equal(esperado.Count, hijos.Count);
			for (int i = 0; i < esperado.Count; i++)
				Assert.True(esperado[i] == PantallaGeneradorTests.Describir(hijos[i], o), $"caso {k} hijo {i}:\n exe {esperado[i]}\n rem {PantallaGeneradorTests.Describir(hijos[i], o)}");
			if (c.GetProperty("previa").GetInt32() == 0) nuevas++;
			k++;
		}

		Assert.True(nuevas >= 6, $"sin ejercer: {nuevas} ventanas nuevas");
	}
}
