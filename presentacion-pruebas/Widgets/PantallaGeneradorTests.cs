using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>El panel principal del generador de mapas contra el exe: Widgets/datos/panel-generador.json lo vuelca herramientas/widgets-exe.py
/// panel-generador (FUN_0043b242 con las opciones al azar; las casillas FUN_0043ab52 y FUN_0043b1bf).</summary>
public class PantallaGeneradorTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "panel-generador.json"))).RootElement;
	static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

	internal sealed class Terreno : IDatosVistaTerreno
	{
		public int Ancho => 0; public int Alto => 0; public int Altura(int c, int f) => 0; public int Divisor => 1; public int CentroX => 0; public int CentroY => 0;
		public int Campamentos => 0; public (int X, int Y) PuntoDe(int c) => (0, 0); public string NombreDe(int c) => ""; public bool Gira => false;
		public int Region { get; set; } public short Seno(int i) => 0;
	}

	internal sealed class Opciones : IDatosGenerador
	{
		public byte Casilla290 { get; set; } public byte Casilla291 { get; set; }
		public byte Modo { get; set; } public byte Valor11d { get; set; } public byte Valor4bbe70 { get; set; }
		public int AnchoMapa { get; set; } public int AltoMapa { get; set; } public int D110 { get; set; }
		public readonly List<object[]> Pasos = new();
		public void Paso(uint f, params object[] a) => Pasos.Add(new object[] { f }.Concat(a).ToArray());
		public int E4 { get; set; } public int E8 { get; set; } public ushort Ee { get; set; }
		public byte D1 { get; set; } public byte D4 { get; set; } public byte B68 { get; set; } public byte D3 { get; set; } public int E0 { get; set; }
		public int Azar; public readonly List<uint> Llamadas = new();
		public void OpcionesAlAzar() { Azar++; Pasos.Add(new object[] { 0x43ac63u }); }
		public IDatosVistaTerreno Terreno { get; } = new Terreno();
		public void RegionInicial(int r) => ((Terreno)Terreno).Region = r;
		public readonly Dictionary<object, uint> Funciones = new();
		public System.Action<Button> Accion(uint f) { System.Action<Button> a = _ => Llamadas.Add(f); Funciones[a] = f; return a; }
		public System.Action<int> AlCambiar(uint f) { System.Action<int> a = _ => Llamadas.Add(f); Funciones[a] = f; return a; }
	}

	internal static string Describir(Win w, Opciones o)
	{
		string s = $"{w.Nombre()} {w.Id} e{w.Estado} s{w.Estilo} a{w.Ayuda} [{w.X0} {w.Y0} {w.X1} {w.Y1}] c{w.Fuente}/{w.ColorFondo}/{w.ColorBordeAlt}/{w.ColorBorde}/{w.ColorFondoAlt}/{w.ColorTexto}/{w.ColorTextoAlt}";
		if (w is CountBox c) s += $" n{c.Valor},{c.Paso},{c.Minimo},{c.Maximo},{c.Rotulo},{c.BaseTextos},{o.Funciones[c.AlCambiar]}";
		else if (w is Button b) s += $" b{b.Texto},{b.Sprite},{o.Funciones[b.AlPulsar]}";
		return s;
	}

	static string Describir(JsonElement e)
	{
		var r = Ints(e.GetProperty("rect")); var k = Ints(e.GetProperty("colores"));
		string s = $"{e.GetProperty("clase").GetString()} {e.GetProperty("id").GetInt32()} e{e.GetProperty("estado").GetInt32()} s{e.GetProperty("estilo").GetInt32()} a{e.GetProperty("ayuda").GetInt32()} [{r[0]} {r[1]} {r[2]} {r[3]}] c{k[0]}/{k[1]}/{k[2]}/{k[3]}/{k[4]}/{k[5]}/{k[6]}";
		if (e.TryGetProperty("contador", out var c)) { var v = Ints(c); s += $" n{v[0]},{v[1]},{v[2]},{v[3]},{v[4]},{v[5]},{v[6]}"; }
		else if (e.TryGetProperty("boton", out var b)) { var v = Ints(b); s += $" b{v[0]},{v[1]},{v[2]}"; }
		return s;
	}

	internal static Interfaz NuevaInterfaz()
	{
		var ui = new Interfaz { Negro = 0x111, Gris = 0x222, Blanco = 0x333, Verde = 0x444, GrisClaro = 0x555, RojoClaro = 0x666, RojoOscuro = 0x777, Granate = 0x888, Rojo = 0x999 };
		ui.Texto = id => $"T{id}";
		ui.Fuentes = Fuentes.Cargar(Recursos.ArsFonts());
		ui.Raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
		return ui;
	}

	static void Comparar(List<string> esperado, List<string> real, string donde)
	{
		for (int i = 0; i < System.Math.Max(esperado.Count, real.Count); i++)
		{
			string e = i < esperado.Count ? esperado[i] : "", r = i < real.Count ? real[i] : "";
			Assert.True(e == r, $"{donde} hijo {i}:\n exe {e}\n rem {r}");
		}
	}

	/// <summary>El panel se arma con los mismos widgets, ids, orden, estados, estilos, colores, contadores (valor, paso, límites, rótulo, función) y
	/// botones (texto y función) que el exe, tras pedir las opciones al azar una vez, y las casillas alternan y rearman como él. Los valores de los
	/// contadores salen de las opciones que dejó FUN_0043ac63 en el exe.</summary>
	[ConRecursosFact]
	public void ElPanelDelGeneradorEsComoElDelExe()
	{
		int rearmadas = 0, modo4 = 0, k = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var g = c.GetProperty("globales");
			var ui = NuevaInterfaz();
			var o = new Opciones
			{
				Casilla290 = (byte)g.GetProperty("c290").GetInt32(), Casilla291 = (byte)g.GetProperty("c291").GetInt32(), Modo = (byte)g.GetProperty("m36c").GetInt32(),
				Valor11d = (byte)g.GetProperty("c11d").GetInt32(), Valor4bbe70 = (byte)g.GetProperty("b70").GetInt32(), E4 = g.GetProperty("e4").GetInt32(),
				E8 = g.GetProperty("e8").GetInt32(), Ee = (ushort)g.GetProperty("ee").GetInt32(), D1 = (byte)g.GetProperty("d1").GetInt32(), D4 = (byte)g.GetProperty("d4").GetInt32(),
				B68 = (byte)g.GetProperty("b68").GetInt32(), D3 = (byte)g.GetProperty("d3").GetInt32(), E0 = g.GetProperty("e0").GetInt32(),
			};
			var p = new PantallaGenerador(ui, o);
			((Panel)ui.Raiz).Agregar(p);
			Assert.Equal(1, o.Azar);
			Assert.Equal(Describir(c.GetProperty("panel")).Split(' ').Skip(1).Take(5), Describir(p, o).Split(' ').Skip(1).Take(5));
			Comparar(c.GetProperty("arbol").EnumerateArray().Select(Describir).ToList(), p.Hijos.Valores().Select(w => Describir(w, o)).ToList(), $"caso {k} armado");
			if (o.Modo == 4) modo4++;
			var a = c.GetProperty("acciones").EnumerateArray().ToList();
			for (int i = 0; i < 2; i++)
			{
				p.AlternarCasilla290();
				Assert.Equal(a[i][1].GetInt32(), o.Casilla290);
				foreach (var kv in a[i][2].EnumerateObject())
					Assert.Equal(kv.Value.ValueKind == JsonValueKind.Null ? -1 : kv.Value.GetInt32(), ui.BuscarId(ushort.Parse(kv.Name)) is { } w ? w.Estado : -1);
			}
			p.AlternarCasilla291();
			Assert.Equal(a[2][1].GetInt32(), o.Casilla291);
			var ids = a[2][2].EnumerateArray().Select(x => $"{x[0].GetInt32()} {x[1].GetString()}").ToList();
			Assert.Equal(ids, p.Hijos.Valores().Select(w => $"{w.Id} {w.Nombre()}").ToList());
			rearmadas++;
			k++;
		}
		Assert.True(rearmadas > 20 && modo4 > 5, $"sin ejercer: {rearmadas} rearmadas, {modo4} en modo 4");
	}
}
