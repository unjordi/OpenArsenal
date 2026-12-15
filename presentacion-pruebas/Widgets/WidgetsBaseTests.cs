using OpenArsenal.Logica;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Sonido;
using OpenArsenal.Presentacion.Tests.Sala;
using OpenArsenal.Presentacion.Widgets;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text;
using System;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>Banco «Widgets base (Win, Panel, botones, cajas, fuentes, teclado, rocola)»: cada sección es la prueba de una pieza de la pantalla contra el exe (casos volcados de diferencial/ y herramientas/*-exe.py, citados en la sección).</summary>
public static class WidgetsBaseTests
{
	/// <summary>Dibujo de InputBox, TextBox e InputCursor contra el exe: Widgets/datos/cajas.json lo vuelca herramientas/widgets-exe.py cajas
	/// (FUN_0041d557, FUN_0047be07 + FUN_0047becb, FUN_0045f632 con las fuentes cargadas, el texto anotado y las primitivas capturadas).</summary>
	public class CajasTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "cajas.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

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

		static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

		static byte[] Pcx()
		{
			for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var p = Path.Combine(d.FullName, "recursos", "V2", "graficos", "fuentes", "arsfonts.pcx");
				if (File.Exists(p)) return File.ReadAllBytes(p);
			}
			throw new FileNotFoundException("[CajasTests] falta recursos/V2/graficos/fuentes/arsfonts.pcx: inicializa el submódulo recursos/");
		}

		/// <summary>Un campo de texto se dibuja como en el exe con y sin foco, parpadeo, recorte propio y multilínea (y recorta la última
		/// letra si no cabe); una caja de texto parte su texto en líneas al crearse y lo dibuja alineado; el campo de nombre de los récords
		/// toma la tecla del cuadro en su dibujo (agrega, borra o la rechaza) y pone su cursor.</summary>
		[ConRecursosFact]
		public void LasCajasDeTextoSeDibujanComoEnElExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4] };
			ui.Fuentes = Fuentes.Cargar(Pcx());
			ui.Fuentes.Negro = ui.Negro;
			var (alfa, _, _) = Set256.Interfaz();
			var nombres = InputCursor.Conjunto();
			var traza = new List<int>();
			ui.Traza = (id, s) => traza.Add(s);
			int truncados = 0, cursores = 0, tecleados = 0, cortes = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				string tipo = c.GetProperty("tipo").GetString()!;
				var r = Ints(c.GetProperty("rect"));
				var rec = Ints(c.GetProperty("recorte"));
				ui.Recorte = new Interfaz.Rect { X0 = rec[0], Y0 = rec[1], X1 = rec[2], Y1 = rec[3] };
				ui.Fuentes.Parpadeo = c.GetProperty("parpadeo").GetInt32() != 0;
				ui.Fuentes.Actual = 0xff; ui.Fuentes.Elegir((byte)c.GetProperty("fuenteAntes").GetInt32());
				byte fuente = (byte)c.GetProperty("fuente").GetInt32();
				var texto = Ints(c.GetProperty("texto")).Select(v => (byte)v).ToArray();
				var p = new Grabador();
				Win w;
				if (tipo == "textbox")
				{
					var tb = new TextBox(ui, 7, (short)r[0], (short)r[1], (short)r[2], (short)r[3], texto.Append((byte)0).ToArray(), fuente, 0x1234,
						(byte)c.GetProperty("al").GetInt32());
					Assert.Equal(c.GetProperty("alto").GetInt32(), tb.AltoTexto);
					Assert.Equal(c.GetProperty("cortado").GetString(), tb.Cortado);
					if (tb.Cortado.Contains('\r')) cortes++;
					w = tb;
				}
				else
				{
					var buf = new byte[80];
					Array.Copy(texto, buf, texto.Length);
					ushort estilo = (ushort)c.GetProperty("estilo").GetInt32();
					InputBox q = tipo == "caja"
						? new InputBox(ui, 9, (short)r[0], (short)r[1], (short)r[2], (short)r[3], buf, 79, alfa, estilo, fuente, null, 1, 2, 3, 5)
						: new InputCursor(ui, 9, (short)r[0], (short)r[1], (short)r[2], (short)r[3], buf, 0x13, nombres, estilo, fuente, null, 1, 2, 3, 5);
					ui.Foco = c.GetProperty("foco").GetInt32() != 0 ? q : null;
					ui.Tecla = (ushort)c.GetProperty("tecla").GetInt32();
					w = q;
				}
				traza.Clear();
				w.Dibujar(p);
				var esperado = c.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k} {tipo}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(Ints(c.GetProperty("recorteDespues")), new[] { ui.Recorte.X0, ui.Recorte.Y0, ui.Recorte.X1, ui.Recorte.Y1 });
				Assert.Equal(c.GetProperty("fuenteDespues").GetInt32(), ui.Fuentes.Actual);
				if (w is InputBox ib)
				{
					var despues = Ints(c.GetProperty("despues"));
					Assert.Equal(despues, ib.Buffer.Take(ib.Largo).Select(b => (int)b).ToArray());
					if (tipo == "caja" && despues.Length < texto.Length) truncados++;
					if (tipo == "cursor" && despues.Length != texto.Length) tecleados++;
				}
				if (esperado.Any(o => o[0] == 'r') && tipo != "textbox" && p.Ops.Count(o => o[0] == 'r') > (tipo == "caja" && ((ushort)c.GetProperty("estilo").GetInt32() & 0x10) != 0 ? 1 : 0)) cursores++;
				k++;
			}
			Assert.True(truncados > 5 && cursores > 20 && tecleados > 20 && cortes > 20, $"sin ejercer: {truncados} truncados, {cursores} cursores, {tecleados} tecleados, {cortes} cortes");
		}
	}

	/// <summary>SlidePanel (FUN_0047c5ec) y TabPanel (FUN_0047c8e6) contra el exe: Widgets/datos/deslizantes.json lo vuelca
	/// herramientas/widgets-exe.py deslizantes con ventanas reales que se activan por id y avanzan en cada dibujo.</summary>
	public class DeslizantesTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "deslizantes.json"))).RootElement;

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

		/// <summary>Una ventana que entra y sale de la pantalla y un cajón con pestaña que se abre al pulsarla y se cierra al dejarlo: la
		/// posición y velocidad de cada cuadro (aceleración y frenado por escalones), sus destinos, el sonido al salir de un extremo, los
		/// avisos al llegar, el cursor, la secuencia de vslots y el dibujo son los del exe.</summary>
		[Fact]
		public void LasVentanasDeslizantesSonComoLasDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int moviendo = 0, llegadas = 0, abiertos = 0;
			foreach (var esc in Datos.GetProperty("escenarios").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Texto = id => $"#{id}" };
				var traza = new List<string>();
				var P = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				var S = new SlidePanel(ui, 2, 400, 50, 200, 150, -300, 0, 50); P.Agregar(S);
				var w3 = new Win(ui, 3, 20, 20, 80, 30, 0x50, 0, 6, 1, 2, 3, 4, 5, 6); S.Agregar(w3);
				var T = new TabPanel(ui, 4, 100, 300, 201, 120, 0, -150, 60, 100, -10, 60, 20, 70, 21); P.Agregar(T);
				var w5 = new Win(ui, 5, 30, 40, 80, 30, 0x50, 0, 6, 1, 2, 3, 4, 5, 6); T.Agregar(w5);
				var todos = new Dictionary<string, Win> { ["1"] = P, ["2"] = S, ["3"] = w3, ["4"] = T, ["5"] = w5 };
				ui.Raiz = P;
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				int k = 0;
				foreach (var c in esc.GetProperty("cuadros").EnumerateArray())
				{
					traza.Clear(); ui.Sonidos.Clear(); ui.Ayudas.Clear();
					foreach (var op in c.GetProperty("ops").EnumerateArray())
						switch (op[0].GetString())
						{
							case "activar": ui.ActivarId(2); break;
							case "desactivar": ui.DesactivarId(2); break;
							default: S.Mover((short)op[1].GetInt32(), (short)op[2].GetInt32()); break;
						}
					ui.Animar = c.GetProperty("animar").GetInt32() != 0;
					var e = Ints(c.GetProperty("entrada"));
					ui.Raton.CrudoX = (short)e[0]; ui.Raton.CrudoY = (short)e[1]; ui.Raton.CrudoBotones = (ushort)(e[2] | 0x400);
					ui.Cuadro(40);
					var g = new Grabador();
					P.Dibujar(g);
					Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(Op), g.Ops);
					Assert.Equal(c.GetProperty("sonidos").EnumerateArray().Select(s => (s[0].GetInt32(), s[1].GetInt32())), ui.Sonidos.Select(s => ((int)s.Id, s.X)));
					foreach (var w in c.GetProperty("widgets").EnumerateObject())
					{
						Assert.Equal(w.Value.GetProperty("estado").GetInt32(), (int)todos[w.Name].Estado);
						Assert.Equal(Ints(w.Value.GetProperty("rect")), new int[] { todos[w.Name].X0, todos[w.Name].Y0, todos[w.Name].X1, todos[w.Name].Y1 });
					}
					Assert.Equal(Ints(c.GetProperty("vel")), new int[] { S.VelX, S.VelY, T.VelX, T.VelY });
					Assert.Equal(Ints(c.GetProperty("destinos")), new int[] { S.ActivoX, S.ActivoY, S.ReposoX, S.ReposoY, T.ActivoX, T.ActivoY, T.ReposoX, T.ReposoY });
					int Id(Win x) => x == null ? 0 : x.Id;
					Assert.Equal(Ints(c.GetProperty("gestor")), new[] { Id(ui.Bajo), Id(ui.Capturado), Id(ui.Foco), (int)ui.Ayuda });
					Assert.Equal(c.GetProperty("cursor").GetInt32(), (int)ui.Raton.Cursor);
					if (S.VelX != 0 || T.VelY != 0) moviendo++;
					if (traza.Any(t => t.EndsWith(":128") || t.EndsWith(":132"))) llegadas++;
					if (!T.PuedeActivarseSinTraza) abiertos++;
					k++;
				}
			}
			Assert.True(moviendo > 100 && llegadas > 5 && abiertos > 20, $"sin ejercer: {moviendo} cuadros en movimiento, {llegadas} llegadas, {abiertos} con el cajón fuera de reposo");
		}
	}

	/// <summary>La ventana de eco del generador contra el exe: Widgets/datos/eco.json lo vuelca herramientas/widgets-exe.py eco (constructor FUN_0043b53b,
	/// añadir línea FUN_004348d3 con el máximo y el vaciado, dibujo FUN_0043b59f con FUN_0041e413 y FUN_0041e473).</summary>
	public class EcoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "eco.json"))).RootElement;

		static string Texto(JsonElement bytes) => Encoding.Latin1.GetString(bytes.EnumerateArray().Select(v => (byte)v.GetInt32()).ToArray());

		sealed class Grabador : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) { }
			public void Vertical(int x, int y0, int y1, uint c) { }
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) { }
			public void Restaurar(int x0, int y0, int x1, int y1) { }
			public void Texto(int x, int y, string t, byte f, uint c, byte m) { }
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
			public void Sprite(int i, int x, int y, byte m) { }
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) { }
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
			public void SpriteRaton(int i, int x, int y, byte m) { }
			public void TextoFormato(int x, int y, int ancho, int alto, string t, byte f, uint c, byte m) => Ops.Add($"e {x} {y} {ancho} {alto} {t} {f} {c} {m}");
		}

		static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

		/// <summary>Las líneas que quedan tras cada añadido (o vaciado) y su dibujo son los del exe, con el máximo alcanzado y la lista vaciada.</summary>
		[ConRecursosFact]
		public void LaVentanaDeEcoEsComoLaDelExe()
		{
			var col = Datos.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt64()).ToArray();
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			int llenas = 0, vaciados = 0, pasos = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Fuentes = fuentes, Animar = false };
				var r = c.GetProperty("rect").EnumerateArray().Select(v => (short)v.GetInt32()).ToArray();
				var w = new VentanaEco(ui, 0x77, r[0], r[1], r[2], r[3], (byte)c.GetProperty("max").GetInt32(), (byte)c.GetProperty("fuente").GetInt32(),
					(uint)c.GetProperty("color").GetInt64(), (byte)c.GetProperty("modo").GetInt32());
				Assert.Equal(c.GetProperty("nombre").GetString(), w.Nombre());
				foreach (var p in c.GetProperty("pasos").EnumerateArray())
				{
					var t = p.GetProperty("texto");
					if (t.ValueKind == JsonValueKind.Null) { w.Anadir(null); vaciados++; } else w.Anadir(Texto(t));
					Assert.Equal(p.GetProperty("lineas").EnumerateArray().Select(Texto), w.Lineas);
					var g = new Grabador();
					w.Dibujar(g);
					var ed = p.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(ed.SequenceEqual(g.Ops), $"exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", g.Ops)}");
					if (w.Lineas.Count == w.MaxLineas) llenas++;
					pasos++;
				}
			}
			Assert.True(llenas > 20 && vaciados > 4, $"sin ejercer: {llenas} llenas, {vaciados} vaciados de {pasos} pasos");
		}
	}

	/// <summary>Widgets de los paneles laterales del editor contra el exe: Widgets/datos/editor.json lo vuelca herramientas/widgets-exe.py
	/// editor (ver todo, casillas, los trece botones de edificio y el retrato del comandante; 60 cuadros con la tabla de campamentos, los
	/// estados y el ratón al azar).</summary>
	public class EditorTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "editor.json"))).RootElement;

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
			public void SpriteEscalado(int b, int i, int x, int y, byte e, byte m) => Ops.Add($"e {b} {i} {x} {y} {e} {m}");
			public void Linea(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"l {x0} {y0} {x1} {y1} {c}");
		}

		sealed class Tabla : ITablaCampamentos
		{
			public byte Local { get; set; }
			public Dictionary<int, byte> Campamento = new();
			public string NombreLocal = "";
			public List<(string Nombre, char Tecla)> Edificios = new();
			public readonly List<string> Llamados = new();
			public byte Byte(int c, int d) => c == Local && Campamento.TryGetValue(d, out var v) ? v : (byte)0;
			public string Nombre(int c) => NombreLocal;
			public string NombreEdificio(int t) => Edificios[t].Nombre;
			public char TeclaEdificio(int t) => Edificios[t].Tecla;
			public void CambiarComandante(int c, int k) { Llamados.Add($"comandante {c} {k}"); Llamados.Add("nombres"); }
		}

		/// <summary>Cada widget nace con la posición, id, estilo, texto, sprite y fuente del exe; cada cuadro el retrato atiende la rueda o
		/// los botones del ratón (cambia el comandante y pone el contador) y todos se dibujan igual: el ver todo rojo con la niebla quitada,
		/// las casillas con su cruz si están hundidas, los edificios con su nombre y tecla, y el retrato con insignia, cara, nombre y
		/// personalidad.</summary>
		[Fact]
		public void LosWidgetsDelEditorSonComoLosDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], RojoClaro = 0x666, RojoOscuro = 0x777, Granate = 0x888, Rojo = 0x999 };
			ui.Texto = id => $"T{id}";
			var t = new Tabla();
			foreach (var e in Datos.GetProperty("edificios").EnumerateArray())
				t.Edificios.Add((e.GetProperty("nombre").GetString(), (char)e.GetProperty("tecla").GetInt32()));
			var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
			ui.Raiz = raiz;
			var cb = CountBox.Rojo(ui, 0x6a, 1, 0xaa, 0x94, 0xf, 0, 1, 0, 0x11, 0, 0x140, null, 0x850, 9);
			raiz.Agregar(cb);
			var ws = new List<Win> { new AutoPlayerBtn(ui, t, 5, 0x19, 0x8c, 0x14, null) };
			foreach (var h in new[] { false, true })
				ws.Add(new CheckBtn(ui, 6, 0x82, 10, 0xc, 0xc, null, 0x296, 0x52, 0, 9, 0, h, 0x111, 0x666, 0x777, 0x111, 0x333, 0x444));
			for (byte k = 0; k < 13; k++)
				ws.Add(new BuildBtn(ui, t, k, (ushort)Datos.GetProperty("edificios")[k].GetProperty("sprite").GetInt32(), null));
			var cmd = new Commander(ui, t, 0x1e, 0x2d);
			ws.Add(cmd);
			foreach (var (e, w) in Datos.GetProperty("creados").EnumerateArray().Zip(ws))
			{
				Assert.Equal(Ints(e.GetProperty("rect")), new int[] { w.X0, w.Y0, w.X1, w.Y1 });
				Assert.True(e.GetProperty("id").GetInt32() == w.Id && e.GetProperty("estilo").GetInt32() == w.Estilo && e.GetProperty("ayuda").GetInt32() == w.Ayuda
					&& e.GetProperty("fuente").GetInt32() == w.Fuente && e.GetProperty("estado").GetInt32() == w.Estado, e.GetProperty("tipo").GetString());
				if (w is Button b) Assert.True(e.GetProperty("texto").GetInt32() == b.Texto && e.GetProperty("sprite").GetInt32() == b.Sprite, e.GetProperty("tipo").GetString());
			}
			var traza = new List<string>();
			ui.Traza = (id, s) => traza.Add($"{id}:{s}");
			int cambios = 0, cruces = 0, k2 = 0;
			foreach (var f in Datos.GetProperty("cuadros").EnumerateArray())
			{
				t.Local = (byte)f.GetProperty("local").GetInt32();
				t.Campamento = f.GetProperty("campamento").EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => (byte)p.Value.GetInt32());
				t.NombreLocal = Encoding.Latin1.GetString(Ints(f.GetProperty("nombre")).Select(v => (byte)v).ToArray());
				ui.Raton.Palabra = (ushort)f.GetProperty("palabra").GetInt32();
				foreach (var (e, w) in Ints(f.GetProperty("estados")).Zip(ws)) w.Estado = (ushort)e;
				traza.Clear(); t.Llamados.Clear();
				var p = new Grabador();
				cmd.ProcesarRaton();
				foreach (var w in ws) w.Dibujar(p);
				var esperado = f.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"cuadro {k2}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(f.GetProperty("llamados").EnumerateArray().Select(x => string.Join(" ", x.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt32().ToString()))), t.Llamados);
				if (t.Llamados.Count != 0) { Assert.Equal(f.GetProperty("contador").GetInt32(), cb.Valor); cambios++; }
				cruces += p.Ops.Count(o => o.StartsWith("l "));
				k2++;
			}
			Assert.True(cambios > 10 && cruces > 30, $"sin ejercer: {cambios} cambios, {cruces} líneas");
		}
	}

	/// <summary>Elegir el campamento del editor contra el exe: Widgets/datos/eleccion-campamento.json lo vuelca herramientas/widgets-exe.py eleccion-campamento.</summary>
	public class EleccionCampamentoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "eleccion-campamento.json"))).RootElement;

		sealed class D : IEleccionCampamento, IDatosSuministro
		{
			public byte Local { get; set; }
			public readonly byte[][] Ciudades = Enumerable.Range(0, 8).Select(_ => new byte[0x20]).ToArray();
			public byte[] B49 = new byte[8]; public ushort[] Pos = new ushort[8];
			public byte[] Ciudad(int c) => Ciudades[c];
			public byte Byte49(int c) => B49[c];
			public (byte X, byte Y) Posicion(int c) => ((byte)(Pos[c] & 0xff), (byte)(Pos[c] >> 8));
			public uint Campamento(int c, int d) => 0;
			public int Registro(int c, int d) => 0;
		}

		/// <summary>Elegir deja el local, el campo de la ciudad, los contadores 0x6a y 0xeb, la cámara y los punteros de los tres paneles de recursos
		/// (cantidad, tope y tendencia de ese campamento) como el exe, también con el 0xeb capturado y con la sola función de los paneles.</summary>
		[ConRecursosFact]
		public void ElegirElCampamentoEsComoEnElExe()
		{
			int centradas = 0, capturadas = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = PantallaGeneradorTests.NuevaInterfaz();
				var d = new D { Local = 0 };
				var raiz = (Panel)ui.Raiz;
				var cb = c.GetProperty("capturado").GetInt32();
				var ib = new InputBox(ui, 0x14, 0, 0, 10, 10, null, 0x11, Set256.Interfaz().Nombre, 0x50, 6, null, ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Blanco);
				var c6a = CountBox.Rojo(ui, 0x6a, 0, 0, 10, 10, 0x22, 1, 0, 0x11, 0, 0, null, 0x850, 9);
				var ceb = CountBox.Rojo(ui, 0xeb, 0, 0, 10, 10, 0x33, 1, 0, 7, 0x4d, 0, null, 0x50, 6);
				raiz.Agregar(ib); raiz.Agregar(c6a); raiz.Agregar(ceb);
				var inicial = c.GetProperty("local").GetInt32();
				// el exe parte de un local al azar con los paneles armados para él
				d.Local = (byte)(c.GetProperty("funcion").GetInt32() == 0x47502b ? c.GetProperty("local").GetInt32() : 0);
				SupplyPanel.Armar(ui, d);
				int n = c.GetProperty("n").GetInt32();
				d.B49[n] = (byte)c.GetProperty("byte49").GetInt32();
				var pos = c.GetProperty("posicion").GetInt32(); d.Pos[n] = (ushort)pos;
				if (cb == 0xeb) ui.Capturado = ceb; else if (cb == 0x14) ui.Capturado = ib;
				var centrado = new System.Collections.Generic.List<int[]>();
				ui.CentrarVista = (x, y) => centrado.Add(new[] { x, y });
				if (c.GetProperty("funcion").GetInt32() == 0x4750d1) EleccionCampamento.Elegir(ui, d, (byte)n);
				else EleccionCampamento.Enlazar(ui, (byte)n);
				Assert.Equal(c.GetProperty("local").GetInt32(), (int)d.Local);
				if (c.GetProperty("funcion").GetInt32() == 0x4750d1)
				{
					Assert.Same(d.Ciudades[n], ib.Buffer);
					Assert.Equal(c.GetProperty("ciudad").GetInt64(), 0x4c83b8L + n * 0x20);
					Assert.Equal(c.GetProperty("c6a").GetInt32(), c6a.Valor);
					Assert.Equal(c.GetProperty("ceb").GetInt64() == 0x33333333 ? 0x33 : c.GetProperty("ceb").GetInt32(), ceb.Valor);
					var esperadoCentro = c.GetProperty("centrado").EnumerateArray().Select(a => a.EnumerateArray().Select(v => v.GetInt32()).ToArray()).ToList();
					Assert.Equal(esperadoCentro.Count, centrado.Count);
					for (int i = 0; i < centrado.Count; i++) Assert.Equal(esperadoCentro[i], centrado[i]);
					if (centrado.Count > 0) centradas++;
					if (cb == 0xeb) capturadas++;
				}
				else Assert.Null(ib.Buffer);
				var ids = new ushort[] { 0xcb, 0xcc, 0xcd };
				for (int i = 0; i < 3; i++)
				{
					var s = (SupplyPanel)ui.BuscarId(ids[i]);
					var esperado = c.GetProperty("paneles")[i].EnumerateArray().Select(v => v.GetInt64()).ToArray();
					Assert.Equal(esperado, new[] { 0x4c84b8L + s.Campamento * 0x54 + s.DespCantidad, 0x4c8758L + s.Campamento * 0x68 + s.DespTope, 0x4c8758L + s.Campamento * 0x68 + s.DespTendencia });
				}
			}
			Assert.True(centradas > 10 && capturadas > 5, $"sin ejercer: {centradas}/{capturadas}");
		}
	}

	/// <summary>InputBox y los conjuntos de caracteres contra el exe: Widgets/datos/texto.json lo vuelca herramientas/widgets-exe.py texto
	/// (FUN_0041d046, FUN_0041d00e) con teclas al azar por DAT_004bb36c y el gestor de entrada.</summary>
	public class EntradaTextoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "texto.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
		static string Cadena(byte[] b) => System.Text.Encoding.Latin1.GetString(b, 0, System.Array.IndexOf(b, (byte)0));

		/// <summary>Un jugador escribe su nombre y el de un archivo: cada tecla agrega, acentúa la última letra, borra o mueve el foco como
		/// en el exe, respetando el largo máximo y los caracteres permitidos de cada campo; la tecla se consume solo si el campo tiene el
		/// foco; los avisos llevan el texto del exe y la secuencia de vslots es la misma.</summary>
		[Fact]
		public void LaEntradaDeTextoEsComoLaDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int avisos = 0, acentos = 0, llenos = 0, rechazadas = 0;
			foreach (var esc in Datos.GetProperty("escenarios").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4] };
				var (alfa, nombre, archivo) = Set256.Interfaz();
				var conjuntos = new[] { alfa, nombre, archivo };
				var traza = new List<string>();
				var recibidos = new List<string>();
				var P = new Panel(ui, 1, 0, 0, 320, 240, 0x50, 10, 11, 12, 6);
				var cajas = new List<InputBox>();
				foreach (var c in Datos.GetProperty("campos").EnumerateArray())
				{
					var a = Ints(c);
					var q = new InputBox(ui, (ushort)a[0], 20, (short)(20 + 30 * cajas.Count), 150, 20, new byte[80], (byte)a[2], conjuntos[a[1]],
						(ushort)a[3], 6, b => recibidos.Add(Cadena(b)), 1, 2, 3, 5);
					P.Agregar(q);
					cajas.Add(q);
				}
				ui.Raiz = P;
				ui.Foco = cajas[0];
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				int k = 0;
				foreach (var c in esc.GetProperty("cuadros").EnumerateArray())
				{
					foreach (var op in c.GetProperty("ops").EnumerateArray())
						cajas[op[1].GetInt32()].Accion();
					traza.Clear(); recibidos.Clear();
					ui.Tecla = (ushort)c.GetProperty("tecla").GetInt32();
					ui.Raton.CrudoX = 300; ui.Raton.CrudoY = 230; ui.Raton.CrudoBotones = 0x400;
					ui.Gestionar();   // el escenario no corre los temporizadores
					ui.Raton.Leer();
					Assert.Equal(c.GetProperty("avisos").EnumerateArray().Select(v => v.GetString()), recibidos);
					Assert.Equal(c.GetProperty("despues").GetInt32(), (int)ui.Tecla);
					Assert.Equal(c.GetProperty("foco").GetInt32(), ui.Foco == null ? 0 : ui.Foco.Id);
					var textos = c.GetProperty("textos");
					for (int i = 0; i < cajas.Count; i++)
						Assert.Equal(Ints(textos[i]), cajas[i].Buffer.Take(cajas[i].Largo).Select(b => (int)b).ToArray());
					avisos += recibidos.Count;
					int tecla = c.GetProperty("tecla").GetInt32();
					if (recibidos.Count > 0 && "~'[\\]`".Contains((char)tecla) && recibidos[0].Any(ch => ch >= 0xc0)) acentos++;
					if (cajas.Any(q => q.Largo == q.Maximo)) llenos++;
					if (tecla < 0x100 && recibidos.Count == 0 && c.GetProperty("despues").GetInt32() == 0x100) rechazadas++;
					k++;
				}
			}
			Assert.True(avisos > 200 && acentos > 10 && llenos > 50 && rechazadas > 50, $"sin ejercer: {avisos} avisos, {acentos} acentos, {llenos} cuadros con un campo lleno, {rechazadas} teclas rechazadas");
		}
	}

	/// <summary>Fuentes y texto contra el exe: Widgets/datos/fuentes.json lo vuelca herramientas/widgets-exe.py fuentes (FUN_0041e765 con
	/// arsfonts.pcx, y 700 llamadas al azar a la medida, el corte y el dibujo de texto con FUN_0041d755 enganchado).</summary>
	public class FuentesTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "fuentes.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
		static byte[] Bytes(JsonElement e) => e.EnumerateArray().Select(v => (byte)v.GetInt32()).ToArray();

		static byte[] Pcx() => Recursos.ArsFonts();

		static Fuentes Cargadas()
		{
			var f = Fuentes.Cargar(Pcx());
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			f.Negro = col[0];
			Array.Copy(col, 1, f.Nombrados, 0, 9);
			Array.Copy(col, 10, f.Arcoiris, 0, 6);
			return f;
		}

		/// <summary>El texto vive en un búfer más largo: tras su \0 hay más bytes que nadie debe leer.</summary>
		static readonly byte[] Basura = { 0, (byte)'{', (byte)'f', (byte)'o', (byte)'n', (byte)'t', (byte)'9', (byte)'}', (byte)'W', (byte)'W', 0 };

		sealed class Registro : IDestinoTexto
		{
			public readonly List<string> Ops = new();
			public void Glifo(int fuente, int glifo, short x, short y, uint color) => Ops.Add($"g {fuente} {glifo} {x} {y} {color}");
			public void Rectangulo(int x0, int y0, int x1, int y1, uint color) => Ops.Add($"r {x0} {y0} {x1} {y1} {color}");
		}

		/// <summary>Las 14 fuentes salen de arsfonts.pcx byte a byte como las arma el exe (tamaño, desplazamiento y tramos de cada glifo).</summary>
		[ConRecursosFact]
		public void LasFuentesSeCarganComoEnElExe()
		{
			var f = Fuentes.Cargar(Pcx());
			var exe = Datos.GetProperty("glifos");
			int vacios = 0, n = 0;
			for (int k = 0; k < Fuentes.Cantidad; k++)
				for (int g = 0; g < Fuentes.GlifosPorFuente; g++)
				{
					var e = Bytes(exe[k][g]);
					e = e.Take(Fuentes.Largo(e)).ToArray();
					Assert.Equal(e, f.Glifos[k][g]);
					if (f.Glifos[k][g][0] == 1 && f.Glifos[k][g][1] == 1) vacios++;
					n++;
				}
			Assert.Equal(2240, n);
			Assert.Equal(504, vacios); // los glifos vacíos (1×1) del exe: los que arsfonts.pcx no dibuja
			var nueva = new Fuentes(f.Glifos);
			Assert.Equal((1, 1, 40, 5), (nueva.Extra, nueva.Interlinea, nueva.Tabulador, nueva.Alineacion));
		}

		/// <summary>Medir, partir en líneas y dibujar texto (simple, con contorno, con sombra, con fichas de color, fuente, parpadeo y
		/// arcoíris, y en varias líneas con cursor) da los mismos anchos, cortes y glifos en las mismas posiciones y colores que el exe,
		/// y deja la fuente, la alineación, el color y el arcoíris igual.</summary>
		[ConRecursosFact]
		public void ElTextoSeMideYSeDibujaComoEnElExe()
		{
			var f = Cargadas();
			var cuenta = new Dictionary<string, int>();
			int glifos = 0, cortes = 0, cursores = 0, arcoiris = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				string fn = c.GetProperty("fn").GetString()!;
				var antes = Ints(c.GetProperty("antes"));
				f.Actual = 0xff; f.Elegir((byte)antes[0]);
				f.Alineacion = (byte)antes[1]; f.Color = (uint)antes[2]; f.ArcoirisInicio = (byte)antes[3]; f.ArcoirisActual = (byte)antes[4];
				f.Parpadeo = c.GetProperty("parpadeo").GetInt32() != 0; f.RelojArcoiris = c.GetProperty("reloj").GetInt32() != 0;
				var t = Bytes(c.GetProperty("texto")).Concat(Basura).ToArray();
				byte fuente = (byte)c.GetProperty("fuente").GetInt32();
				short x = (short)c.GetProperty("x").GetInt32(), y = (short)c.GetProperty("y").GetInt32();
				uint color = (uint)c.GetProperty("color").GetInt32();
				byte al = (byte)c.GetProperty("al").GetInt32();
				var d = new Registro();
				switch (fn)
				{
					case "medir": f.Elegir(fuente); Assert.Equal(c.GetProperty("r").GetInt32(), f.Ancho(t)); break;
					case "escribir": f.Elegir(fuente); f.Alineacion = al; f.Color = color; f.Escribir(d, x, y, t); break;
					case "centrado": f.Escribir(d, x, y, t, fuente, color, al); break;
					case "boton": f.EscribirContorno(d, x, y, t, color, al, fuente); break;
					case "contorno": f.EscribirSombra(d, x, y, t, color, al, fuente, (uint)Ints(c.GetProperty("args"))[0]); break;
					case "cortar":
					{
						var a = Ints(c.GetProperty("args"));
						short w = (short)a[0], h = (short)a[1];
						var buf = new byte[400];
						f.Cortar(t, buf, ref w, ref h, fuente, (ushort)a[2]);
						Assert.Equal(Bytes(c.GetProperty("buf")), buf.Take(Array.IndexOf(buf, (byte)0)).ToArray());
						Assert.Equal(c.GetProperty("w").GetInt32(), w);
						Assert.Equal(c.GetProperty("h").GetInt32(), h);
						if (buf.Contains((byte)0xd)) cortes++;
						break;
					}
					case "medirformato":
						f.MedirFormato(t, out int mw, out int mh, fuente);
						Assert.Equal(c.GetProperty("w").GetInt32(), mw); Assert.Equal(c.GetProperty("h").GetInt32(), mh);
						break;
					case "escribirformato":
					{
						var a = Ints(c.GetProperty("args"));
						f.EscribirFormato(d, x, y, (short)a[0], (short)a[1], t, fuente, color, al);
						break;
					}
					case "altoformato":
						Assert.Equal(c.GetProperty("r").GetInt32(), f.AltoFormato(t, (short)Ints(c.GetProperty("args"))[0], fuente));
						break;
					default:
					{
						var a = Ints(c.GetProperty("args"));
						f.EscribirMultilinea(d, x, y, (short)a[0], t, fuente, color, al, a[1] != 0);
						break;
					}
				}
				var esperado = c.GetProperty("ops").EnumerateArray().Select(o =>
					string.Join(" ", o.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : ((long)v.GetInt64() & 0xffffffff).ToString()))).ToList();
				var obtenido = d.Ops.Select(o => o[0] == 'g' ? o : string.Join(" ", o.Split(' ').Select((p, i) => i == 0 ? p : ((long)long.Parse(p) & 0xffffffff).ToString()))).ToList();
				obtenido = obtenido.Select(o => o[0] == 'g' ? Normal(o) : o).ToList();
				esperado = esperado.Select(o => o[0] == 'g' ? Normal(o) : o).ToList();
				Assert.True(esperado.SequenceEqual(obtenido), $"{fn} «{System.Text.Encoding.Latin1.GetString(t)}» fuente {fuente} al {al}:\n exe {string.Join(" | ", esperado.Take(6))}\n rem {string.Join(" | ", obtenido.Take(6))}");
				var despues = Ints(c.GetProperty("despues"));
				Assert.Equal(despues, new[] { f.Actual, f.Alineacion, (int)f.Color, f.ArcoirisInicio, f.ArcoirisActual, f.Extra, f.Interlinea, f.Espacio, f.Alto });
				glifos += esperado.Count;
				cursores += esperado.Count(o => o[0] == 'r');
				if ((f.Alineacion & 0x80) != 0) arcoiris++;
				cuenta[fn] = cuenta.GetValueOrDefault(fn) + 1;
			}
			Assert.True(glifos > 5000, $"{glifos} glifos");
			Assert.True(cortes > 10 && cursores > 3 && arcoiris > 10, $"cortes {cortes}, cursores {cursores}, arcoíris {arcoiris}");
			Assert.Equal(10, cuenta.Count);
		}

		/// <summary>x, y con signo de 16 bits y el color de 32.</summary>
		static string Normal(string o)
		{
			var p = o.Split(' ');
			return $"g {p[1]} {p[2]} {(short)long.Parse(p[3])} {(short)long.Parse(p[4])} {(uint)(long.Parse(p[5]) & 0xffffffff)}";
		}
	}

	/// <summary>Panel y panel recortado contra el exe: Widgets/datos/panel.json lo vuelca herramientas/widgets-exe.py panel con un árbol
	/// real (FUN_0043b670, FUN_0047c57e) y operaciones del contenedor intercaladas con el ratón.</summary>
	public class PanelTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "panel.json"))).RootElement;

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

		/// <summary>Un jugador usa una ventana con botones, un grupo de radio y un panel recortado mientras la pantalla agrega, quita,
		/// oculta, mueve y marca widgets: el orden de los hijos y el cursor de cada lista, la secuencia de vslots, los estados y
		/// rectángulos de los vivos, el gestor, los sonidos, la ayuda, el dibujo (con el recorte) son los del exe en cada cuadro.</summary>
		[Fact]
		public void ElPanelEsComoElDelExe()
		{
			int cuadros = 0, ops = 0, dibujos = 0, radios = 0;
			foreach (var esc in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 0, Gris = 0, Blanco = 0, Verde = 0 };
				var traza = new List<string>();
				var arbol = new Dictionary<int, Win>();
				var P = new Panel(ui, 1, 0, 0, 320, 240, 0x50, 10, 11, 12, 6); arbol[1] = P;
				void Hijo(int padre, int id, int x, int y, int w, int h, int estilo, bool antes = false)
				{
					var q = new Win(ui, (ushort)id, (short)x, (short)y, (short)w, (short)h, (ushort)estilo, (ushort)id, 6, 1, 2, 3, 4, 5, 6);
					if (antes) ((Panel)arbol[padre]).AgregarAntes(q); else ((Panel)arbol[padre]).Agregar(q);
					arbol[id] = q;
				}
				Hijo(1, 2, 20, 20, 80, 30, 0x50);
				Hijo(1, 3, 20, 60, 80, 30, 0x53);
				Hijo(1, 4, 20, 100, 80, 30, 0x53);
				var Q = new Panel(ui, 5, 150, 20, 150, 180, 0x70, 20, 21, 22, 6); P.Agregar(Q); arbol[5] = Q;
				Hijo(5, 6, 10, 10, 100, 30, 0x1052);
				Hijo(5, 7, 10, 50, 100, 30, 0x1053, antes: true);
				Hijo(5, 8, 10, 90, 100, 30, 0x853);
				var R = new PanelRecortado(ui, 9, 160, 150, 120, 60); P.Agregar(R); arbol[9] = R;
				Hijo(9, 10, -20, 10, 60, 20, 0x50);
				ui.Raiz = P;
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				int k = 0;
				foreach (var c in esc.GetProperty("cuadros").EnumerateArray())
				{
					traza.Clear();
					foreach (var op in c.GetProperty("ops").EnumerateArray())
					{
						string que = op[0].GetString();
						ops++;
						switch (que)
						{
							case "ocultar": Q.Ocultar(); break;
							case "mostrar": Q.Mostrar(); break;
							case "foco": ui.FocoSiguiente(); ui.FocoSiguiente(); break;
							case "cien": Q.Estado ^= 0x100; break;
							case "empujar": arbol[op[1].GetInt32()].Mover((short)op[2].GetInt32(), (short)op[3].GetInt32()); Q.TamanoMinimo(); break;
							case "mover": Q.Mover((short)op[2].GetInt32(), (short)op[3].GetInt32()); break;
							case "quitar": ((Panel)arbol[op[1].GetInt32()]).QuitarId((ushort)op[2].GetInt32()); break;
							case "alta": Hijo(5, op[2].GetInt32(), op[3].GetInt32(), 130, 60, 20, 0x53, antes: true); break;
							case "marcar": arbol[op[1].GetInt32()].Estado |= 1; break;
							case "crecer": Q.TamanoMinimo(); break;
							case "qestado": arbol[op[1].GetInt32()].QuitarEstado((ushort)op[2].GetInt32()); break;
							case "tiene": Assert.Equal(op[3].GetInt32(), (int)arbol[op[1].GetInt32()].TieneEstado((ushort)op[2].GetInt32())); break;
							case "activar": Q.ActivarHijos(); break;
							case "desactivar": Q.DesactivarHijos(); break;
							case "buscar": Assert.Equal(op[3].GetInt32(), (int)(arbol[op[1].GetInt32()].Buscar((ushort)op[2].GetInt32())?.Id ?? 0)); break;
							case "mano": arbol[op[1].GetInt32()].CursorMano(); Assert.Equal(op[2].GetInt32(), (int)ui.Raton.Cursor); break;
						}
					}
					var e = Ints(c.GetProperty("entrada"));
					ui.Raton.CrudoX = (short)e[0]; ui.Raton.CrudoY = (short)e[1]; ui.Raton.CrudoBotones = (ushort)(e[2] | 0x400);
					ui.Sonidos.Clear(); ui.Ayudas.Clear();
					ui.Cuadro(40);
					if (c.GetProperty("dibujo").GetArrayLength() > 0)
					{
						var g = new Grabador();
						traza.Clear();
						P.Dibujar(g);
						Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(Op), g.Ops);
						dibujos++;
					}
					foreach (var l in c.GetProperty("listas").EnumerateObject())
					{
						var pan = (Panel)arbol[int.Parse(l.Name)];
						int cur = pan.Hijos.Cursor == pan.Hijos.Inicio ? -1 : pan.Hijos.Cursor == pan.Hijos.Fin ? -2 : pan.Hijos.Cursor.Valor.Id;
						Assert.Equal(Ints(l.Value[0]), pan.Hijos.Valores().Select(h => (int)h.Id).ToArray());
						Assert.Equal(l.Value[1].GetInt32(), cur);
					}
					foreach (var w in c.GetProperty("widgets").EnumerateObject())
					{
						var win = arbol[int.Parse(w.Name)];
						Assert.Equal(w.Value.GetProperty("estado").GetInt32(), (int)win.Estado);
						Assert.Equal(Ints(w.Value.GetProperty("rect")), new int[] { win.X0, win.Y0, win.X1, win.Y1 });
						if ((win.Estilo & 3) == 3 && (win.Estado & 0x20) != 0) radios++;
					}
					int Id(Win x) => x == null ? 0 : x.Id;
					Assert.Equal(Ints(c.GetProperty("gestor")), new[] { Id(ui.Bajo), Id(ui.Capturado), Id(ui.Foco), (int)ui.Ayuda, (int)ui.Repeticion });
					Assert.Equal(c.GetProperty("sonidos").EnumerateArray().Select(s => (s[0].GetInt32(), s[1].GetInt32())), ui.Sonidos.Select(s => ((int)s.Id, s.X)));
					Assert.Equal(Ints(c.GetProperty("ayudas")), ui.Ayudas.Select(a => (int)a).ToArray());
					Assert.Equal(Ints(c.GetProperty("clip")), new[] { ui.Recorte.X0, ui.Recorte.Y0, ui.Recorte.X1, ui.Recorte.Y1 });
					k++; cuadros++;
				}
			}
			Assert.True(cuadros == 1600 && ops > 50 && dibujos == 160 && radios > 100, $"sin ejercer: {cuadros} cuadros, {ops} operaciones, {dibujos} dibujos, {radios} radios hundidos");
		}
	}

	/// <summary>El arranque de la interfaz contra el exe: Widgets/datos/raiz.json lo vuelca herramientas/widgets-exe.py raiz (FUN_0047daea sobre
	/// una raíz previa, con el tamaño de pantalla y las esperas de la ayuda y la repetición al azar).</summary>
	public class RaizTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "raiz.json"))).RootElement;

		/// <summary>Al arrancar queda una raíz nueva a pantalla completa, sin estilo, con los colores y la fuente del exe, y las dos esperas en 0.</summary>
		[Fact]
		public void LaInterfazArrancaComoElExe()
		{
			var col = Datos.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt64()).ToArray();
			int pantallas = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var p = c.GetProperty("pantalla").EnumerateArray().Select(v => v.GetInt32()).ToArray();
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], AnchoPantalla = (short)p[0], AltoPantalla = (short)p[1],
					Ayuda = 77, Repeticion = 55 };
				var previa = new Panel(ui, 1, 0, 0, 100, 100, 0x50, 10, 11, 12, 6);
				ui.Raiz = previa;
				ui.Iniciar();
				var r = ui.Raiz;
				Assert.Equal(c.GetProperty("nueva").GetInt32() != 0, !ReferenceEquals(r, previa));
				Assert.Equal((c.GetProperty("id").GetInt32(), c.GetProperty("estado").GetInt32(), c.GetProperty("estilo").GetInt32(), c.GetProperty("fuente").GetInt32()),
					((int)r.Id, (int)r.Estado, (int)r.Estilo, (int)r.Fuente));
				Assert.Equal(c.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()), new[] { (int)r.X0, r.Y0, r.X1, r.Y1 });
				Assert.Equal(c.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt64()),
					new[] { r.ColorFondo, r.ColorBordeAlt, r.ColorBorde, r.ColorFondoAlt, r.ColorTexto, r.ColorTextoAlt });
				Assert.Equal(c.GetProperty("esperas").EnumerateArray().Select(v => (uint)v.GetInt64()), new[] { ui.Ayuda, ui.Repeticion });
				pantallas++;
			}
			Assert.True(pantallas > 30);
		}
	}

	/// <summary>La rocola de MP3 contra el exe: Widgets/datos/rocola.json lo vuelca herramientas/widgets-exe.py rocola (la lista de SongObj con sus
	/// vslots, la elección, la ronda, siguiente, tocar, pausa, parar, el avance por cuadro, guardar, arrancar, cerrar, el dibujo y la marquesina,
	/// con el decodificador y los archivos como stubs guionados). Por operación: la lista con las banderas y el estado de cada canción, la vigente,
	/// las banderas y el contador de la rocola, lo que pidió al decodificador y a los archivos y los botones que hundió o levantó.</summary>
	public class RocolaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "rocola.json"))).RootElement;

		sealed class Mp3 : IReproductorMp3
		{
			public readonly List<string> Log;
			public string Mala = "mala";
			public bool Sigue = true, Carga, DetOk = true, PauOk = true, ReaOk = true, IniciarOk = true;
			public Mp3(List<string> log, string titulo, string artista) { Log = log; Campo1 = titulo; Campo2 = artista; }
			public bool Reproducir(string ruta) { Log.Add("rep:" + ruta); return !ruta.Contains(Mala); }
			public bool Detener() { Log.Add("det"); return DetOk; }
			public bool Pausar() { Log.Add("pau"); return PauOk; }
			public bool Reanudar() { Log.Add("rea"); return ReaOk; }
			public bool SigueSonando() { Log.Add("sig"); return Sigue; }
			public bool Cargando { get { Log.Add("car"); return Carga; } }
			public string Campo1 { get; }
			public string Campo2 { get; }
			public bool Iniciar() { Log.Add("iniciar"); return IniciarOk; }
			public void Cerrar() => Log.Add("cerrar");
		}

		sealed class Archivos : IArchivosRocola
		{
			public readonly List<string> Log;
			public int Modo;
			public IReadOnlyList<string> Lineas = Array.Empty<string>();
			public Archivos(List<string> log) => Log = log;
			public IReadOnlyList<string> LeerLista() { Log.Add("leer"); return Modo == 1 ? Lineas : Array.Empty<string>(); }
			public Func<IReadOnlyList<string>> Mp3 = () => Array.Empty<string>();
			public IReadOnlyList<string> ListarMp3() => Mp3();
			public void BorrarLista() => Log.Add("borrar");
			public void AgregarLinea(string ruta) => Log.Add("linea:" + ruta);
		}

		sealed class Grabador : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) { }
			public void Vertical(int x, int y0, int y1, uint c) { }
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r|{(short)x0}|{(short)y0}|{(short)x1}|{(short)y1}|{c}");
			public void Restaurar(int x0, int y0, int x1, int y1) { }
			public void Texto(int x, int y, string t, byte f, uint c, byte m) { }
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
			public void Sprite(int i, int x, int y, byte m) { }
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c|{(short)x}|{(short)y}|{t}|{c}|{m}|{f}|{k}");
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
			public void SpriteRaton(int i, int x, int y, byte m) { }
			public void SpriteEscalado(int banco, int cuadro, int x, int y, byte escala, byte modo) { }
		}

		static string Pinta(JsonElement d) => d[0].GetString() == "r"
			? $"r|{d[1].GetInt32()}|{d[2].GetInt32()}|{d[3].GetInt32()}|{d[4].GetInt32()}|{d[5].GetInt64()}"
			: $"c|{d[1].GetInt32()}|{d[2].GetInt32()}|{d[3].GetString()}|{d[4].GetInt64()}|{d[5].GetInt32()}|{d[6].GetInt32()}|{d[7].GetInt64()}";

		[ConRecursosFact]
		public void LaRocolaSeComportaComoElExe()
		{
			int ops = 0, conBotones = 0, dibujos = 0, marquesinas = 0, azar = 0, paneles = 0, exploradores = 0;
			foreach (var esc in Datos.GetProperty("escenarios").EnumerateArray())
			{
				var ui = new Interfaz { Negro = 0x111, Gris = 0x222, Blanco = 0x333, Verde = 0x444, GrisClaro = 0x555, Granate = 0x666, Rojo = 0x777, Azul = 0xaaa, Animar = true, Texto = id => id == 0x3d4 ? "Mi PC" : $"#{id}" };
				ui.Recorte = new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = 639, Y1 = 479 };
				if (esc.GetProperty("fuentes").GetBoolean())
					ui.Fuentes = Fuentes.Cargar(Recursos.ArsFonts());
				var botones = new List<string>();
				ui.Traza = (id, slot) =>
				{
					if (id is 0xbd or 0xbf && slot is 0x60 or 0x64)
						botones.Add($"{id},{slot}");
				};
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0, 0, 0, 0, 6);
				ui.Raiz = raiz;
				foreach (var id in new ushort[] { 0xbd, 0xbf })
					raiz.Agregar(new Win(ui, id, (short)(10 * id % 200), 10, 20, 20, 0, 0, 6, 1, 2, 3, 4, 5, 6));
				raiz.Agregar(new Panel(ui, 0xba, 20, 20, 150, 120, 0, 0, 0, 0, 6));
				var log = new List<string>();
				var mp3 = new Mp3(log, esc.GetProperty("titulo").GetString(), esc.GetProperty("artista").GetString());
				var arch = new Archivos(log);   // los archivos y el decodificador anotan en la misma lista; se separan al comparar
				var archivosLog = new List<string>();
				var arch2 = new Archivos(archivosLog);
				var r = new Rocola(ui, mp3, arch2, new RandCrt(1))
				{
					Volumen = (byte)esc.GetProperty("vol").GetInt32(),
					Banderas = esc.GetProperty("azar").GetInt32(),
				};
				ui.Animar = esc.GetProperty("animar").GetInt32() != 0;
				SongPanel panel = null;
				var listadosExe = new Queue<List<string>>();
				var listadosPedidos = new List<string>();
				arch2.Mp3 = () => { listadosPedidos.Add("*.mp3|3"); return listadosExe.Dequeue(); };
				uint unidades = 0;
				r.Listar = (patron, banderas) => { listadosPedidos.Add($"{patron}|{banderas}"); return listadosExe.Dequeue(); };
				r.Unidades = () => unidades;
				r.TipoUnidad = u => 3;
				OpenArsenal.Presentacion.Sala.Explorador explorador = null;
				var numero = new Dictionary<CancionObj, int>();
				CancionObj De(int k) => numero.First(p => p.Value == k).Key;
				foreach (var op in esc.GetProperty("ops").EnumerateArray())
				{
					var nombre = op.GetProperty("op").GetString();
					log.Clear(); archivosLog.Clear(); botones.Clear(); listadosPedidos.Clear();
					var obs0 = op.GetProperty("obs");
					int? ret = null;
					string retTexto = null;
					var dib = new Grabador();
					switch (nombre)
					{
						case "iniciar":
							foreach (var l in obs0.GetProperty("listados").EnumerateArray())
								listadosExe.Enqueue(l[2].EnumerateArray().Select(x => x.GetString()).ToList());
							arch2.Modo = op.GetProperty("lista").GetInt32();
							arch2.Lineas = op.GetProperty("lineas").EnumerateArray().Select(x => x.GetString()).ToList();
							mp3.IniciarOk = op.GetProperty("mp3_ok").GetInt32() != 0;
							ret = r.Iniciar() ? 1 : 0;
							break;
						case "siguiente": r.Siguiente(); break;
						case "tocar": r.Tocar(); break;
						case "pausar": r.Pausar(); break;
						case "detener": r.Detener(); break;
						case "tick": ui.Animar = op.GetProperty("animar").GetInt32() != 0; r.Tick(); break;
						case "elegir": { var c = r.Elegir(); ret = c == null ? -1 : numero.GetValueOrDefault(c, -1); azar += (r.Banderas & 4) != 0 ? 1 : 0; break; }
						case "reiniciar": ret = r.Reiniciar() ? 1 : 0; break;
						case "guardar": r.GuardarLista(); break;
						case "config":
							if (op.TryGetProperty("mala", out var mala)) mp3.Mala = mala.GetString();
							mp3.Sigue = op.GetProperty("sigue").GetInt32() != 0; mp3.Carga = op.GetProperty("cargando").GetInt32() != 0;
							mp3.DetOk = op.GetProperty("det_ok").GetInt32() != 0; mp3.PauOk = op.GetProperty("pau_ok").GetInt32() != 0;
							mp3.ReaOk = op.GetProperty("rea_ok").GetInt32() != 0; r.Volumen = (byte)op.GetProperty("vol").GetInt32();
							break;
						case "reproducir": De(op.GetProperty("k").GetInt32()).Reproducir(); break;
						case "parar": De(op.GetProperty("k").GetInt32()).Detener(); break;
						case "marcar": De(op.GetProperty("k").GetInt32()).Marcar(); break;
						case "pausa": De(op.GetProperty("k").GetInt32()).Pausar(); break;
						case "reanuda": De(op.GetProperty("k").GetInt32()).Reanudar(); break;
						case "limpiar": De(op.GetProperty("k").GetInt32()).Limpiar(); break;
						case "accion":
						{
							var c = De(op.GetProperty("k").GetInt32());
							c.Estado = (ushort)op.GetProperty("estado").GetInt32();
							c.Accion();
							break;
						}
						case "dibujo":
						{
							var c = De(op.GetProperty("k").GetInt32());
							var rc = op.GetProperty("rect").EnumerateArray().Select(x => (short)x.GetInt32()).ToArray();
							c.Estado = (ushort)op.GetProperty("estado").GetInt32();
							(c.X0, c.Y0, c.X1, c.Y1) = (rc[0], rc[1], rc[2], rc[3]);
							ui.Animar = op.GetProperty("animar").GetInt32() != 0;
							c.Dibujar(dib);
							dibujos++;
							break;
						}
						case "marquesina":
							ui.TickParpadeo = op.GetProperty("parp").GetInt32() != 0;
							retTexto = r.TextoMarquesina(op.GetProperty("ancho").GetInt32(), (byte)op.GetProperty("fuente").GetInt32());
							marquesinas++;
							break;
						case "cerrar": r.Cerrar(); break;
						case "panel":
							panel = new SongPanel(ui, (short)op.GetProperty("x").GetInt32(), (short)op.GetProperty("y").GetInt32(), (short)op.GetProperty("w").GetInt32(),
								(short)op.GetProperty("h").GetInt32(), r.Lista, (short)op.GetProperty("ren").GetInt32());
							raiz.Agregar(panel);
							break;
						case "agregar": r.Agregar(op.GetProperty("ruta").GetString()); break;
						case "explorador":
						{
							unidades = (uint)op.GetProperty("unidades").GetInt64();
							var fijas = op.GetProperty("fijas").EnumerateObject().ToDictionary(q => q.Name, q => (uint)q.Value.GetInt32());
							r.TipoUnidad = u => fijas.TryGetValue(u[..1], out var t) ? t : 1;
							foreach (var l in obs0.GetProperty("listados").EnumerateArray())
								listadosExe.Enqueue(l[2].EnumerateArray().Select(x => x.GetString()).ToList());
							explorador = r.AbrirExplorador(op.GetProperty("ruta").GetString());
							break;
						}
						case "cerrar_explorador": r.CerrarExplorador(); break;
						case "dibujo_explorador":
							raiz.Hijos.Valores().Last(w => w.Id == 0x108).Dibujar(dib);
							break;
					}

					var donde = $"{nombre} #{ops}";
					var obs = obs0;
					Assert.True(obs.GetProperty("raiz").EnumerateArray().Select(x => $"{x[0].GetInt32()},{x[1].GetInt32()}").SequenceEqual(raiz.Hijos.Valores().Select(w => $"{w.Id},{w.Estado}")),
						$"{donde}: raíz {string.Join(" ", raiz.Hijos.Valores().Select(w => $"{w.Id},{w.Estado}"))}");
					Assert.True(obs.GetProperty("listados").EnumerateArray().Select(x => $"{x[0].GetString()}|{x[1].GetInt32()}").SequenceEqual(listadosPedidos), $"{donde}: listados {string.Join(" ", listadosPedidos)}");
					if (nombre == "explorador") exploradores++;
					// la lista: números por orden de aparición, como el arnés
					var lista = new List<string>();
					foreach (var c in r.Lista.Valores())
					{
						if (!numero.ContainsKey(c))
							numero[c] = numero.Count;
						lista.Add($"{numero[c]},{c.Marca40},{c.Estado}");
					}

					Assert.Equal(obs.GetProperty("lista").EnumerateArray().Select(x => $"{x[0].GetInt32()},{x[1].GetInt32()},{x[2].GetInt32()}"), lista);
					var rectsMios = r.Lista.Valores().Select(c => $"{c.X0},{c.Y0},{c.X1},{c.Y1}").ToList();
					Assert.True(obs.GetProperty("rects").EnumerateArray().Select(x => string.Join(",", x.EnumerateArray().Select(v => v.GetInt32()))).SequenceEqual(rectsMios),
						$"{donde}: rectángulos {string.Join(" ", rectsMios)}");
					if (obs.GetProperty("panel").ValueKind != JsonValueKind.Null)
					{
						var pn = obs.GetProperty("panel");
						Assert.True(pn[0].GetInt32() == panel.Tope && pn[1].GetInt32() == panel.Direccion && pn[2].GetInt32() == panel.Posicion,
							$"{donde}: panel tope {panel.Tope} dirección {panel.Direccion} posición {panel.Posicion}");
						paneles++;
					}

					var actual = obs.GetProperty("actual").GetInt32();
					Assert.True(actual == (r.Actual == null ? -1 : numero.GetValueOrDefault(r.Actual, -2)), $"{donde}: vigente");
					Assert.True(obs.GetProperty("banderas").GetInt32() == r.Banderas, $"{donde}: banderas {r.Banderas}");
					Assert.True(obs.GetProperty("contador").GetInt32() == r.Contador, $"{donde}: contador {r.Contador}");
					Assert.True(obs.GetProperty("mp3").EnumerateArray().Select(x => x.GetString()).SequenceEqual(log), $"{donde}: decodificador {string.Join(" ", log)}");
					Assert.True(obs.GetProperty("archivos").EnumerateArray().Select(x => x.GetString()).SequenceEqual(archivosLog), $"{donde}: archivos {string.Join(" ", archivosLog)}");
					Assert.True(obs.GetProperty("botones").EnumerateArray().Select(x => $"{x[0].GetInt32()},{x[1].GetInt32()}").SequenceEqual(botones), $"{donde}: botones {string.Join(" ", botones)}");
					if (obs.TryGetProperty("r", out var rr))
					{
						if (nombre == "marquesina")
							Assert.True((rr.ValueKind == JsonValueKind.Null ? null : rr.GetString()) == retTexto, $"{donde}: título «{retTexto}»");
						else
							Assert.True(rr.GetInt32() == ret, $"{donde}: devuelve {ret}");
					}

					if (obs.TryGetProperty("dibujo", out var dd))
						Assert.True(dd.EnumerateArray().Select(Pinta).SequenceEqual(nombre == "dibujo_explorador" ? dib.Ops.Where(q => q.StartsWith("c|")) : dib.Ops),
							$"{donde}: dibujo {string.Join(" ", dib.Ops)}");
					ops++;
					if (botones.Count > 0) conBotones++;
				}
			}

			Assert.True(ops > 250 && conBotones > 40 && dibujos > 15 && marquesinas >= 2 && azar > 0 && paneles > 40 && exploradores == 3, $"{exploradores} exploradores · {paneles} con panel · {ops} operaciones · {conBotones} con botones · {dibujos} dibujos · {marquesinas} marquesinas · {azar} al azar");
		}
	}

	/// <summary>El teclado contra el exe: Widgets/datos/teclado.json lo vuelca herramientas/widgets-exe.py teclas pulsando y soltando teclas
	/// virtuales al azar (FUN_0042bae1, FUN_0042bf1a), reiniciando (FUN_0042bacf) y tomando una tecla por cuadro (FUN_0042ba4f).</summary>
	public class TecladoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "teclado.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

		/// <summary>Un jugador escribe con mayúsculas, bloq mayús, control y teclas de función: la cola, sus índices (también llena), las
		/// banderas de modificadores, la tecla de cada cuadro, el sonido al tomarla y la captura con Control + 0x111 son los del exe.</summary>
		[Fact]
		public void ElTecladoEsComoElDelExe()
		{
			int llenas = 0, mayus = 0, tomadas = 0, capturas = 0;
			foreach (var esc in Datos.GetProperty("escenarios").EnumerateArray())
			{
				var ui = new Interfaz();
				var t = new Teclado(ui);
				int k = 0;
				foreach (var c in esc.GetProperty("cuadros").EnumerateArray())
				{
					foreach (var op in c.GetProperty("ops").EnumerateArray())
					{
						var a = Ints(op);
						if (a[0] == 1) t.Pulsar(a[1]);
						else if (a[0] == 0) t.Soltar(a[1]);
						else t.Reiniciar(false, false, false);
					}
					t.Sonidos.Clear(); t.Capturas = 0;
					t.Tomar();
					string donde = $"semilla {esc.GetProperty("semilla")} cuadro {k}";
					Assert.True(c.GetProperty("tecla").GetInt32() == ui.Tecla, $"{donde}: tecla exe {c.GetProperty("tecla").GetInt32():x} remake {ui.Tecla:x}");
					Assert.Equal(c.GetProperty("banderas").GetInt32(), (int)t.Banderas);
					Assert.Equal(c.GetProperty("escrito").GetInt32(), (int)t.Escrito);
					Assert.Equal(c.GetProperty("leido").GetInt32(), (int)t.Leido);
					Assert.Equal(Ints(c.GetProperty("cola")), t.Cola.Select(v => (int)v).ToArray());
					Assert.Equal(Ints(c.GetProperty("sonidos")), t.Sonidos.Select(v => (int)v).ToArray());
					Assert.Equal(c.GetProperty("capturas").GetInt32(), t.Capturas);
					if ((t.Escrito - t.Leido + 64) % 64 >= 62) llenas++;   // la ráfaga la llenó (una se acaba de tomar)
					if (t.Mayusculas) mayus++;
					if (ui.Tecla != 0x100) tomadas++;
					capturas += t.Capturas;
					k++;
				}
			}
			Assert.True(llenas >= 8 && mayus > 100 && tomadas > 500 && capturas > 0, $"sin ejercer: {llenas} cuadros con la cola llena tras una ráfaga, {mayus} con mayúsculas, {tomadas} teclas tomadas, {capturas} capturas");
		}

		/// <summary>Con mezclador, tomar una tecla de la cola la hace sonar (el sonido 2 de FUN_0042ba4f a volumen 0x80 por lado, FUN_0046b202);
		/// sin teclas no suena nada.</summary>
		[Fact]
		public void TomarUnaTeclaSuenaEnElMezclador()
		{
			var m = new OpenArsenal.Presentacion.Sonido.Mezclador
			{
				Sonido = _ => new OpenArsenal.Presentacion.Sonido.SonidoSbk { Prioridad = 1, Largo = 8, Datos = new byte[16] },
			};
			var ui = new Interfaz { Mezclador = m };
			var t = new Teclado(ui);
			t.Tomar();
			Assert.Equal(0, m.Canales[0].Id);
			t.Pulsar(0x41);
			t.Tomar();
			Assert.Equal((2, 0x80, 0x80), (m.Canales[0].Id, (int)m.Canales[0].VolI, (int)m.Canales[0].VolD));
		}
	}

	/// <summary>Win raíz, ratón, cursor y gestor de entrada contra el exe: los valores de Widgets/datos/win.json los vuelca
	/// herramientas/widgets-exe.py win corriendo FUN_0047d998 y FUN_00446a8b en Unicorn con los widgets reales (FUN_0047b4a3).</summary>
	public class WinTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "win.json"))).RootElement;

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

		static Win Nuevo(Interfaz ui, ushort id, int x, int y, int w, int h, int estilo, ushort ayuda = 0, byte fuente = 6, uint[] c = null)
		{
			c ??= new uint[] { 1, 2, 3, 4, 5, 6 };
			return new Win(ui, id, (short)x, (short)y, (short)w, (short)h, (ushort)estilo, ayuda, fuente, c[0], c[1], c[2], c[3], c[4], c[5]);
		}

		/// <summary>Un jugador mueve el ratón y pulsa botones sobre un widget con cada modo y estilo: la secuencia de vslots que recibe
		/// cada widget, su estado y rectángulo, los punteros del gestor, la palabra del ratón, el cursor, los sonidos y la ayuda son los
		/// del exe en cada cuadro.</summary>
		[Fact]
		public void LaEntradaDelRatonEsComoLaDelExe()
		{
			int escenarios = 0, cuadros = 0, conEventos = 0;
			foreach (var esc in Datos.GetProperty("entrada").EnumerateArray())
			{
				var ui = new Interfaz();
				var traza = new List<string>();
				var padre = Nuevo(ui, 1, 40, 30, 260, 190, 0);
				var hijo = Nuevo(ui, 2, 100, 80, 120, 40, esc.GetProperty("estilo").GetInt32(), ayuda: 7);
				hijo.Padre = padre;
				ui.Raiz = hijo;
				if (esc.GetProperty("foco").GetBoolean()) ui.Foco = hijo;
				if (esc.GetProperty("limites").ValueKind == JsonValueKind.Array)
				{
					var l = Ints(esc.GetProperty("limites"));
					ui.Raton.Limitar((ushort)l[0], (ushort)l[1], (ushort)l[2], (ushort)l[3]);
				}
				if (esc.GetProperty("ocupado").GetBoolean()) ui.Raton.PonerCursor(2);
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				int n = 0;
				foreach (var c in esc.GetProperty("cuadros").EnumerateArray())
				{
					var e = Ints(c.GetProperty("entrada"));
					ui.Raton.CrudoX = (short)e[0]; ui.Raton.CrudoY = (short)e[1]; ui.Raton.CrudoBotones = (ushort)(e[2] | 0x400);
					traza.Clear(); ui.Sonidos.Clear(); ui.Ayudas.Clear();
					ui.Cuadro(40);
					string donde = $"estilo {esc.GetProperty("estilo").GetInt32():x} cuadro {n}";
					var esperada = c.GetProperty("traza").EnumerateArray().Select(t => $"{t[0].GetInt32()}:{t[1].GetInt32()}").ToList();
					var w = c.GetProperty("widgets");
					foreach (var (k, win) in new[] { (0, padre), (1, hijo) })
					{
						Assert.Equal(w[k].GetProperty("estado").GetInt32(), (int)win.Estado);
						Assert.Equal(Ints(w[k].GetProperty("rect")), new int[] { win.X0, win.Y0, win.X1, win.Y1 });
					}
					int Id(Win x) => x == null ? 0 : x.Id;
					Assert.Equal(Ints(c.GetProperty("gestor")), new[] { Id(ui.Bajo), Id(ui.Capturado), Id(ui.Foco), (int)ui.Ayuda, (int)ui.Repeticion });
					Assert.Equal(Ints(c.GetProperty("raton")), new int[] { ui.Raton.Palabra, ui.Raton.X, ui.Raton.Y, ui.Raton.XAnt, ui.Raton.YAnt });
					Assert.Equal(Ints(c.GetProperty("cursor")), new[] { (int)ui.Raton.Cursor, ui.Raton.CursorCuadro, (int)ui.Raton.CursorEspera });
					Assert.Equal(c.GetProperty("sonidos").EnumerateArray().Select(s => (s[0].GetInt32(), s[1].GetInt32())), ui.Sonidos.Select(s => ((int)s.Id, s.X)));
					Assert.Equal(Ints(c.GetProperty("ayudas")), ui.Ayudas.Select(a => (int)a).ToArray());
					if (esperada.Count > 3) conEventos++;
					n++; cuadros++;
				}
				escenarios++;
			}
			Assert.Equal(23, escenarios);
			Assert.True(cuadros > 5000 && conEventos > 500, $"escenario sin ejercer: {cuadros} cuadros, {conEventos} con eventos");
		}

		/// <summary>El fondo, el marco o el bisel y el texto centrado de un widget, en cada estilo y estado, son las mismas primitivas
		/// que pinta el exe (vslots 0x18 y 0x3c).</summary>
		[Fact]
		public void ElDibujoEsComoElDelExe()
		{
			int n = 0;
			foreach (var d in Datos.GetProperty("dibujo").EnumerateArray())
			{
				var a = Ints(d.GetProperty("ctor"));
				var ui = new Interfaz();
				var w = Nuevo(ui, 9, a[0], a[1], a[2], a[3], a[4], c: a.Skip(5).Select(v => (uint)v).ToArray());
				w.Fuente = 0;
				w.Estado = (ushort)d.GetProperty("estado").GetInt32();
				var g = new Grabador();
				w.Dibujar(g);
				Assert.Equal(d.GetProperty("dibujar").EnumerateArray().Select(Op), g.Ops);
				var t = d.GetProperty("texto")[0];
				w.Fuente = (byte)t[3].GetInt32();
				g.Ops.Clear();
				w.DibujarTexto(g, "");
				Assert.Equal(Op(t), g.Ops.Single());
				n++;
			}
			Assert.Equal(120, n);
		}

		/// <summary>Medidas, centro, visibilidad y recorte, desplazamiento dentro del padre y tamaño mínimo son los del exe.</summary>
		[Fact]
		public void LaGeometriaEsComoLaDelExe()
		{
			int n = 0, recortados = 0, limitados = 0;
			foreach (var f in Datos.GetProperty("geometria").EnumerateArray())
			{
				var a = Ints(f.GetProperty("ctor"));
				var ui = new Interfaz();
				var w = Nuevo(ui, 2, a[0], a[1], a[2], a[3], a[4]);
				if (f.GetProperty("padre").ValueKind == JsonValueKind.Array)
				{
					var p = Ints(f.GetProperty("padre"));
					w.Padre = Nuevo(ui, 1, 0, 0, 1, 1, 0);
					(w.Padre.X0, w.Padre.Y0, w.Padre.X1, w.Padre.Y1) = ((short)p[0], (short)p[1], (short)p[2], (short)p[3]);
				}
				var clip = Ints(f.GetProperty("clip"));
				ui.Recorte = new Interfaz.Rect { X0 = clip[0], Y0 = clip[1], X1 = clip[2], Y1 = clip[3] };
				Assert.Equal(f.GetProperty("ancho").GetInt32(), (int)w.Ancho());
				Assert.Equal(f.GetProperty("alto").GetInt32(), (int)w.Alto());
				Assert.Equal(f.GetProperty("cx").GetInt32(), w.CentroX());
				Assert.Equal(f.GetProperty("cy").GetInt32(), w.CentroY());
				Assert.Equal(f.GetProperty("visible").GetInt32() != 0, w.Visible());
				var guardado = new short[4];
				bool rec = w.Recortar(guardado);
				Assert.Equal(f.GetProperty("recortar").GetInt32() != 0, rec);
				Assert.Equal(Ints(f.GetProperty("clip_despues")), new[] { ui.Recorte.X0, ui.Recorte.Y0, ui.Recorte.X1, ui.Recorte.Y1 });
				Assert.Equal(Ints(f.GetProperty("clip_guardado")), guardado.Select(v => (int)v).ToArray());
				if (rec && !Ints(f.GetProperty("clip_despues")).SequenceEqual(clip)) recortados++;
				var m = f.GetProperty("mover");
				var antes = new[] { w.X0, w.Y0 };
				w.MoverDentro((short)m[0].GetInt32(), (short)m[1].GetInt32());
				Assert.Equal(Ints(m[2]), new int[] { w.X0, w.Y0, w.X1, w.Y1 });
				if (w.Padre != null && w.Estilo != 0 && (w.X0 - antes[0] != m[0].GetInt32() || w.Y0 - antes[1] != m[1].GetInt32())) limitados++;
				var am = Ints(f.GetProperty("antes_min"));
				(w.X0, w.Y0, w.X1, w.Y1) = ((short)am[0], (short)am[1], (short)am[2], (short)am[3]);
				w.TamanoMinimo();
				Assert.Equal(Ints(f.GetProperty("min")), new int[] { w.X0, w.Y0, w.X1, w.Y1 });
				n++;
			}
			Assert.Equal(300, n);
			Assert.True(recortados > 20 && limitados > 20, $"sin ejercer: {recortados} recortes, {limitados} desplazamientos limitados");
		}
	}

	/// <summary>La ayuda del botón de producción contra el exe: Widgets/datos/ayuda-produccion.json lo vuelca herramientas/widgets-exe.py
	/// ayuda-produccion (FUN_004561f7 con cada ayuda de unidad, edificio e investigación y algunas sin datos).</summary>
	public class AyudaProduccionTests
	{
		/// <summary>Cada botón muestra el texto de su ayuda con la demora y los costos de su unidad, el costo de su edificio o la demora y el
		/// costo de su investigación, como el exe; por debajo de 0x75 solo el texto.</summary>
		[Fact]
		public void LaAyudaDelBotonDeProduccionEsComoLaDelExe()
		{
			var datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "ayuda-produccion.json"))).RootElement;
			int n = 0;
			foreach (var c in datos.EnumerateArray())
			{
				var ui = new Interfaz();
				ui.Texto = id => $"Ayuda {id}";
				var b = new ToggleButton(ui, 0, 0, 1, 1, null, false, false, (ushort)c[0].GetInt32());
				b.MostrarAyuda();
				Assert.Equal(c[1].EnumerateArray().Select(t => t.GetString()), ui.AyudasTexto);
				n++;
			}
			Assert.True(n > 100, $"sin ejercer: {n}");
		}
	}

	/// <summary>Al pasar de una pantalla a otra la raíz marca a sus hijos para borrarlos, pero el menú (que en el exe es la raíz misma) y su fondo se quedan.</summary>
	public class MenuPersisteTests
	{
		[Fact]
		public void MarcarLosHijosDeLaRaizDejaElMenuYBorraElResto()
		{
			var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, Granate = 8, AnchoPantalla = 640, AltoPantalla = 480 };
			var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0, 1, 2, 3, 6);
			var menu = new MenuPrincipal(ui, 640, 480, "v2.D");
			var otra = new Panel(ui, 0x40, 0, 0, 100, 100, 0, 1, 2, 3, 6);
			raiz.Agregar(menu);
			raiz.Agregar(otra);
			raiz.MarcarHijos();
			Assert.Equal(0, menu.Estado & 1);
			Assert.Equal(1, otra.Estado & 1);
		}
	}
}
