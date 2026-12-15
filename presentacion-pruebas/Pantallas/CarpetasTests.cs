using OpenArsenal.Presentacion.Sonido;
using OpenArsenal.Presentacion.Tests.Widgets;
using OpenArsenal.Presentacion.Widgets;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Pantallas;

/// <summary>Banco «Carpetas del HUD (opciones, música, ayuda, Display Size)»: cada sección es la prueba de una pieza de la pantalla contra el exe (casos volcados de diferencial/ y herramientas/*-exe.py, citados en la sección).</summary>
public static class CarpetasTests
{
	/// <summary>La ayuda contra el exe: Widgets/datos/ayuda.json lo vuelca herramientas/widgets-exe.py ayuda (FUN_00475e0e con páginas .ash al
	/// azar, abierta al principio o al final, 70 cuadros con dibujo y sonidos, las flechas de página y el cerrar pulsados y una segunda apertura).</summary>
	public class AyudaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "ayuda.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
		static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

		sealed class Grabador : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add($"h {x0} {y} {x1} {c}");
			public void Vertical(int x, int y0, int y1, uint c) => Ops.Add($"v {x} {y0} {y1} {c}");
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r {x0} {y0} {x1} {y1} {c}");
			public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add($"f {x0} {y0} {x1} {y1}");
			public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add($"x {x} {y} {f} {c} {m}");
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add($"b {x} {y} {t} {c} {m} {f}");
			public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"t {x} {y} {t} {f} {c} {a}");
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"p 2 {i} {x} {y} {m}");
		}

		sealed class Ayudas : IAyuda
		{
			public IReadOnlyList<string> Paginas { get; set; }
			public Dictionary<string, byte[]> Archivos;
			public string[] Textos;
			public bool AbrirAlFinal { get; set; }
			public byte[] Archivo(string nombre) => Archivos[nombre];
			public string Texto(int id) => Textos[id];
		}

		/// <summary>La ayuda abre en su primera o última página, entra deslizándose, dibuja los elementos de cada .ash (sprites, sprites del ratón y
		/// textos partidos con su fuente y su color), sus flechas cambian de página hasta los extremos, el botón la cierra (y al volver se borra) y abrirla otra vez no
		/// duplica el panel, como el exe.</summary>
		[ConRecursosFact]
		public void LaAyudaEsComoLaDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			var textos = Datos.GetProperty("textos").EnumerateArray().Select(t => t.GetString()).ToArray();
			int cambios = 0, cierres = 0, textosDibujados = 0, reaperturas = 0, borrados = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var g = c.GetProperty("datos");
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], GrisOscuro = 0x777, Fuentes = fuentes, Animar = true };
				ui.Texto = id => $"T{id}";
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var d = new Ayudas
				{
					Paginas = g.GetProperty("paginas").EnumerateArray().Select(p => p.GetString()).ToList(), Textos = textos,
					Archivos = g.GetProperty("archivos").EnumerateObject().ToDictionary(p => p.Name, p => Ints(p.Value).Select(v => (byte)v).ToArray()),
					AbrirAlFinal = g.GetProperty("final").GetInt32() != 0,
				};
				var pulsas = g.GetProperty("pulsas").EnumerateArray().Select(Ints).ToList();
				PantallaAyuda.Abrir(ui, d);
				int j = 0;
				foreach (var q in c.GetProperty("cuadros").EnumerateArray())
				{
					string donde = $"caso {k} cuadro {j}";
					ui.Sonidos.Clear();
					if (j == 5 && g.GetProperty("reabrir").GetInt32() != 0) { PantallaAyuda.Abrir(ui, d); reaperturas++; }
					foreach (var pl in pulsas.Where(x => x[0] == j))
					{
						if (raiz.Hijos.Cuenta == 0) continue;
						var panel = (Panel)raiz.Hijos.Valores().First();
						var h = panel.Hijos.Valores().FirstOrDefault(x => x.Id == pl[1] && (x.Estado & 0x10) == 0);
						if (h == null) continue;
						int antes = ((HelpPanel)panel).Indice;
						h.Accion();
						if (((HelpPanel)panel).Indice != antes) cambios++;
						if (pl[1] == 0x27) cierres++;
					}
					var p = new Grabador();
					raiz.Dibujar(p);
					var ed = q.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(q.GetProperty("sonidos").EnumerateArray().Select(Ints).Select(v => (v[0], v[1])), ui.Sonidos.Select(t => ((int)t.Id, t.X)));
					Assert.Equal(q.GetProperty("nodos").GetInt32(), raiz.Hijos.Cuenta);
					var ep = q.GetProperty("panel");
					if (ep.ValueKind == JsonValueKind.Null) Assert.Equal(0, raiz.Hijos.Cuenta);
					else
					{
						var hp = (HelpPanel)raiz.Hijos.Valores().First();
						Assert.Equal($"{ep[0]} {ep[1]} {ep[2]} {string.Join(",", ep[3].EnumerateArray().Select(x => $"{x[0]}:{x[1]}"))}",
							$"{hp.Indice} {hp.Estado} {hp.X0} {string.Join(",", hp.Hijos.Valores().Select(x => $"{x.Id}:{x.Estado}"))}");
					}
					textosDibujados += p.Ops.Count(o => o.StartsWith("t "));
					if (j > 0 && raiz.Hijos.Cuenta == 0 && cierres > 0) borrados++;
					j++;
				}
				k++;
			}
			Assert.True(cambios > 10 && cierres > 3 && textosDibujados > 100 && reaperturas > 5 && borrados > 10,
				$"sin ejercer: {cambios} cambios de página, {cierres} cierres, {textosDibujados} textos, {reaperturas} reaperturas, {borrados} cuadros tras borrarse");
		}
	}

	/// <summary>Acciones de opciones contra el exe: Widgets/datos/opciones.json lo vuelca herramientas/widgets-exe.py opciones (FUN_00474df5,
	/// FUN_00474e27, FUN_00474f43, FUN_004751f5, FUN_0047520c, FUN_0047524c, FUN_0047526f, FUN_00409648 en Unicorn): la configuración antes y después,
	/// los volúmenes de los canales 7 (voz) y 8 (rocola) y lo que llaman fuera (guardar, los comandos de velocidad, servicios y reparación, línea de Windows, detener la rocola,
	/// sonido, voz a la cola, hundir o levantar el interruptor 0x1b).</summary>
	public class OpcionesTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "opciones.json"))).RootElement;
		static readonly Fuentes LasFuentes = Fuentes.Cargar(Recursos.ArsFonts());

		sealed class Config : IOpcionesSonido
		{
			public readonly List<string> Log = new();
			public byte Velocidad { get; set; }
			public ushort OpcionesPartida { get; set; }
			public byte Sonido { get; set; }
			public byte Opciones3601 { get; set; }
			public byte VolumenLinea0 { get; set; }
			public byte VolumenLinea1 { get; set; }
			public byte VolumenMusica { get; set; }
			public byte Reparacion { get; set; }
			public bool Perspectiva { get; set; }
			public bool Bloqueado { get; set; }
			public bool MinimapaReiniciado;
			public int Rocola = 0x55;
			public void Guardar() => Log.Add("guardar");
			public void EnviarVelocidad() => Log.Add("velocidad");
			public void EnviarServicios() => Log.Add("servicios");
			public void EnviarReparacion() => Log.Add("reparacion");
			public void ReiniciarMinimapa() => MinimapaReiniciado = true;
			public void LineaWindows(byte linea, byte volumen) => Log.Add($"linea {linea} {volumen}");
			public void VolumenRocola(int volumen) => Rocola = volumen;
			public void DetenerRocola() => Log.Add("detener");
		}

		[ConRecursosFact]
		public void LasOpcionesCambianComoEnElExe()
		{
			var porAccion = new Dictionary<string, int>();
			foreach (var c in Datos.EnumerateArray())
			{
				var a = c.GetProperty("antes");
				int A(string n) => a.GetProperty(n).GetInt32();
				var d = new Config { Velocidad = (byte)A("velocidad"), Sonido = (byte)A("sonido"), Opciones3601 = (byte)A("op3601"),
					VolumenLinea0 = (byte)A("linea0"), VolumenLinea1 = (byte)A("linea1"), VolumenMusica = (byte)A("musica"),
					Reparacion = (byte)A("reparacion"), Perspectiva = A("perspectiva") != 0, OpcionesPartida = (ushort)A("partida"), Bloqueado = c.GetProperty("bloqueado").GetInt32() != 0 };
				var m = new Mezclador { Silencio = A("silencio") != 0, VolumenVoz = (byte)A("voz"), VolumenEfectos = (byte)A("efectos") };
				m.Sonido = id => { d.Log.Add($"sonido {id}"); return new SonidoSbk { Prioridad = 0x80, Largo = 10, Datos = new byte[20] }; };
				foreach (var k in m.Canales) { k.VolI = 0x55; k.VolD = 0x55; }
				var ui = new Interfaz { Mezclador = m, Verde = 0x11aa22, Rojo = 0x33bb44, Texto = id => $"T{id}", Fuentes = LasFuentes };   // colores de prueba del arnés
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var lista = new Panel(ui, 0x23, 0, 0, 100, 100, 0, 10, 11, 12, 6);
				raiz.Agregar(lista);
				string accion = c.GetProperty("accion").GetString()!;
				var exe = c.GetProperty("llamadas").EnumerateArray().Select(l => string.Join(" ", l.EnumerateArray().Select(x => x.ToString()))).ToList();
				DrawerToggle t = null;
				if (c.GetProperty("hay").GetInt32() != 0)
				{
					var (cid, ctx) = accion switch { "perspectiva" => ((ushort)0xc2, (ushort)0x408), "3601b2" => ((ushort)0x29, (ushort)0x2ee), _ => ((ushort)0x32, (ushort)0x1b) };
					t = new DrawerToggle(ui, cid, 0xf, ctx, null, false);
					t.Estado = (ushort)(exe.Contains("hundir") ? t.Estado & ~0x20 : t.Estado | 0x20);  // al revés de lo que el exe deja
					raiz.Agregar(t);
				}
				int v = c.GetProperty("valor").GetInt32();
				switch (accion)
				{
					case "velocidad+": Opciones.Velocidad(d, true); break;
					case "velocidad-": Opciones.Velocidad(d, false); break;
					case "sonido": Opciones.AlternarSonido(ui, d); break;
					case "op3601": Opciones.Alternar3601(d); break;
					case "linea0": Opciones.VolumenLinea0(d, (byte)v); break;
					case "linea1": Opciones.VolumenLinea1(ui, d, (byte)v); break;
					case "musica": Opciones.VolumenMusica(m, d, v); break;
					case "voz": Opciones.VolumenVoz(m, v); break;
					case "radio-vel": Opciones.VelocidadDesdeRadio(d, (ushort)c.GetProperty("radio").GetInt32()); break;
					case "perspectiva": Opciones.Perspectiva(ui, d); break;
					case "3601b2": Opciones.Alternar3601Bit2(ui, d, 0x7777); break;
					case "reparacion": Opciones.Reparacion(d, (ushort)c.GetProperty("radio").GetInt32()); break;
					case "efectos": Opciones.VolumenEfectos(m, v); break;
					case "minimapa2": Opciones.AlternarMinimapa(d, 2); break;
					case "minimapa8": Opciones.AlternarMinimapa(d, 8); break;
					case "rangos": Opciones.Rangos(d, (v & 1) != 0); break;
				}
				if (m.Voces.Count > 0) d.Log.AddRange(m.Voces.Select(x => $"voz {x}"));
				// las llamadas fuera de la presentación, en orden; el sonido de prueba el mezclador lo calla a volumen ≤ 4 (MezcladorTests)
				var esperado = exe.Where(l => !l.StartsWith("buscar") && l != "hundir" && l != "levantar" && !l.StartsWith("historial") && !l.StartsWith("mensaje")
					&& !l.StartsWith("aviso") && !(l.StartsWith("efecto") && m.VolumenEfectos <= 4)).Select(l => l.Replace("efecto", "sonido")).ToList();
				var exeTexto = exe.Where(l => l.StartsWith("historial") || l.StartsWith("mensaje") || l.StartsWith("aviso")).ToList();
				var remTexto = new List<string>();
				if (ui.Historial.Elementos.Count > 0) remTexto.Add($"historial {ui.Historial.Elementos[0]}");
				foreach (var mo in lista.Hijos.Valores().OfType<MessageObj>()) remTexto.Add($"mensaje {mo.Mensaje} {mo.Color}");
				if (ui.BuscarId(0xcf) is OkPanel ok) remTexto.Add($"aviso {ok.Hijos.Valores().OfType<TextBox>().First().Cortado.TrimEnd((char)0).Replace((char)13, (char)32).Trim()}");
				Assert.True(exeTexto.SequenceEqual(remTexto), $"{accion}: textos exe [{string.Join(", ", exeTexto)}] · remake [{string.Join(", ", remTexto)}]");
				Assert.True(esperado.SequenceEqual(d.Log), $"{accion}: exe [{string.Join(", ", esperado)}] · remake [{string.Join(", ", d.Log)}]");
				if (t != null && accion is "sonido" or "perspectiva" or "3601b2" && !d.Bloqueado)
					Assert.Equal(exe.Contains("hundir"), (t.Estado & 0x20) != 0);
				var dd = c.GetProperty("despues");
				int D(string n) => dd.GetProperty(n).GetInt32();
				Assert.Equal((D("velocidad"), D("sonido"), D("op3601"), D("linea0"), D("linea1"), D("musica"), D("voz")),
					((int)d.Velocidad, (int)d.Sonido, (int)d.Opciones3601, (int)d.VolumenLinea0, (int)d.VolumenLinea1, (int)d.VolumenMusica, (int)m.VolumenVoz));
				Assert.Equal((D("efectos"), D("reparacion"), D("perspectiva") != 0), ((int)m.VolumenEfectos, (int)d.Reparacion, d.Perspectiva));
				Assert.Equal(D("partida"), (int)d.OpcionesPartida);
				Assert.Equal(D("minimapa") == 0 && A("minimapa") != 0, d.MinimapaReiniciado && A("minimapa") != 0);
				var can = c.GetProperty("canales");
				for (int ch = 0; ch < 8; ch++)
					if (m.Canales[ch].Id == 0)   // el canal donde suena la prueba lo maneja el mezclador (en el exe, enganchado)
						Assert.Equal((can[ch][0].GetInt32(), can[ch][1].GetInt32()), (m.Canales[ch].VolI, m.Canales[ch].VolD));
				Assert.Equal((can[8][0].GetInt32(), can[8][1].GetInt32()), (d.Rocola, d.Rocola));
				porAccion[accion] = porAccion.GetValueOrDefault(accion) + 1;
			}
			Assert.Equal(16, porAccion.Count);
		}
	}

	/// <summary>Potenciómetros contra el exe: Widgets/datos/pot.json lo vuelca herramientas/widgets-exe.py pot (FUN_0047917a con valores,
	/// topes, tamaños y banderas al azar, y cuadros con el ratón que pasan por FUN_00479403, FUN_004793aa y el dibujo FUN_0047922a).</summary>
	public class PotTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "pot.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
		static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

		sealed class Grabador : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add($"h {x0} {y} {x1} {c}");
			public void Vertical(int x, int y0, int y1, uint c) => Ops.Add($"v {x} {y0} {y1} {c}");
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r {x0} {y0} {x1} {y1} {c}");
			public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add($"f {x0} {y0} {x1} {y1}");
			public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add($"t {x} {y} {t} {f} {c} {m}");
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add($"b {x} {y} {t} {c} {m} {f}");
			public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a}");
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"raton {i} {x} {y} {m}");
		}

		/// <summary>El potenciómetro acota su valor y tope al crearse, sigue al ratón con el botón (pulsa, ajusta el valor, avisa y pone
		/// la ayuda «n/100», suelta), sale con el ratón fuera u oculto, y se dibuja con su barra, rótulo a su lado y cursor como el exe.</summary>
		[Fact]
		public void LosPotenciometrosSonComoLosDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int avisos = 0, verticales = 0, horizontales = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4] };
				ui.Texto = id => $"T{id}";
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var a = Ints(c.GetProperty("args"));
				var valores = new List<int>();
				var q = new PotObj(ui, (ushort)a[0], (short)a[1], (short)a[2], (short)a[3], (short)a[4], a[5], a[6], (ushort)a[7], (ushort)a[8], (ushort)a[9],
					a[10] != 0 ? valores.Add : null, (byte)a[11]);
				Assert.Equal(Ints(c.GetProperty("creado")), new[] { q.Valor, q.Tope, q.Largo, q.Vertical ? 1 : 0, q.Estado, q.Estilo });
				if (q.Vertical) verticales++; else horizontales++;
				foreach (var f in c.GetProperty("cuadros").EnumerateArray())
				{
					var r = Ints(f.GetProperty("raton"));
					ui.Raton.X = (short)r[0]; ui.Raton.Y = (short)r[1]; ui.Raton.Palabra = (ushort)r[2];
					q.Estado = (ushort)f.GetProperty("estadoAntes").GetInt32();
					traza.Clear(); valores.Clear(); ui.AyudasTexto.Clear(); ui.Sonidos.Clear();
					var p = new Grabador();
					q.ProcesarRaton();
					q.Dibujar(p);
					var esperado = f.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(Ints(f.GetProperty("valores")), valores.ToArray());
					Assert.Equal(f.GetProperty("ayudas").EnumerateArray().Select(x => x.GetString()), ui.AyudasTexto);
					Assert.Equal(f.GetProperty("valor").GetInt32(), q.Valor);
					Assert.Equal(f.GetProperty("estado").GetInt32(), q.Estado);
					Assert.Equal(f.GetProperty("sonidos").EnumerateArray().Select(Ints).Select(x => $"{x[0]} {x[1]}"), ui.Sonidos.Select(s => $"{s.Item1} {s.Item2}"));
					avisos += valores.Count;
				}
				k++;
			}
			Assert.True(avisos > 50 && verticales > 10 && horizontales > 10, $"sin ejercer: {avisos} avisos, {verticales} verticales, {horizontales} horizontales");
		}
	}

	/// <summary>Panel «Display Size» contra el exe: Widgets/datos/video.json lo vuelca herramientas/widgets-exe.py video (FUN_00479507 sobre
	/// listas de modos al azar y la resolución vigente, y cuadros que pulsan, sueltan o accionan un modo y dibujan el panel).</summary>
	public class VideoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "video.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
		static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

		sealed class Grabador : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add($"h {x0} {y} {x1} {c}");
			public void Vertical(int x, int y0, int y1, uint c) => Ops.Add($"v {x} {y0} {y1} {c}");
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r {x0} {y0} {x1} {y1} {c}");
			public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add($"f {x0} {y0} {x1} {y1}");
			public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add($"t {x} {y} {t} {f} {c} {m}");
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add($"b {x} {y} {t} {c} {m} {f}");
			public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a}");
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"raton {i} {x} {y} {m}");
		}

		/// <summary>El panel arma una resolución por modo, hundida la vigente, con la lista y sus flechas como el exe; elegir una levanta a
		/// las demás; accionarla llama a la función del modo; cada resolución se dibuja con su casilla y «ancho x alto», roja si no está
		/// disponible.</summary>
		[Fact]
		public void ElPanelDeResolucionesEsComoElDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int rojos = 0, hundidos = 0, acciones = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Granate = 0x888, Crema = 0xddd, Rojo = 0x999, Animar = false };
				var vig = Ints(c.GetProperty("vigente"));
				ui.AnchoPantalla = (short)vig[0]; ui.AltoPantalla = (short)vig[1];
				var modos = c.GetProperty("modos").EnumerateArray().Select(m => { var a = Ints(m); return new ModoVideo { Ancho = (short)a[0], Alto = (short)a[1], Disponible = a[2] != 0 }; }).ToList();
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				int llamadas = 0;
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				var v = new VideoResPanel(ui, 0x126, modos, b => llamadas++);
				raiz.Agregar(v);
				var botones = v.Lista.Hijos.Valores().Cast<VideoResBtn>().ToList();
				var todos = new List<Win> { v, v.Lista }; todos.AddRange(botones); todos.AddRange(v.Hijos.Valores().Skip(1));
				foreach (var (e, w) in c.GetProperty("creado").EnumerateArray().Zip(todos))
				{
					Assert.Equal(e.GetProperty("estado").GetInt32(), w.Estado);
					Assert.Equal(Ints(e.GetProperty("rect")), new int[] { w.X0, w.Y0, w.X1, w.Y1 });
				}
				foreach (var f in c.GetProperty("cuadros").EnumerateArray())
				{
					int acc = f.GetProperty("accion").GetInt32();
					var b = botones[f.GetProperty("cual").GetInt32()];
					llamadas = 0;
					if (acc == 0xf0) b.Soltar(); else if (acc == 0xe4) b.Pulsar(); else if (acc == 0xf4) b.Accion();
					Assert.Equal(f.GetProperty("acciones").GetInt32(), llamadas);
					acciones += llamadas;
					foreach (var (r, w) in Ints(f.GetProperty("resaltados")).Zip(botones)) w.Estado = (ushort)((w.Estado & ~4) | r);
					traza.Clear();
					var p = new Grabador();
					v.Dibujar(p);
					var esperado = f.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(Ints(f.GetProperty("estados")), botones.Select(w => (int)w.Estado).ToArray());
					rojos += p.Ops.Count(o => o.StartsWith("c ") && o.Contains($" {0x999} "));
					hundidos += botones.Count(w => (w.Estado & 0x20) != 0);
				}
				k++;
			}
			Assert.True(rojos > 50 && hundidos > 50 && acciones > 10, $"sin ejercer: {rojos} rojos, {hundidos} hundidos, {acciones} acciones");
		}
	}
}
