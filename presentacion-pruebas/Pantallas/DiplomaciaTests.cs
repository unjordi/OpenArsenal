using OpenArsenal.Presentacion.Tests.Widgets;
using OpenArsenal.Presentacion.Widgets;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Pantallas;

/// <summary>Banco «Ventana de diplomacia»: cada sección es la prueba de una pieza de la pantalla contra el exe (casos volcados de diferencial/ y herramientas/*-exe.py, citados en la sección).</summary>
public static class DiplomaciaTests
{
	/// <summary>La ventana de diplomacia contra el exe: Widgets/datos/diplomacia.json lo vuelca herramientas/widgets-exe.py diplomacia
	/// (paneles de mensaje de cada tipo y compositores de cada botón sobre campamentos al azar, 40 cuadros con vslots y dibujo y dos
	/// pulsaciones, un hijo bajo el ratón y cuentas cortas).</summary>
	public class DiplomaciaWidgetsTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "diplomacia.json"))).RootElement;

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
			public void SpritePaquete(int b, int i, int x, int y, byte m) => Ops.Add($"p {b} {i} {x} {y} {m}");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a}");
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"raton {i} {x} {y} {m}");
		}

		sealed class Diplo : IDiplomaciaPanel
		{
			public byte[][] Camps;
			public byte[] ColoresCamp;
			public Interfaz Ui;
			public byte Local { get; set; }
			public Panel Vista { get; set; }
			public readonly Queue<JsonElement> Respuestas = new();
			public readonly List<string> Llamadas = new();
			public byte Campamento(int j, int o) => Camps[j][o];
			public uint Recurso(int o) => System.BitConverter.ToUInt32(Camps[Local], o);
			public string Nombre(int j) => $"camp{j}";
			public string Jefe(int j) => $"jefe{j}";
			public bool Contacto(int j) => Camps[Local][0x40 + j] != 0;
			public bool Fuera(int j) => (Camps[j][0x4c] >> 2 & 1) != 0;
			int Responder(string nombre, int j)
			{
				var r = Respuestas.Dequeue();
				Assert.Equal(nombre, r[0].GetString());
				Assert.Equal(Local, r[1].GetInt32());
				Assert.Equal(j, r[2].GetInt32());
				return r[3].GetInt32();
			}
			public bool Filtro(byte l, byte j) => Responder("filtro", j) != 0;
			public bool Enemigo(int j) => Responder("enemigo", j) != 0;
			public int Disponible(int j) => Responder("disponible", j);
			public uint ColorCampamento(int j, int tono) => (uint)ColoresCamp[System.Math.Min(j, 8)] + (uint)tono;
			public string Consejo(uint f, int j) { Llamadas.Add($"{(f == 0x00413ac3 ? "consejoA" : "consejoB")} {j}"); return $"Consejo 8 sobre {j}"; }
			public void Enviar(byte a, ushort titulo) => Llamadas.Add($"enviar {Local} {a} 255 {titulo} {Ui.Texto(0x193)}");
			public System.Action Funcion(uint f) => () => Llamadas.Add($"accion {f}");
		}

		static string Arbol(Win w)
		{
			var s = $"{w.Nombre()} {w.Id} {w.Estado} {w.Estilo} {w.Ayuda} {w.X0} {w.Y0} {w.X1} {w.Y1}";
			if (w is MailPanel m)
				s += $" [{m.A} {m.B} {m.C} {m.Titulo} {m.YTexto} {m.Cuenta} {m.Cuerpo}] (" + string.Join(", ", m.Hijos.Valores().Select(Arbol)) + ")";
			return s;
		}

		static string Arbol(JsonElement e)
		{
			var a = e.EnumerateArray().ToList();
			var s = string.Join(" ", a.Take(9).Select(v => v.ToString()));
			if (a.Count > 9)
				s += $" [{string.Join(" ", a[9].EnumerateArray().Select(v => v.ToString()))}] (" + string.Join(", ", a[10].EnumerateArray().Select(Arbol)) + ")";
			return s;
		}

		static void Igual(IEnumerable<string> exe, IEnumerable<string> rem, string donde)
		{
			var a = exe.ToList(); var b = rem.ToList();
			Assert.True(a.SequenceEqual(b), $"{donde}:\n exe {string.Join("\n     ", a)}\n rem {string.Join("\n     ", b)}");
		}

		static IEnumerable<string> Llamadas(JsonElement l) => l.EnumerateArray()
			.Where(x => x[0].GetString() is "enviar" or "accion" or "consejoA" or "consejoB")
			.Select(x => string.Join(" ", x.EnumerateArray().Select(v => v.ToString())));

		/// <summary>El panel de un mensaje y el compositor se arman con sus botones, banderas, cantidades y recursos como en el exe, entran
		/// deslizándose con su sonido, se dibujan igual (retratos, título, texto partido, cuenta, banderas con su rótulo), las pulsaciones
		/// eligen campamento, cantidad o recurso, abren el consejo o lanzan su acción, y al acabar la cuenta se manda el mensaje.</summary>
		[ConRecursosFact]
		public void LaVentanaDeDiplomaciaEsComoLaDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var r = Ints(Datos.GetProperty("rojos")).Select(v => (uint)v).ToArray();
			var cc = Ints(Datos.GetProperty("colorCampamento")).Select(v => (byte)v).ToArray();
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			int mails = 0, deals = 0, pulsos = 0, envios = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var g = c.GetProperty("datos");
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], RojoClaro = r[0], RojoOscuro = r[1],
					Granate = r[2], Rojo = r[3], Amarillo = 0xaaa, Fuentes = fuentes, Animar = true, Intermitencia5e = g.GetProperty("parpadeo").GetInt32() != 0 };
				ui.Texto = id => $"T{id}";
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var vista = new Panel(ui, 0x50, 0, 0, 640, 480, 0, 1, 2, 3, 6);
				raiz.Agregar(vista);
				var d = new Diplo { Camps = c.GetProperty("campamentos").EnumerateArray().Select(x => Ints(x).Select(v => (byte)v).ToArray()).ToArray(),
					ColoresCamp = cc, Ui = ui, Local = (byte)g.GetProperty("local").GetInt32(), Vista = vista };
				foreach (var l in c.GetProperty("llamadasCrear").EnumerateArray()) if (l[0].GetString() is "filtro" or "enemigo" or "disponible") d.Respuestas.Enqueue(l);
				var creado = c.GetProperty("creado").EnumerateArray().ToList();
				if (g.GetProperty("previo").GetInt32() != 0)
					new MailPanel(ui, d, 0, (byte)creado.Last()[9][0].GetInt32(), d.Local, 0xff, 0x17d, "previo");
				string texto = g.GetProperty("texto").GetString();
				MailPanel obj;
				if (g.GetProperty("modo").GetString() == "mail")
				{
					obj = new MailPanel(ui, d, (byte)g.GetProperty("tipo").GetInt32(), (byte)g.GetProperty("a").GetInt32(), (byte)g.GetProperty("b").GetInt32(),
						(byte)g.GetProperty("c").GetInt32(), (ushort)g.GetProperty("titulo").GetInt32(), texto);
					mails++;
				}
				else { obj = new DealPanel(ui, d, (ushort)g.GetProperty("titulo").GetInt32(), texto, d.Filtro); deals++; }
				Assert.Empty(d.Respuestas);
				Assert.Equal(Llamadas(c.GetProperty("llamadasCrear")), d.Llamadas);
				if (g.GetProperty("cuentaCorta").GetBoolean()) obj.Cuenta = (short)g.GetProperty("cuenta").GetInt32();
				Igual(creado.Select(Arbol), vista.Hijos.Valores().Select(Arbol), $"caso {k} creado");
				int j = 0;
				Win primera = null;
				foreach (var q in c.GetProperty("cuadros").EnumerateArray())
				{
					string donde = $"caso {k} cuadro {j}";
					foreach (var l in q.GetProperty("llamadas").EnumerateArray()) if (l[0].GetString() is "filtro" or "enemigo" or "disponible") d.Respuestas.Enqueue(l);
					d.Llamadas.Clear(); ui.Sonidos.Clear();
					if (j is 12 or 20)
					{
						var hijos = obj.Hijos.Valores().Where(h => (h.Estado & 0x10) == 0).ToList();
						if (j == 12 && g.GetProperty("pulsa").GetDouble() < 0.5 && hijos.Any(h => h is FlagColorBtn { Segunda: false }))
							hijos = hijos.Where(h => h is FlagColorBtn { Segunda: false }).ToList();
						if (hijos.Count > 0)
						{
							var h = hijos[(int)(g.GetProperty(j == 12 ? "pulsa" : "pulsa2").GetDouble() * hijos.Count)];
							if (j == 12) primera = h;
							else if (primera is FlagColorBtn f1 && hijos.FirstOrDefault(x => x != primera && x is FlagColorBtn f2 && f2.Campamento == f1.Campamento) is Win otra)
								h = otra;
							ui.Capturado = h;
							h.Accion();
							pulsos++;
						}
					}
					if (j == 25)
					{
						var hijos = obj.Hijos.Valores().ToList();
						if (hijos.Count > 0) hijos[^1].Estado |= 4;
					}
					var p = new Grabador();
					raiz.Dibujar(p);
					var ed = q.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(Llamadas(q.GetProperty("llamadas")), d.Llamadas);
					Assert.Equal(q.GetProperty("sonidos").EnumerateArray().Select(Ints).Select(v => (v[0], v[1])), ui.Sonidos.Select(t => ((int)t.Id, t.X)));
					Igual(q.GetProperty("vista").EnumerateArray().Select(Arbol), vista.Hijos.Valores().Select(Arbol), $"{donde}: vista");
					Assert.Empty(d.Respuestas);
					envios += d.Llamadas.Count(l => l.StartsWith("enviar"));
					j++;
				}
				k++;
			}
			Assert.True(mails > 10 && deals > 10 && pulsos > 20 && envios > 2, $"sin ejercer: {mails} paneles, {deals} compositores, {pulsos} pulsaciones, {envios} envíos");
		}
	}
}
