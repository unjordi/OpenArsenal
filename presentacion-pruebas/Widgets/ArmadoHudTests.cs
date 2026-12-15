using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>El armado del HUD de partida contra el exe: Widgets/datos/armado.json lo vuelca herramientas/widgets-exe.py armado
/// (FUN_00477879 con sus globales al azar; el árbol completo de widgets y el dibujo de la barra en reposo y con una carpeta abierta).</summary>
public class ArmadoHudTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "armado.json"))).RootElement;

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

	sealed class SinGrupos : IGruposControl
	{
		public byte Elegido { get; set; }
		public int Seleccionadas => 0;
		public int Miembros(byte g) => 0;
		public bool ConDominio(byte g, int d) => false;
		public void Formar(byte g) { }
		public void Disolver(byte g) { }
		public void Elegir(byte g) { }
	}

	sealed class Rocola : IRocola
	{
		public int Banderas = -1; // −1 sin canción (DAT_004d4450 = 0); si no, sus banderas +0x40
		public bool Sonando => Banderas >= 0 && (Banderas & 3) == 0;
		public bool EnPausa => Banderas >= 0 && (Banderas & 2) != 0;
		public string Marquesina(int ancho, byte fuente) => null;
	}

	sealed class Partida : IArmadoHud
	{
		public (short X, short YVista, short Ancho) Vista { get; set; }
		public byte Opciones { get; set; }
		public byte Pantalla { get; set; }
		public byte Modo { get; set; }
		public bool MiniMapa { get; set; }
		public (bool, bool, bool) Radares { get; set; }
		public int Radar { get; set; }
		public byte Sonido { get; set; }
		public byte Velocidad { get; set; }
		public byte Reparacion { get; set; }
		public byte Opciones3601 { get; set; }
		public ushort OpcionesPartida { get; set; }
		public byte[] Volumenes { get; set; }
		public IGruposControl Grupos { get; set; }
		public IReadOnlyList<ModoVideo> Modos { get; set; }
		public IRocola Rocola { get; set; }
		public readonly List<uint> Llamados = new();
		public System.Action<Button> Accion(uint f) { var u = f; System.Action<Button> a = _ => { if (u == 0) Acciones.Clear(); }; Acciones[a] = u; return a; }   // cada llamada captura su función: el delegado es único
		public System.Action<int> AlCambiar(uint f) => null;
		public void Laterales(uint f) => Llamados.Add(f);
	}

	/// <summary>La función del exe a la que cada Accion(f) del armado ató su botón.</summary>
	static readonly Dictionary<System.Action<Button>, uint> Acciones = new();

	static bool FuncionDelExe(long f) => f >= 0x401000 && f < 0x4a0000 && f != 0x47b934;

	/// <summary>Cada botón con la función del exe que corre al pulsarlo, del remake y del volcado del exe (`accion`, el +0x44 del botón).</summary>
	static IEnumerable<string> Atadas(Win w)
	{
		if (w is Button b && b.AlPulsar != null && Acciones.TryGetValue(b.AlPulsar, out var f) && FuncionDelExe(f))
			yield return $"{w.Nombre()} {w.Id} FUN_{f:x8}";
		if (w is Panel p)
			foreach (var x in p.Hijos.Valores().SelectMany(Atadas))
				yield return x;
	}

	static IEnumerable<string> AtadasExe(JsonElement e)
	{
		if (e.TryGetProperty("accion", out var a) && FuncionDelExe(a.GetInt64()) && !e.GetProperty("nombre").GetString().StartsWith("ScrollBtn"))
			yield return $"{e.GetProperty("nombre").GetString()} {e.GetProperty("id").GetInt32()} FUN_{a.GetInt64():x8}";
		if (e.TryGetProperty("hijos", out var h))
			foreach (var x in h.EnumerateArray().SelectMany(AtadasExe))
				yield return x;
	}

	static string Arbol(Win w)
	{
		var n = w.Nombre();
		var s = $"{n} {w.Id} {w.Estado} {w.Estilo} {w.Ayuda} [{w.X0} {w.Y0} {w.X1} {w.Y1}]";
		if (n.Contains("Button") || n.Contains("Btn") || n.Contains("Toggle") || n.Contains("Radio") || n.Contains("Index"))
			s += $" t{(w is Button b ? b.Texto : w is FolderIndex fi ? fi.Texto : w is ScrollBtn sbt ? sbt.Sprite : -1)}";
		if (w is Button bo && bo.AlPulsar != null && Acciones.TryGetValue(bo.AlPulsar, out var fun) && FuncionDelExe(fun)) s += $" a{fun}";
		if (w is PotObj p) s += $" v{p.Valor}";
		if (w is Panel pa) s += " (" + string.Join(", ", pa.Hijos.Valores().Select(Arbol)) + ")";
		return s;
	}

	static string Arbol(JsonElement e)
	{
		var r = Ints(e.GetProperty("rect"));
		var s = $"{e.GetProperty("nombre").GetString()} {e.GetProperty("id").GetInt32()} {e.GetProperty("estado").GetInt32()} {e.GetProperty("estilo").GetInt32()} {e.GetProperty("ayuda").GetInt32()} [{r[0]} {r[1]} {r[2]} {r[3]}]";
		if (e.TryGetProperty("texto", out var t)) s += $" t{t.GetInt32()}";
		if (e.TryGetProperty("accion", out var ac) && FuncionDelExe(ac.GetInt64()) && !e.GetProperty("nombre").GetString().StartsWith("ScrollBtn")) s += $" a{ac.GetInt64()}";
		if (e.TryGetProperty("valor", out var v)) s += $" v{v.GetInt32()}";
		if (e.TryGetProperty("hijos", out var h)) s += " (" + string.Join(", ", h.EnumerateArray().Select(Arbol)) + ")";
		return s;
	}

	/// <summary>Con cada combinación de diplomacia, modo de pantalla, partida, radares, sonido, velocidad, reparación, opciones,
	/// volúmenes y modos de vídeo, el armado crea el mismo árbol que el exe (clases, ids, estados, estilos, ayudas, posiciones, textos y
	/// valores), llama a los mismos paneles laterales y la barra se dibuja igual en reposo y con una carpeta abierta.</summary>
	[Fact]
	public void ElArmadoDelHudEsComoElDelExe()
	{
		var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
		int diplomacia = 0, laterales = 0, rearmados = 0, ocultos = 0, k = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Granate = 0x888, Crema = 0xddd, Rojo = 0x999, Animar = false };
			ui.Texto = id => $"T{id}";
			var g = c.GetProperty("datos");
			var vista = Ints(g.GetProperty("vista"));
			var rad = Ints(g.GetProperty("radares"));
			var d = new Partida
			{
				Vista = ((short)vista[0], (short)vista[1], (short)vista[2]), Opciones = (byte)g.GetProperty("opciones").GetInt32(),
				Pantalla = (byte)g.GetProperty("pantalla").GetInt32(), Modo = (byte)g.GetProperty("modo").GetInt32(), MiniMapa = g.GetProperty("minimapa").GetInt32() != 0,
				Radares = (rad[0] != 0, rad[1] != 0, rad[2] != 0), Radar = g.GetProperty("radar").GetInt32(), Sonido = (byte)g.GetProperty("sonido").GetInt32(),
				Velocidad = (byte)g.GetProperty("velocidad").GetInt32(), Reparacion = (byte)g.GetProperty("reparacion").GetInt32(),
				Opciones3601 = (byte)g.GetProperty("o3601").GetInt32(), OpcionesPartida = (ushort)g.GetProperty("o835a").GetInt32(),
				Volumenes = Ints(g.GetProperty("volumenes")).Select(v => (byte)v).ToArray(),
				Grupos = new SinGrupos { Elegido = (byte)c.GetProperty("elegido").GetInt32() },
				Rocola = new Rocola { Banderas = g.GetProperty("cancion").GetInt32() },
				Modos = g.GetProperty("modos").EnumerateArray().Select(m => { var a = Ints(m); return new ModoVideo { Ancho = (short)a[0], Alto = (short)a[1], Disponible = a[2] != 0 }; }).ToList(),
			};
			var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
			ui.Raiz = raiz;
			var sb = ArmadoHud.Armar(ui, d);
			if (g.GetProperty("rearma").GetInt32() != 0) { sb = ArmadoHud.Armar(ui, d); rearmados++; }
			Assert.Equal(c.GetProperty("raiz").EnumerateArray().Select(x => $"{x[0].GetInt32()}:{x[1].GetInt32()}"), raiz.Hijos.Valores().Select(h => $"{h.Id}:{h.Estado}"));
			Assert.Equal(Ints(c.GetProperty("laterales")).Select(v => (uint)v), d.Llamados);
			var traza = new List<string>();
			Assert.Equal(AtadasExe(c.GetProperty("arbol")).Distinct().OrderBy(x => x), Atadas(sb).Distinct().OrderBy(x => x));
			Assert.Equal(Arbol(c.GetProperty("arbol")), Arbol(sb));
			ui.Traza = (id, s) => traza.Add($"{id}:{s}");
			foreach (var (fase, prep) in new (string, System.Action)[] { ("reposo", () => { }), ("abierta", null) })
			{
				var f = c.GetProperty(fase);
				var p = new Grabador();
				if (fase == "abierta")
				{
					var carpetas = sb.Hijos.Valores().Where(h => h is Folder).ToList();
					var cf = (Folder)carpetas[f.GetProperty("cual").GetInt32()];
					foreach (var (e, b) in Ints(f.GetProperty("estados")).Zip(cf.Hijos.Valores().OfType<FolderButton>())) { b.Estado = (ushort)e; if ((e & 0x10) != 0) ocultos++; }
					cf.Activar();
					ui.Animar = true;
					for (int i = 0; i < 30; i++) { traza.Clear(); p = new Grabador(); sb.Dibujar(p); }
				}
				else { traza.Clear(); sb.Dibujar(p); }
				var esperado = f.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k} {fase}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
			}
			ui.Traza = null;
			Assert.Equal(Arbol(c.GetProperty("abierta").GetProperty("arbol")), Arbol(sb));
			if (sb.Hijos.Valores().Any(h => h.Id == 0xac)) diplomacia++;
			laterales += d.Llamados.Count;
			k++;
		}
		Assert.True(diplomacia > 3 && laterales > 3 && rearmados > 5 && ocultos > 0, $"sin ejercer: {diplomacia} con diplomacia, {laterales} laterales, {rearmados} rearmados, {ocultos} ocultos");
	}
}
