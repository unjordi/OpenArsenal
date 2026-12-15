using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Presentacion.Tests.Widgets;
using OpenArsenal.Presentacion.Widgets;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Pantallas;

/// <summary>Banco «Perfiles y alta»: cada sección es la prueba de una pieza de la pantalla contra el exe (casos volcados de diferencial/ y herramientas/*-exe.py, citados en la sección).</summary>
public static class PerfilesTests
{
	/// <summary>La pantalla de perfiles contra el exe: Widgets/datos/perfiles.json lo vuelca herramientas/widgets-exe.py perfiles
	/// (FUN_004603c2 con perfiles al azar, la transición FUN_0043f575 → FUN_00460320 cuadro a cuadro, el elevador movido por su 0xb8 y
	/// desactivado, el tubo y el candado activados y una cápsula pulsada).</summary>
	public class PerfilesWidgetsTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "perfiles.json"))).RootElement;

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

		sealed class Pantalla : IPantallaPerfiles
		{
			public IReadOnlyList<string> Perfiles { get; set; }
			public bool SinRocola { get; set; }
			public bool ConNuevo { get; set; }
			public readonly Dictionary<System.Action, uint> Funciones = new();
			public System.Action Funcion(uint f) { System.Action a = () => { }; Funciones[a] = f; return a; }
			public readonly List<string> Audios = new();
			public void Audio(uint f, params int[] args) => Audios.Add(string.Join(" ", new[] { (int)f }.Concat(args)));
			public uint Espera { get; set; }
			public bool EsperaActiva { set { } }
			ushort voz;
			/// <summary>FUN_0045cf10 deja la espera y luego la voz: se anota como la llamada que engancha el exe.</summary>
			public ushort Voz { get => voz; set { voz = value; Audios.Add($"{0x45cf10} {value} {Espera}"); } }
			public OpenArsenal.Logica.Puntuacion.PerfilApf Perfil { get; } = new();
			public void CopiarEntrada(int entrada) { }
			public string Configuracion { set { } }
			public IReadOnlyList<string> Naciones => System.Array.Empty<string>();
			public string NombreDe(byte n, ushort i) => "";
			public ushort SortearNombre(byte n) => 0;
		}

		static string Arbol(Win w)
		{
			var s = $"{w.Nombre()} {w.Id} {w.Estado} {w.Estilo} [{w.X0} {w.Y0} {w.X1} {w.Y1}]";
			if (w is Panel pa)
				s += " (" + string.Join(", ", pa.Hijos.Valores().Select(Arbol)) + ")";
			return s;
		}

		static string Arbol(JsonElement e)
		{
			var r = Ints(e.GetProperty("rect"));
			var s = $"{e.GetProperty("nombre").GetString()} {e.GetProperty("id").GetInt32()} {e.GetProperty("estado").GetInt32()} {e.GetProperty("estilo").GetInt32()} [{r[0]} {r[1]} {r[2]} {r[3]}]";
			if (e.TryGetProperty("hijos", out var h)) s += " (" + string.Join(", ", h.EnumerateArray().Select(Arbol)) + ")";
			return s;
		}

		static int Posicion(Panel p)
		{
			if (p.Hijos.Cursor == p.Hijos.Inicio) return -1;
			if (p.Hijos.Cursor == p.Hijos.Fin) return -2;
			int i = 0;
			for (var n = p.Hijos.Inicio.Sig; n != p.Hijos.Fin; n = n.Sig, i++) if (n == p.Hijos.Cursor) return i;
			return -3;
		}

		/// <summary>La pantalla arma el tubo, la máquina con su ventana de información y su candado, el elevador con «nuevo perfil» y una
		/// cápsula por perfil, y sus flechas como el exe; la transición la abre cuadro a cuadro con el mismo dibujo, las mismas vslots y las
		/// mismas posiciones (el tubo que entra, el candado que se abre, el elevador que se detiene), con la rocola las flechas pasan a mover el elevador y suena la música; la cápsula pulsada toma el id 0x83 y
		/// pasa a cargar el perfil.</summary>
		[ConRecursosFact]
		public void LaPantallaDePerfilesEsComoLaDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			int abiertas = 0, conMusica = 0, movidas = 0, capsulas = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Animar = true, Fuentes = fuentes };
				ui.Texto = id => $"T{id} texto de prueba largo para cortar en lineas {id}";
				var g = c.GetProperty("datos");
				var d = new Pantalla
				{
					Perfiles = g.GetProperty("perfiles").EnumerateArray().Select(n => System.Text.Encoding.Latin1.GetString(Ints(n).Select(b => (byte)b).ToArray())).ToList(),
					SinRocola = g.GetProperty("sinRocola").GetInt32() != 0, ConNuevo = g.GetProperty("conNuevo").GetInt32() != 0,
				};
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				PantallaPerfiles.Armar(ui, d);
				Assert.Equal(c.GetProperty("creado").EnumerateArray().Select(Arbol), raiz.Hijos.Valores().Select(Arbol));
				Assert.Equal(c.GetProperty("cursor").GetInt32(), Posicion(raiz));
				var siguiente = ui.Transicion.Siguiente;
				uint Man() => AltaPerfil.FuncionDe(ui.Manejador) is var a && a != 0 ? a
					: d.Funciones.TryGetValue(ui.Manejador, out var f) ? f : ui.Manejador == siguiente ? 0x460320u : 0x43f575u;
				var traza = new List<string>();
				int j = 0;
				foreach (var q in c.GetProperty("cuadros").EnumerateArray())
				{
					string donde = $"caso {k} cuadro {j}";
					traza.Clear();
					ui.Traza = (id, s) => traza.Add($"{id}:{s}");
					if (!d.Funciones.ContainsKey(ui.Manejador) && AltaPerfil.FuncionDe(ui.Manejador) == 0) ui.Manejador();
					if (j == 40) { ((Win)raiz.Hijos.Valores().ElementAt(2)).DireccionB8(c.GetProperty("b8").GetInt32()); movidas += c.GetProperty("b8").GetInt32() != 0 ? 1 : 0; }
					if (j == 20) raiz.Hijos.Valores().ElementAt(0).Activar();
					if (j == 45) ((Panel)raiz.Hijos.Valores().ElementAt(1)).Hijos.Valores().Last().Activar();
					if (j == 52) raiz.Hijos.Valores().ElementAt(2).Desactivar();
					var p = new Grabador();
					raiz.Dibujar(p);
					ui.Traza = null;
					Assert.True(q.GetProperty("man").GetInt32() == Man(), $"{donde}: manejador {q.GetProperty("man").GetInt32():x} / {Man():x}");
					Assert.True(q.GetProperty("t").GetInt32() == ui.Transicion.Actual, $"{donde}: id de la transición");
					var ed = q.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(q.GetProperty("raiz").EnumerateArray().Select(r => string.Join(" ", Ints(r))), raiz.Hijos.Valores().Select(h => $"{h.Id} {h.Estado} {h.X0} {h.Y0}"));
					j++;
				}
				if (Man() != 0x43f575) abiertas++;
				Assert.Equal(c.GetProperty("final").EnumerateArray().Select(Arbol), raiz.Hijos.Valores().Select(Arbol));
				var lift = (Panel)raiz.Hijos.Valores().ElementAt(2);
				var caps = lift.Hijos.Valores().SelectMany(r => ((Panel)r).Hijos.Valores()).ToList();
				if (c.TryGetProperty("pulsada", out var pu))
				{
					var e = Ints(pu);
					var cap = caps[e[0]];
					cap.Accion();
					Assert.Equal(e[1], cap.Id);
					Assert.Equal(e[2], (int)Man());
					capsulas++;
				}
				var ea = c.GetProperty("audio").EnumerateArray().Select(a => string.Join(" ", Ints(a))).ToList();
				Assert.True(ea.SequenceEqual(d.Audios), $"caso {k}: audio\n exe [{string.Join(",", ea)}]\n rem [{string.Join(",", d.Audios)}]");
				if (d.Audios.Count > 2) conMusica++;
				k++;
			}
			Assert.True(abiertas > 3 && conMusica > 2 && movidas > 3 && capsulas > 5, $"sin ejercer: {abiertas} abiertas, {conMusica} con música, {movidas} movidas, {capsulas} cápsulas");
		}

		static void CompararSalida(string salida, Interfaz ui, System.Collections.Generic.IReadOnlyDictionary<System.Action, uint> funciones)
		{
			var s = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "destinos-salidas.json"))).RootElement.GetProperty("salidas")
				.EnumerateArray().First(x => x.GetProperty("salida").GetString() == salida).GetProperty("llamadas")[0];
			var e = s.EnumerateArray().Select(v => (long)v.GetInt64()).ToArray();   // FUN_0043f615: desde, hasta, modo, pantalla siguiente
			Assert.Equal(new long[] { e[1], e[2], e[3], e[4] }, new long[] { ui.Transicion.Actual, ui.Transicion.Destino, ui.Transicion.Modo, funciones[ui.Transicion.Siguiente] });
		}

		/// <summary>El jugador deja la pantalla de perfiles con el botón 0x12: la transición es la del exe (FUN_004602a1) y sigue con el menú principal.
		/// Datos: Widgets/datos/destinos-salidas.json lo vuelca herramientas/widgets-exe.py destinos-salidas.</summary>
		[Fact]
		public void SalirDePerfilesVuelveAlMenuComoElExe()
		{
			var ui = new Interfaz();
			ui.Raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
			var d = new Pantalla();
			AltaPerfil.AlMenu(ui, d);
			CompararSalida("perfiles", ui, d.Funciones);
		}

		static readonly string[] Contenedores = { "TubeObj", "EnigmaObj", "RackLiftObj", "RackObj", "PneuObj", "PanelObj", "SlidePanelObj", "PanelRecortadoObj", "ClipPanelObj" };

		static IEnumerable<Win> Hojas(Win w) => w is Panel p && Contenedores.Contains(w.Nombre()) && p.Hijos.Cuenta > 0 ? p.Hijos.Valores().SelectMany(Hojas) : new[] { w };

		/// <summary>El jugador pulsa uno a uno los widgets de la pantalla de perfiles ya abierta: cada uno deja el mismo id, el mismo nombre de clase y el mismo
		/// manejador de cuadro que en el exe (la cápsula de un perfil pasa a cargarlo; el resto no cambia el manejador), con y sin perfiles.
		/// Datos: Widgets/datos/destinos-perfiles.json lo vuelca herramientas/widgets-exe.py destinos-perfiles (47 widgets; el botón 0x12 del
		/// escenario con perfiles no se emula en el exe: sale como «error» y no se compara).</summary>
		[ConRecursosFact]
		public void CadaWidgetDePerfilesHaceLoQueElExe()
		{
			var dest = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "destinos-perfiles.json"))).RootElement.GetProperty("destinos");
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			int comparados = 0, conCambio = 0;
			foreach (var escenario in dest.EnumerateArray().Select(x => x.GetProperty("escenario").GetInt32()).Distinct())
			{
				var filas = dest.EnumerateArray().Where(x => x.GetProperty("escenario").GetInt32() == escenario).ToList();
				foreach (var fila in filas)
				{
					var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Animar = true, Fuentes = fuentes };
					ui.Texto = id => $"T{id} texto de prueba largo para cortar en lineas {id}";
					var d = new Pantalla { Perfiles = escenario == 0 ? new List<string>() : new List<string> { "ana", "beto", "carla" }, SinRocola = false, ConNuevo = escenario != 0 };
					var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
					ui.Raiz = raiz;
					PantallaPerfiles.Armar(ui, d);
					for (int c = 0; c < 60; c++)
					{
						if (!d.Funciones.ContainsKey(ui.Manejador) && AltaPerfil.FuncionDe(ui.Manejador) == 0) ui.Manejador();
						raiz.Dibujar(new Grabador());
					}

					var siguiente = ui.Transicion?.Siguiente;
					uint Man() => AltaPerfil.FuncionDe(ui.Manejador) is var a && a != 0 ? a
						: d.Funciones.TryGetValue(ui.Manejador, out var f) ? f : ui.Manejador == siguiente ? 0x460320u : 0x43f575u;
					var hojas = raiz.Hijos.Valores().SelectMany(Hojas).ToList();
					var i = fila.GetProperty("indice").GetInt32();
					Assert.True(filas.Count == hojas.Count, $"esc {escenario}: exe {filas.Count} hojas, remake {hojas.Count}: " + string.Join(",", hojas.Select(x => x.Nombre().Replace("Obj","") + x.Id)));
					var h = hojas[i];
					Assert.True(fila.GetProperty("id").GetInt32() == h.Id, $"esc {escenario} indice {i}: exe id {fila.GetProperty("id").GetInt32()} / remake {h.Nombre()} {h.Id}; remake: " + string.Join(",", hojas.Select(x => x.Nombre().Replace("Obj", "") + x.Id)));
					Assert.Equal(fila.GetProperty("nombre").GetString(), h.Nombre());
					if (fila.TryGetProperty("error", out _)) continue;
					var antes = Man();
					h.Accion();
					Assert.True(fila.GetProperty("man").GetInt32() == Man(), $"escenario {escenario} widget {i} ({h.Nombre()} {h.Id}): manejador exe {fila.GetProperty("man").GetInt32():x} / remake {Man():x}");
					Assert.Equal(fila.GetProperty("id_despues").GetInt32(), h.Id);
					comparados++;
					conCambio += Man() != antes ? 1 : 0;
				}
			}

			Assert.True(comparados > 40 && conCambio > 3, $"sin ejercer: {comparados} widgets, {conCambio} con cambio de manejador");
		}
	}

	/// <summary>La elección y el alta de un perfil contra el exe: Widgets/datos/alta-perfil.json lo vuelca herramientas/widgets-exe.py alta-perfil
	/// (la pantalla de perfiles, una cápsula pulsada y lo que sigue cuadro a cuadro con acciones al azar: elegir una ficha, los botones 0x13 y
	/// 0x12, las teclas 0x102/0x103, la ayuda de una ficha; en la pantalla del nombre, pulsar o hundir una tecla del teclado en pantalla).</summary>
	public class AltaPerfilTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "alta-perfil.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
		static string Bytes(JsonElement e) => System.Text.Encoding.Latin1.GetString(Ints(e).Select(b => (byte)b).ToArray());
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
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"t {x} {y} {t} {f} {c} {a}");
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
			public void SpriteEscalado(int b, int i, int x, int y, byte e, byte m) => Ops.Add($"e {b} {i} {x} {y} {e} {m}");
			public void SpritePaquete(int b, int i, int x, int y, byte m) => Ops.Add($"p {b} {i} {x} {y} {m}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"p 2 {i} {x} {y} {m}");
		}

		/// <summary>Los datos de la pantalla: el perfil en curso con la entrada copiada como FUN_0045d900 la arma, las naciones del caso, el
		/// sorteo de nombres con los valores del exe (comprobando la nación pedida) y el registro de las llamadas fuera de la interfaz.</summary>
		sealed class Pantalla : IPantallaPerfiles
		{
			public IReadOnlyList<string> Perfiles { get; set; }
			public int[][] Entradas;
			public string NuevoNombre;
			public bool SinRocola => false;
			public string Config = "";
			public bool ConNuevo => Config != "";
			public string Configuracion { set => Config = value; }
			public readonly Dictionary<System.Action, uint> Funciones = new();
			public readonly List<string> Llamadas = new();
			public System.Action Funcion(uint f)
			{
				System.Action a = () => Llamadas.Add($"{f}");
				Funciones[a] = f;
				return a;
			}
			public void Audio(uint f, params int[] args) => Llamadas.Add(string.Join(" ", new[] { (int)f }.Concat(args.Take(f == 0x46b202 ? 1 : 0))));
			public uint Espera { get; set; }
			public bool Activa;
			public bool EsperaActiva { set => Activa = value; }
			public ushort Voz { get; set; }
			public PerfilApf Perfil { get; } = new();
			public void CopiarEntrada(int e)
			{
				var p = Perfil;
				AltaPerfil.Copiar(p.Firma, "ARSENAL2.D");
				System.Array.Clear(p.Archivo); System.Array.Clear(p.Nacionalidad); System.Array.Clear(p.Ultimo);
				if (e < 0)
				{
					AltaPerfil.Copiar(p.Jugador, NuevoNombre);
					p.Bytes6 = new byte[] { 0xff, 0xff, 0xff, 0xff, 0, 5 };
				}
				else
				{
					AltaPerfil.Copiar(p.Archivo, Perfiles[e] + "00.apf");
					AltaPerfil.Copiar(p.Jugador, Perfiles[e]);
					p.Bytes6 = Entradas[e].Select(b => (byte)b).ToArray();
				}
			}
			public IReadOnlyList<string> Naciones { get; set; }
			public List<string[]> Bases;
			public string NombreDe(byte n, ushort i) => Bases[n][i];
			public readonly Queue<int[]> Sorteos = new();
			public ushort SortearNombre(byte n)
			{
				var s = Sorteos.Dequeue();
				Assert.Equal(s[0], n);
				return (ushort)s[1];
			}
		}

		static string Texto(byte[] campo)
		{
			int n = System.Array.IndexOf(campo, (byte)0);
			return System.Text.Encoding.Latin1.GetString(campo, 0, n < 0 ? campo.Length : n);
		}

		/// <summary>Las fichas elegibles de la pantalla 8 de la máquina y de sus listas (0x16, 0x7e, 0x92), en orden.</summary>
		static List<Win> Fichas(Interfaz ui)
		{
			var l = new List<Win>();
			void Rec(Panel p)
			{
				foreach (var w in p.Hijos.Valores())
					if (w is FaceObj or AlignObj or ColorObj or NameCatObj) l.Add(w);
					else if (w.Id is 0x16 or 0x7e or 0x92 && w is Panel q) Rec(q);
			}
			if (ui.BuscarId(8) is Panel p8) Rec(p8);
			return l;
		}

		static List<KeyObj> Teclas(Interfaz ui) => ui.BuscarId(0x92) is Panel k ? k.Hijos.Valores().OfType<KeyObj>().ToList() : new List<KeyObj>();

		static string Clase(Win w) => w switch { FaceObj => "cara", AlignObj => "alineacion", ColorObj => "bandera", _ => "nacion" };

		/// <summary>Elegir una cápsula y crear un perfil nuevo: tras el nombre, los 28 comandantes, las cinco alineaciones, los ocho colores y las
		/// naciones con sus nombres se dibujan y se eligen como en el exe; cada elección queda en el perfil (comandante, alineación, color, nación y
		/// nacionalidad) y habilita el botón 0x13, cuyos textos, la información, las voces y la música siguen al exe; el 0x12 y la tecla 0x102
		/// vuelven al paso anterior y la 0x103 avanza; la ayuda de un retrato da su dominio y sus niveles; al terminar se guarda el perfil, la
		/// cápsula toma el nombre, pasa a la configuración y se vuelve al menú. Una cápsula con archivo no entra al alta: ofrece usarlo (0x13) o
		/// volver (0x12).</summary>
		[ConRecursosFact]
		public void LaEleccionYElAltaDePerfilSonComoEnElExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			var visto = new HashSet<string>();
			int guardados = 0, nombres = 0, pulsadas = 0, mayusculas = 0, conArchivo = 0, alMenu = 0, atras = 0, ayudasRetrato = 0, vacios = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Rotulos = 0x9a4, GrisOscuro = 0xcb0, Animar = true, Fuentes = fuentes };
				ui.Teclado = new Teclado(ui);
				ui.Texto = id => id == 0x33 ? "T51 nuevo" : $"T{id} texto de prueba largo para cortar en lineas {id}";
				var nac = c.GetProperty("naciones").EnumerateArray().ToList();
				var d = new Pantalla
				{
					Perfiles = c.GetProperty("perfiles").EnumerateArray().Select(Bytes).ToList(),
					Entradas = c.GetProperty("entradas").EnumerateArray().Select(Ints).ToArray(),
					NuevoNombre = ui.Texto(0x33),
					Config = c.GetProperty("conNuevo").GetInt32() != 0 ? "\x01" : "",
					Naciones = nac.Select(n => Bytes(n.GetProperty("nombre"))).ToList(),
					Bases = nac.Select(n => n.GetProperty("nombres").EnumerateArray().Select(Bytes).ToArray()).ToList(),
				};
				ui.GuardarConfiguracion = () => d.Llamadas.Add($"{0x4599ac}");
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				PantallaPerfiles.Armar(ui, d);
				for (int i = 0; i < 200 && AltaPerfil.FuncionDe(ui.Manejador) != 0x4602fe; i++) ui.Manejador();
				var lift = (Panel)ui.BuscarId(0x8d);
				var caps = lift.Hijos.Valores().SelectMany(r => ((Panel)r).Hijos.Valores()).ToList();
				int elegida = c.GetProperty("elegida").GetInt32();
				if (elegida != 0) conArchivo++;
				d.Llamadas.Clear();
				caps[elegida].Accion();
				int j = 0;
				foreach (var q in c.GetProperty("cuadros").EnumerateArray())
				{
					string donde = $"caso {k} cuadro {j}";
					ui.Transcurrir(1);
					if (d.Activa && d.Espera > 0) d.Espera--;
					foreach (var s in q.GetProperty("sorteos").EnumerateArray()) d.Sorteos.Enqueue(Ints(s));
					var acc = q.GetProperty("acciones").EnumerateArray().ToList();
					var tecla = acc.FirstOrDefault(a => a[0].GetString() == "tecla");
					if (tecla.ValueKind == JsonValueKind.Array) { ui.Tecla = (ushort)tecla[1].GetInt32(); if (tecla[1].GetInt32() == 0x102) atras++; }
					ui.Manejador();
					ui.Tecla = 0x100;
					var fs = Fichas(ui);
					var ks = Teclas(ui);
					Assert.Equal(q.GetProperty("teclas").GetInt32(), ks.Count);
					Assert.Equal(q.GetProperty("fichas").EnumerateArray().Select(e => e.GetString()), fs.Select(Clase));
					foreach (var a in acc)
						switch (a[0].GetString())
						{
							case "pulsa":
								ks[a[1].GetInt32()].Accion(); pulsadas++;
								if (ks[a[1].GetInt32()].Codigo is 0x11d or 0x120) mayusculas++;
								break;
							case "hunde": ks[a[1].GetInt32()].Estado ^= 0x20; break;
							case "vacia": System.Array.Clear(d.Perfil.Jugador); vacios++; break;
							case "elige": fs[a[1].GetInt32()].Accion(); visto.Add(Clase(fs[a[1].GetInt32()])); break;
							case "boton":
								if (ks.Count > 0 && a[1].GetInt32() == 0x13) nombres++;
								((Button)ui.BuscarId((ushort)a[1].GetInt32())).Accion(); if (a[1].GetInt32() == 0x12) atras++;
								break;
							case "ayuda": fs[a[1].GetInt32()].MostrarAyuda(); if (fs[a[1].GetInt32()] is FaceObj) ayudasRetrato++; break;
						}
					var p = new Grabador();
					raiz.Dibujar(p);
					var ed = q.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					if (!ed.SequenceEqual(p.Ops))
					{
						int i = 0;
						while (i < ed.Count && i < p.Ops.Count && ed[i] == p.Ops[i]) i++;
						Assert.Fail($"{donde}: dibujo distinto en la operación {i} de {ed.Count}/{p.Ops.Count}\n exe {(i < ed.Count ? ed[i] : "-")}\n rem {(i < p.Ops.Count ? p.Ops[i] : "-")}".Replace("\r", "⏎"));
					}
					Assert.True(d.Sorteos.Count == 0, $"{donde}: sorteos sin usar");
					var ea = q.GetProperty("audio").EnumerateArray().Select(x => string.Join(" ", Ints(x))).ToList();
					Assert.True(ea.SequenceEqual(d.Llamadas), $"{donde}: llamadas\n exe [{string.Join(",", ea)}]\n rem [{string.Join(",", d.Llamadas)}]");
					guardados += d.Llamadas.Count(x => x == $"{0x45d2a1}");
					d.Llamadas.Clear();
					Assert.Equal(q.GetProperty("ayudas").EnumerateArray().Select(x => x.GetString()),
						ui.Ayudas.Select(x => ui.Texto(x)).Concat(ui.AyudasTexto));
					ui.Ayudas.Clear(); ui.AyudasTexto.Clear();
					var pe = q.GetProperty("perfil");
					Assert.Equal($"{pe[0].GetString()}|{pe[1].GetString()}|{pe[2]} {pe[3]} {pe[4]} {pe[5]}",
						$"{Texto(d.Perfil.Jugador)}|{Texto(d.Perfil.Nacionalidad)}|{string.Join(" ", d.Perfil.Bytes6.Take(4))}");
					var v = Ints(q.GetProperty("voz"));
					Assert.True(v[0] == d.Voz && v[1] == d.Espera, $"{donde}: voz {v[0]:x}/{v[1]} · {d.Voz:x}/{d.Espera}");
					Assert.True(q.GetProperty("configuracion").GetString() == d.Config, $"{donde}: configuración [{q.GetProperty("configuracion").GetString()}] [{d.Config}]");
					Assert.True(q.GetProperty("tecla").GetInt32() == ui.Tecla && q.GetProperty("banderas").GetInt32() == ui.Teclado.Banderas,
						$"{donde}: tecla {q.GetProperty("tecla").GetInt32():x}/{ui.Tecla:x} banderas {q.GetProperty("banderas").GetInt32():x}/{ui.Teclado.Banderas:x}");
					var eb = Ints(q.GetProperty("botones"));
					Assert.Equal(eb, new[] { 0x12, 0x13 }.Select(id => ui.BuscarId((ushort)id) is Button b ? b.Texto : -1));
					j++;
				}
				uint fin = c.GetProperty("final").GetUInt32();
				uint rem = d.Funciones.TryGetValue(ui.Manejador, out var ff) ? ff : AltaPerfil.FuncionDe(ui.Manejador) is var g && g != 0 ? g
					: ui.Transicion.Temporizada ? 0x43f495u : 0x43f575u;
				Assert.Equal(fin, rem);
				if (fin == 0x441e30) alMenu++;
				k++;
			}
			Assert.True(guardados > 1 && nombres > 3 && pulsadas > 100 && mayusculas > 5 && conArchivo > 1 && alMenu > 1 && atras > 5 && ayudasRetrato > 3 && vacios > 3
				&& new[] { "cara", "alineacion", "bandera", "nacion" }.All(visto.Contains),
				$"sin ejercer: {guardados} guardados, {nombres} nombres aceptados, {pulsadas} teclas pulsadas, {mayusculas} de mayúsculas, {conArchivo} con archivo, {alMenu} al menú, {atras} atrás, {ayudasRetrato} ayudas de retrato, elegidas {string.Join(",", visto)}");
		}
	}
}
