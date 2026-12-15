using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Los paneles laterales de la vista contra el exe: Widgets/datos/laterales.json lo vuelca herramientas/widgets-exe.py laterales
/// (FUN_004764bf, FUN_00476724 y FUN_00476f3b en orden y repetición al azar).</summary>
public class LateralesTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "laterales.json"))).RootElement;

	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	sealed class Datos2 : IDatosLaterales
	{
		public byte Local { get; set; }
		public byte B49;
		public byte[] Ciudad { get; set; }
		public ushort OpcionesPartida { get; set; }
		public int Valor4f04 { get; set; }
		public byte[] AutorOfuscado { get; set; }
		public byte Byte(int c, int d) => d == 0x49 && c == Local ? B49 : (byte)0;
		public string Nombre(int c) => "";
		public string NombreEdificio(int t) => "";
		public char TeclaEdificio(int t) => ' ';
		public void CambiarComandante(int c, int k) { }
		public System.Action<Button> Accion(uint f) => null;
		public System.Action<int> AlCambiar(uint f) => null;
	}

	static string Arbol(Win w)
	{
		var s = $"{w.Nombre()} {w.Id} {w.Estado} {w.Estilo} {w.Ayuda} [{w.X0} {w.Y0} {w.X1} {w.Y1}]";
		if (w is CountBox cb) s += $" v{cb.Valor}";
		if (w is TextBox tb) s += $" t{tb.Cortado}";
		else if (w is InputBox ib) s += $" m{ib.Maximo}";
		if (w is Panel pa) s += " (" + string.Join(", ", pa.Hijos.Valores().Select(Arbol)) + ")";
		return s;
	}

	static string Arbol(JsonElement e)
	{
		var r = Ints(e.GetProperty("rect"));
		var s = $"{e.GetProperty("nombre").GetString()} {e.GetProperty("id").GetInt32()} {e.GetProperty("estado").GetInt32()} {e.GetProperty("estilo").GetInt32()} {e.GetProperty("ayuda").GetInt32()} [{r[0]} {r[1]} {r[2]} {r[3]}]";
		if (e.TryGetProperty("valor", out var v)) s += $" v{v.GetInt32()}";
		if (e.TryGetProperty("texto", out var t)) s += $" t{t.GetString()}";
		if (e.TryGetProperty("maximo", out var m)) s += $" m{m.GetInt32()}";
		if (e.TryGetProperty("hijos", out var h)) s += " (" + string.Join(", ", h.EnumerateArray().Select(Arbol)) + ")";
		return s;
	}

	/// <summary>Cada panel lateral se arma una sola vez (la segunda llamada no hace nada) con las mismas clases, ids, estados, estilos,
	/// ayudas y posiciones que el exe, con la casilla de rangos según las opciones.</summary>
	[ConRecursosFact]
	public void LosPanelesLateralesSonComoLosDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		var sprites = Ints(Datos.GetProperty("sprites")).Select(v => (ushort)v).ToArray();
		int repetidas = 0, editores = 0, pinceles = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], RojoClaro = 0x666, RojoOscuro = 0x777, Granate = 0x888, Rojo = 0x999 };
			ui.Texto = id => $"T{id}";
			ui.Fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			var g = c.GetProperty("datos");
			var ciudad = new byte[0x20];
			Ints(g.GetProperty("ciudad")).Select(v => (byte)v).ToArray().CopyTo(ciudad, 0);
			var d = new Datos2
			{
				Local = (byte)g.GetProperty("local").GetInt32(), B49 = (byte)g.GetProperty("campamento49").GetInt32(), Ciudad = ciudad,
				OpcionesPartida = (ushort)g.GetProperty("o835a").GetInt32(), Valor4f04 = g.GetProperty("v4f04").GetInt32(),
				AutorOfuscado = Ints(g.GetProperty("autor")).Select(v => (byte)v).Concat(new byte[0x20]).Take(0x20).ToArray(),
			};
			var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
			ui.Raiz = raiz;
			var vista = new Panel(ui, 0x1d, 0, 0, 640, 455, 0, 10, 11, 12, 6);
			raiz.Agregar(vista);
			var hechas = new HashSet<int>();
			foreach (var f in Ints(g.GetProperty("llamadas")))
			{
				if (!hechas.Add(f)) repetidas++;
				if (f == 0x4764bf) PanelesLaterales.Observador(ui, vista, d);
				else if (f == 0x476724) PanelesLaterales.Rangos(ui, vista, d);
				else { PanelesLaterales.Editor(ui, vista, d, sprites); editores++; }
			}
			if (g.TryGetProperty("pincel", out var pincel))   // FUN_00475003: el byte de DAT_004c4f04 y el contador 0xff (si el panel del editor está armado)
			{
				var ps = Ints(pincel);
				Assert.Equal(g.GetProperty("d4f04").GetInt32(), PanelesLaterales.Pincel(ui, ps[0], ps[1] == 0));
				pinceles++;
			}

			var esperado = c.GetProperty("vista").EnumerateArray().Select(Arbol).ToList(); var real = vista.Hijos.Valores().Select(Arbol).ToList();
			for (int i = 0; i < System.Math.Max(esperado.Count, real.Count); i++)
			{
				string e = i < esperado.Count ? esperado[i] : "", r = i < real.Count ? real[i] : "";
				int j = 0; while (j < e.Length && j < r.Length && e[j] == r[j]) j++;
				Assert.True(e == r, $"panel {i}:\n exe …{e.Substring(System.Math.Max(0, j - 80), System.Math.Min(240, e.Length - System.Math.Max(0, j - 80)))}\n rem …{r.Substring(System.Math.Max(0, j - 80), System.Math.Min(240, r.Length - System.Math.Max(0, j - 80)))}");
			}
		}
		Assert.True(pinceles > 5, $"sin ejercer: {pinceles} casos de FUN_00475003");
		Assert.True(repetidas > 5 && editores > 5, $"sin ejercer: {repetidas} repetidas, {editores} editores");
	}
}
