using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Sonido;
using OpenArsenal.Presentacion.Tests.Sala;
using OpenArsenal.Presentacion.Tests.Widgets;
using OpenArsenal.Presentacion.Widgets;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Pantallas;

/// <summary>Banco «Selector de escenario, cargar y guardar»: cada sección es la prueba de una pieza de la pantalla contra el exe (casos volcados de diferencial/ y herramientas/*-exe.py, citados en la sección).</summary>
public static class SelectorTests
{
	/// <summary>Aperturas del selector (FUN_004408f8 para cargar, FUN_00440a5d para guardar) contra el exe: Sala/datos/abrir.json lo vuelca
	/// herramientas/sala-exe.py abrir (pantalla de 0x280, sin archivos, los cuatro modos, con y sin rangos).</summary>
	public class AbrirSelectorTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "abrir.json"))).RootElement;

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
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a} {f}");
			public void TextoMultilinea(int x, int y, int ancho, string t, byte f, uint c, byte a, bool cursor) => Ops.Add($"m {x} {y} {ancho} {t} {f} {c} {a} {cursor}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"sr {i} {x} {y} {m}");
		}

		/// <summary>El jugador abre el selector para cargar o para guardar: queda en la raíz con su dirección, y solo al cargar una partida en red
		/// aparece arriba a la derecha el botón de rangos, que se ve como su texto con «: ON» en verde si se juega con rangos o «: OFF» en rojo
		/// (colores de la tabla de la sala: verde 4, rojo 13).</summary>
		[Fact]
		public void LasAperturasDejanLoMismoQueElExe()
		{
			var conBoton = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, Rojo = 13, Texto = id => id == 0x296 ? "Play with Ranks" : "" };
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, ui.Negro, ui.Gris, ui.Blanco, 6);
				var guardar = c.GetProperty("guardar").GetInt32() != 0;
				var modo = c.GetProperty("modo").GetInt32();
				if (guardar)
					GamePanel.AbrirParaGuardar(ui, raiz, modo);
				else
					GamePanel.AbrirParaCargar(ui, raiz, modo, c.GetProperty("rangos").GetInt32() != 0, 0x280);
				var mios = new List<Win>();
				for (var x = raiz.Hijos.Inicio.Sig; x != raiz.Hijos.Fin; x = x.Sig)
					mios.Add(x.Valor);
				var suyos = c.GetProperty("raiz").EnumerateArray().Select(w => w.EnumerateArray().Select(v => v.GetInt64()).ToArray()).ToList();
				Assert.Equal(suyos.Count, mios.Count);
				for (var i = 0; i < mios.Count; i++)
				{
					var (d, w) = (suyos[i], mios[i]);
					Assert.Equal(d[0] == 0x4aac18 ? typeof(GamePanel) : d[0] == 0x4aaed0 ? typeof(BotonRangos) : typeof(Button), w.GetType());
					Assert.Equal(d[1..9], new long[] { w.Id, w.X0, w.Y0, w.X1, w.Y1, w.Estado, w.Estilo, w.Ayuda });
					if (w is Button b)
						Assert.Equal(d[9..11], new long[] { b.Texto, b.Sprite });
					else
						Assert.Equal(d[11] != 0, ((GamePanel)w).Fichas.Guardar);
				}

				var dibujos = c.GetProperty("dibujo").EnumerateArray().ToArray();
				var botones = mios.Where(w => w is not GamePanel).ToList();
				Assert.Equal(dibujos.Length, botones.Count);
				for (var i = 0; i < botones.Count; i++)
				{
					var g = new Grabador();
					botones[i].Dibujar(g);
					Assert.Equal(dibujos[i].EnumerateArray().Select(op => string.Join(" ", op.EnumerateArray().Select(v => v.ToString()))), g.Ops);
				}

				conBoton += mios.Count > 1 ? 1 : 0;
			}

			Assert.Equal(2, conBoton);
		}
	}

	/// <summary>El selector con archivos contra el exe: Sala/datos/archivos.json lo vuelca herramientas/sala-exe.py archivos (FUN_0043f8ad
	/// con la lista ya llena y las aperturas sustituidas por conjuntos de nombres).</summary>
	public class ArchivosSelectorTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "archivos.json"))).RootElement;

		sealed class Disco : IArchivosSelector
		{
			public HashSet<string> Abribles, Legibles;
			public readonly List<string> Intentos = new();
			string ultimo;

			bool Abrir(string t, string n)
			{
				Intentos.Add(t + n);
				ultimo = Abribles.Contains(n) ? n : null;
				return ultimo != null;
			}

			public bool AbrirSuelto(string n) => Abrir("s", n);
			public bool AbrirEnFar(string n) => Abrir("f", n);
			public object Entrada() => ultimo != null && Legibles.Contains(ultimo) ? ultimo : null;
		}

		static string[] Textos(JsonElement e) => e.EnumerateArray().Select(v => v.GetString()).ToArray();

		/// <summary>El jugador abre el selector para cargar, guardar o editar, con o sin red, con distintas partidas en disco: el exe intenta
		/// abrir los mismos nombres en el mismo orden (ranuras numeradas, «savegame», «netgame», lo listado), y cada ficha queda con la misma
		/// partida, número y lugar; el mínimo de fichas y el tope de la lista son los suyos.</summary>
		[Fact]
		public void ElSelectorAbreYRepartaLasPartidasComoElExe()
		{
			int conRanuras = 0, conEntrada = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var fs = new Disco { Abribles = Textos(c.GetProperty("abribles")).ToHashSet(), Legibles = Textos(c.GetProperty("legibles")).ToHashSet() };
				var lista = Textos(c.GetProperty("lista")).ToList();
				var g = new GamePanel(new Interfaz(), c.GetProperty("guardar").GetInt32() != 0, c.GetProperty("modo").GetInt32(),
					c.GetProperty("editor").GetInt32() != 0, c.GetProperty("red").GetInt32() != 0, c.GetProperty("mapa").GetUInt32(), lista, fs);
				Assert.Equal(Textos(c.GetProperty("intentos")), fs.Intentos);
				Assert.Equal(c.GetProperty("campos").EnumerateArray().Select(v => v.GetInt32()), new int[] { g.Fichas.Cuenta, g.Fichas.X, g.Fichas.Y, g.Fichas.Minimo });
				Assert.Equal(c.GetProperty("tope").GetInt32(), g.Lista.Tope);
				Assert.Equal(c.GetProperty("quedan").GetInt32(), lista.Count);
				var cajas = new List<string>();
				for (var n = g.Lista.Hijos.Inicio.Sig; n != g.Lista.Hijos.Fin; n = n.Sig)
				{
					var f = (FichaPartida)n.Valor;
					cajas.Add($"{f.Numero} {f.Entrada ?? "-"} {f.X0} {f.Y0} {f.X1} {f.Y1} {f.Hijos.Cuenta}");
				}

				Assert.Equal(c.GetProperty("cajas").EnumerateArray().Select(x =>
				{
					var a = x.EnumerateArray().ToArray();
					return $"{a[0]} {(a[1].ValueKind == JsonValueKind.Null ? "-" : a[1].GetString())} {a[2]} {a[3]} {a[4]} {a[5]} {a[6]}";
				}), cajas);
				conRanuras += fs.Intentos.Any(i => i.Contains("saved") || i.EndsWith(".map") && i.Contains('_')) ? 1 : 0;
				conEntrada += cajas.Count(x => !x.Split(' ')[1].Equals("-"));
			}

			Assert.True(conRanuras > 30 && conEntrada > 100, $"con ranuras {conRanuras}, fichas con partida {conEntrada}");
		}
	}

	/// <summary>Carga con barra (FUN_00401508, FUN_00401543, FUN_004014de, FUN_0040128c) y su caja ProgressBoxObj (FUN_004012bc, FUN_00401345,
	/// FUN_0040102a, FUN_00401404, FUN_00401459) contra el exe: Sala/datos/carga.json lo vuelca herramientas/sala-exe.py carga (80 secuencias
	/// de operaciones al azar).</summary>
	public class CargaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "carga.json"))).RootElement;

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
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a} {f}");
			public void TextoMultilinea(int x, int y, int ancho, string t, byte f, uint c, byte a, bool cursor) => Ops.Add($"m {x} {y} {ancho} {t} {f} {c} {a} {cursor}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"sr {i} {x} {y} {m}");
		}

		/// <summary>El juego carga algo con la caja a la vista: el jugador ve el texto con puntos que crecen, la barra que avanza, el cursor
		/// de espera, y al terminar la caja se queda unos cuadros llena y pide irse; sin el modo de caja no aparece
		/// nada. Secuencias al azar del exe: lo que ve (porcentaje, caja y su lugar, cursor, dibujo) y las vueltas del programa.</summary>
		[Fact]
		public void LaCargaAvanzaYSeDibujaComoEnElExe()
		{
			var pasos = 0; var quitadas = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var pa = c.GetProperty("pantalla").EnumerateArray().Select(x => (short)x.GetInt32()).ToArray();
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6, Granate = 8, AnchoPantalla = pa[0], AltoPantalla = pa[1] };
				var cuadros = 0;
				var k = new Carga(ui) { CuadroPrograma = () => cuadros++ };
				foreach (var q in c.GetProperty("pasos").EnumerateArray())
				{
					ui.Animar = q.GetProperty("animar").GetInt32() != 0;
					var a = q.GetProperty("arg").EnumerateArray().ToArray();
					var g = new Grabador();
					int? pct = null;
					cuadros = 0;
					switch (q.GetProperty("op").GetString())
					{
						case "iniciar": k.Iniciar(a[0].GetString(), a[1].GetInt32(), (byte)a[2].GetInt32()); break;
						case "avanzar": k.Avanzar(a[0].GetInt32()); break;
						case "porcentaje": pct = k.Porcentaje(); break;
						case "mostrar": k.Mostrar(); break;
						case "dibujar": k.Caja.Dibujar(g); break;
						case "destruir": k.Caja.Destruir(); break;
					}

					var e = q.GetProperty("pct");
					Assert.Equal(e.ValueKind == JsonValueKind.Null ? null : e.GetInt32(), pct);
					Assert.Equal(q.GetProperty("cuadros").GetInt32(), cuadros);
					var cj = q.GetProperty("caja");
					if (cj.ValueKind == JsonValueKind.Null)
						Assert.Null(k.Caja);
					else
					{
						Assert.Equal(cj.EnumerateArray().Skip(2).Select(x => x.GetInt32()), new int[] { k.Caja.X0, k.Caja.Y0, k.Caja.X1, k.Caja.Y1 });
						// +8 & 8 tras su dibujo: el pase de capas (FUN_004690b8) la destruye al acabar este cuadro
						Assert.Equal((cj[0].GetInt32() & 8) != 0, (k.Caja.Banderas & 8) != 0);
						if ((k.Caja.Banderas & 8) != 0) quitadas++;
					}
					Assert.Equal(q.GetProperty("cursor").GetInt32(), ui.Raton.Cursor);
					Assert.Equal(q.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(x =>
						x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetInt64().ToString()))), g.Ops);
					pasos++;
				}
			}

			Assert.True(pasos > 500);
			Assert.True(quitadas > 0);   // el escenario incluye cajas que terminan y piden irse
		}
	}

	/// <summary>Cuadro con campo de texto (FUN_004756b8) contra el exe: Sala/datos/pedir.json lo vuelca herramientas/sala-exe.py pedir (40 cuadros
	/// con id, texto, máximo y permitidos al azar; a veces pedido dos veces).</summary>
	public class CuadroEntradaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "pedir.json"))).RootElement;

		static IEnumerable<Win> Arbol(Panel p)
		{
			for (var n = p.Hijos.Inicio.Sig; n != p.Hijos.Fin; n = n.Sig)
			{
				yield return n.Valor;
				if (n.Valor is Panel h)
					for (var m = h.Hijos.Inicio.Sig; m != h.Hijos.Fin; m = m.Sig)
						yield return m.Valor;
			}
		}

		static readonly Dictionary<long, System.Type> Clases = new() { [0x4b2160] = typeof(OkPanel), [0x4b3ec0] = typeof(TextBox), [0x4a92ec] = typeof(InputBox), [0x4aa190] = typeof(Button), [0x4b3d8c] = typeof(Button) };

		/// <summary>Al guardar, el jugador ve el cuadro con la etiqueta y el campo del nombre ya con el foco; pedirlo otra vez no abre otro,
		/// como en el exe.</summary>
		[ConRecursosFact]
		public void ElCuadroDelNombreEsComoEnElExe()
		{
			var fuentes = Fuentes.Cargar(File.ReadAllBytes(Pcx()));
			foreach (var c in Datos.EnumerateArray())
			{
				var texto = c.GetProperty("texto").GetString();
				var tid = (ushort)c.GetProperty("texto_id").GetInt32();
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6, Granate = 8, Rojo = 13, Fuentes = fuentes, AnchoPantalla = 640, AltoPantalla = 480,
					Texto = id => id == tid ? texto : "" };
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var perm = new Set256();
				var b = System.Convert.FromHexString(c.GetProperty("permitidos").GetString());
				for (var i = 0; i < 8; i++) perm.Bits[i] = System.BitConverter.ToUInt32(b, 4 * i);
				for (var k = 0; k < c.GetProperty("veces").GetInt32(); k++)
					CuadroEntrada.Pedir(ui, new byte[64], (byte)c.GetProperty("maximo").GetInt32(), () => { }, tid, perm, (ushort)c.GetProperty("id").GetInt32());
				var esperado = c.GetProperty("widgets").EnumerateArray().ToArray();
				var real = Arbol(raiz).ToArray();
				Assert.Equal(esperado.Length, real.Length);
				for (var i = 0; i < real.Length; i++)
				{
					var e = esperado[i];
					var w = real[i];
					Assert.IsType(Clases[e.GetProperty("vt").GetInt64()], w);
					Assert.Equal((e.GetProperty("id").GetInt32(), e.GetProperty("estilo").GetInt32(), e.GetProperty("estado").GetInt32(), e.GetProperty("fuente").GetInt32()),
						((int)w.Id, (int)w.Estilo, (int)w.Estado, (int)w.Fuente));
					Assert.Equal(e.GetProperty("rect").EnumerateArray().Select(x => x.GetInt32()), new int[] { w.X0, w.Y0, w.X1, w.Y1 });
					Assert.Equal(e.GetProperty("colores").EnumerateArray().Select(x => x.GetInt64()),
						new long[] { w.ColorFondo, w.ColorBordeAlt, w.ColorBorde, w.ColorFondoAlt, w.ColorTexto, w.ColorTextoAlt });
					if (w is TextBox t)
						Assert.Equal((e.GetProperty("alto").GetInt32(), e.GetProperty("cortado").GetString(), e.GetProperty("alineacion").GetInt32()),
							(t.AltoTexto, t.Cortado, (int)t.Alineacion));
					if (w is InputBox ib)
					{
						Assert.Equal(e.GetProperty("maximo").GetInt32(), ib.Maximo);
						Assert.Equal(e.GetProperty("permitidos").GetString(), string.Concat(ib.Permitidos.Bits.Select(x => System.Convert.ToHexString(System.BitConverter.GetBytes(x)).ToLowerInvariant())));
					}
				}

				var f = c.GetProperty("foco");
				Assert.Equal(f.ValueKind == JsonValueKind.Null ? -1 : f[0].GetInt32(), ui.Foco == null ? -1 : ui.Foco.Id);
			}
		}

		static string Pcx()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var p = Path.Combine(d.FullName, "recursos", "V2", "graficos", "fuentes", "arsfonts.pcx");
				if (File.Exists(p))
					return p;
			}

			Assert.Fail("falta recursos/V2 (submódulo privado)");
			return null;
		}
	}

	/// <summary>Navegación del explorador de archivos (FUN_0046a984, ruta visible FUN_0046aaf1) contra el exe: Sala/datos/explorador.json lo
	/// vuelca herramientas/sala-exe.py explorador (80 exploradores, 1–3 navegaciones; listados y unidades al azar; fuentes reales).</summary>
	public class ExploradorTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "explorador.json"))).RootElement;

		static byte[] Pcx()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var p = Path.Combine(d.FullName, "recursos", "V2", "graficos", "fuentes", "arsfonts.pcx");
				if (File.Exists(p))
					return File.ReadAllBytes(p);
			}

			Assert.Fail("falta recursos/V2 (submódulo privado)");
			return null;
		}

		static IEnumerable<T> Nodos<T>(ListaExe<T> l) where T : class
		{
			for (var n = l.Inicio.Sig; n != l.Fin; n = n.Sig)
				yield return n.Valor;
		}

		/// <summary>Los nombres de las entradas de la lista recién agregada (FUN_0046a4dd), en orden.</summary>
		static IEnumerable<string> Entradas(Win panel) =>
			Nodos(((Panel)panel).Hijos).OfType<FileList>().SelectMany(f => Nodos(f.Hijos)).OfType<FileWin>().Select(w => w.Archivo);

		/// <summary>El jugador abre carpetas, sube con «..\» o vuelve a la raíz: el explorador pide al disco el mismo listado, arma la misma
		/// lista (unidades fijas o «..\» delante), muestra la misma ruta recortada con «\...».</summary>
		[ConRecursosFact]
		public void ElExploradorNavegaComoElExe()
		{
			var fuentes = Fuentes.Cargar(Pcx());
			int recortadas = 0, aRocola = 0, navegadas = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var pa = c.GetProperty("pantalla").EnumerateArray().Select(x => (short)x.GetInt32()).ToArray();
				fuentes.Elegir(0);
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6, Granate = 8, AnchoPantalla = pa[0],
					AltoPantalla = pa[1], Fuentes = fuentes, Texto = id => id == 0x3d4 ? "Mi PC" : "" };
				var unidades = c.GetProperty("unidades").GetUInt32();
				var fijas = c.GetProperty("fijas").EnumerateObject().ToDictionary(p => p.Name, p => (uint)p.Value.GetInt32());
				var llamadas = new List<string>();
				var listados = new Queue<List<string>>();
				var e = new Explorador(ui, c.GetProperty("patron").GetString(), 7)
				{
					Unidades = () => unidades,
					TipoUnidad = u => { llamadas.Add($"tipo {u}"); return fijas.TryGetValue(u[..1], out var t) ? t : 1; },
					Listar = (p, b) => { llamadas.Add($"listar {p} {b} arsenal2.adf"); return listados.Dequeue(); },
				};
				foreach (var q in c.GetProperty("pasos").EnumerateArray())
				{
					var esperadas = new List<string>();
					foreach (var l in q.GetProperty("llamadas").EnumerateArray())
					{
						var a = l.EnumerateArray().ToArray();
						if (a[0].GetString() == "tipo")
							esperadas.Add($"tipo {a[1].GetString()}");
						else
						{
							esperadas.Add($"listar {a[1].GetString()} {a[2].GetInt32()} {a[3].GetString()}");
							listados.Enqueue(a[4].EnumerateArray().Select(x => x.GetString()).ToList());
						}
					}

					llamadas.Clear();
					e.Navegar(q.GetProperty("ruta").GetString());
					Assert.Equal(esperadas, llamadas);
					Assert.Equal(q.GetProperty("r150").GetString(), e.RutaVisible);
					Assert.Equal(q.GetProperty("lista").EnumerateArray().Select(x => x.GetString()), Entradas(e.Hijos.Fin.Ant.Valor));
					Assert.Equal(q.GetProperty("hijos").GetInt32(), e.Hijos.Cuenta);
					Assert.Equal(new[] { 0x10b, 0xe, 0x14, 0x117, 0x14a, 10 }, q.GetProperty("crear").EnumerateArray().Select(x => x.GetInt32()));
					if (e.RutaVisible.Contains("\\...")) recortadas++;

					// el clic en una entrada: una carpeta navega (con su listado) y un archivo va a la rocola
					if (q.TryGetProperty("clic", out var k))
					{
						var esperadasClic = new List<string>();
						foreach (var l in k.GetProperty("llamadas").EnumerateArray())
						{
							var a = l.EnumerateArray().ToArray();
							if (a[0].GetString() == "tipo") esperadasClic.Add($"tipo {a[1].GetString()}");
							else
							{
								esperadasClic.Add($"listar {a[1].GetString()} {a[2].GetInt32()} {a[3].GetString()}");
								listados.Enqueue(a[4].EnumerateArray().Select(x => x.GetString()).ToList());
							}
						}
						var canciones = new List<string>();
						e.AlElegirArchivo = canciones.Add;
						llamadas.Clear();
						var lista = (Panel)((Panel)e.Hijos.Fin.Ant.Valor).Hijos.Inicio.Sig.Valor;
						lista.Hijos.Valores().ElementAt(k.GetProperty("entrada").GetInt32()).Accion();
						Assert.Equal(esperadasClic, llamadas);
						Assert.Equal(k.GetProperty("canciones").EnumerateArray().Select(x => x.GetString()), canciones);
						Assert.Equal(k.GetProperty("lista").EnumerateArray().Select(x => x.GetString()), Entradas(e.Hijos.Fin.Ant.Valor));
						Assert.Equal(k.GetProperty("hijos").GetInt32(), e.Hijos.Cuenta);
						if (canciones.Count > 0) aRocola++; else if (esperadasClic.Count > 0) navegadas++;
					}
				}
			}

			Assert.True(recortadas > 0 && aRocola > 5 && navegadas > 5, $"recortadas {recortadas}, a la rocola {aRocola}, navegadas {navegadas}");
		}
	}

	/// <summary>Selector de campaña (FUN_00440c0f) contra el exe: Sala/datos/filepanel.json lo vuelca herramientas/sala-exe.py filepanel con
	/// 0, 1 y 3 campañas (color del documento DAT_004d3cb0 = 0x123456).</summary>
	public class FilePanelTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "filepanel.json"))).RootElement;

		static readonly Dictionary<long, System.Type> Clases = new()
		{
			[0x4ab004] = typeof(FilePanel), [0x4b4688] = typeof(ScrollPanel), [0x4b3ff4] = typeof(SprWin), [0x4b47f4] = typeof(ScrollBtn),
			[0x4b3d8c] = typeof(Button), [0x4ab160] = typeof(TarjetaCampana), [0x4b0cf4] = typeof(DocumentoWin),
		};

		static void Igual(JsonElement n, Win w, string donde)
		{
			var d = n.GetProperty("w").EnumerateArray().Select(v => v.GetInt64()).ToArray();
			Assert.True(Clases[d[0]] == w.GetType(), $"{donde}: {w.GetType().Name} en vez de 0x{d[0]:x}");
			Assert.Equal(d[1..9], new long[] { w.Id, w.X0, w.Y0, w.X1, w.Y1, w.Estado, w.Estilo, w.Ayuda });
			long? cuarenta = w switch { SprWin s => s.Sprite, ScrollBtn b => b.Sprite, Button b => b.Texto, DocumentoWin t => t.FuenteTexto | t.B41 << 8, _ => null };
			if (cuarenta != null)
				Assert.Equal(d[9], cuarenta.Value);
			if (w is DocumentoWin doc)
				Assert.Equal(d[11], doc.ColorTexto44);
			if (n.TryGetProperty("tope", out var tope) && tope.ValueKind != JsonValueKind.Null)
			{
				Assert.Equal(tope.GetInt32(), ((ScrollPanel)w).Tope);
				Assert.Equal(n.GetProperty("eje").GetInt32() != 0, ((ScrollPanel)w).EjeY);
			}
			if (!n.TryGetProperty("hijos", out var hijos))
				return;
			var mios = new List<Win>();
			for (var x = ((Panel)w).Hijos.Inicio.Sig; x != ((Panel)w).Hijos.Fin; x = x.Sig)
				mios.Add(x.Valor);
			var suyos = hijos.EnumerateArray().ToList();
			Assert.Equal(suyos.Count, mios.Count);
			for (var i = 0; i < mios.Count; i++)
				Igual(suyos[i], mios[i], $"{donde}/{i}");
		}

		/// <summary>El jugador abre el selector de campaña con ninguna, una o tres: el panel, la lista, el fondo, las flechas y una tarjeta por
		/// campaña cada 500 px con su lista de texto oculta, sus flechas y el documento de su nombre quedan como en el exe.</summary>
		[ConRecursosFact]
		public void ElSelectorDeCampanaSeArmaComoEnElExe()
		{
			var pulsadas = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var n = c.GetProperty("n").GetInt32();
				var campanas = Enumerable.Range(0, n).Select(i => new Campana((byte)i, 0, $"camp{i}", "", "")).ToList();
				var f = new FilePanel(new Interfaz(), campanas, 0x123456);
				Igual(c.GetProperty("arbol"), f, $"{n} campañas");

				// las flechas arrastran la lista ∓500 desde su posición, dentro de su tope
				var flechas = new System.Collections.Generic.List<Show>();
				for (f.Hijos.Cursor = f.Hijos.Inicio.Sig; f.Hijos.Cursor != f.Hijos.Fin; f.Hijos.Cursor = f.Hijos.Cursor.Sig)
					flechas.Add(f.Hijos.Cursor.Valor);
				foreach (var q in c.GetProperty("flechas").EnumerateArray())
				{
					var v = q.GetProperty("v").GetInt32();
					if (q.GetProperty("op").GetString() == "posicion")
					{
						f.Lista.Posicion = v;
						continue;
					}

					var b = flechas.OfType<Button>().First(h => h.Id == v);
					b.AlPulsar(b);
					Assert.Equal(q.GetProperty("lista").EnumerateArray().Select(x => x.GetInt32()), new[] { f.Lista.Direccion, f.Lista.Posicion, f.Lista.Destino });
					pulsadas++;
				}
			}

			Assert.True(pulsadas > 50);
		}

		/// <summary>Mientras el selector entra o sale o la lista corre, los documentos de las tarjetas vuelven a escribirse desde el principio
		/// (FUN_0044103d deja DAT_004c43b8 en −1) y, quieto, no los toca; al llegar a su sitio (FUN_0044102c) la lista se arrastra a 500.</summary>
		[ConRecursosFact]
		public void ElSelectorReiniciaLosDocumentosMientrasSeMueveYArrastraLaListaAlLlegar()
		{
			int reinicios = 0, quietos = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var n = c.GetProperty("n").GetInt32();
				var campanas = Enumerable.Range(0, n).Select(i => new Campana((byte)i, (byte)new[] { 0, 3, 0x12, 0x14 }[i % 4], $"camp{i}", $"esc{i}.asf", "")).ToList();
				var ui = new Interfaz { Fuentes = LasFuentes, Texto = _ => "" };
				var f = new FilePanel(ui, campanas, 0x123456);
				var flechas = f.Hijos.Valores().OfType<Button>().ToList();
				foreach (var q in c.GetProperty("flechas").EnumerateArray())
				{
					var v = q.GetProperty("v").GetInt32();
					if (q.GetProperty("op").GetString() == "posicion") f.Lista.Posicion = v;
					else { var b = flechas.First(h => h.Id == v); b.AlPulsar(b); }
				}

				foreach (var q in c.GetProperty("dibujos").EnumerateArray())
				{
					f.Estado = (ushort)q.GetProperty("estado").GetInt32();
					f.Lista.Velocidad = q.GetProperty("velocidad").GetInt32();
					var pos = q.GetProperty("posicion").GetInt32();
					f.Lista.Posicion = pos;
					var antes = (short)q.GetProperty("caracteres").GetInt32();
					ui.CaracteresDocumento = antes;
					f.Dibujar(new Sprites());
					var despues = q.GetProperty("despues").GetInt32();
					Assert.Equal(despues, ui.CaracteresDocumento);
					if (despues == -1 && antes != -1) reinicios++; else quietos++;
					f.Lista.Posicion = pos;
					f.AlLlegarActivo();
					Assert.Equal(q.GetProperty("lista").EnumerateArray().Select(x => x.GetInt32()), new[] { f.Lista.Direccion, f.Lista.Posicion, f.Lista.Destino });
				}
			}
			Assert.True(reinicios > 10 && quietos > 10, $"reinicios {reinicios}, quietos {quietos}");
		}

		sealed class Sprites : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) { }
			public void Vertical(int x, int y0, int y1, uint c) { }
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) { }
			public void Restaurar(int x0, int y0, int x1, int y1) { }
			public void Texto(int x, int y, string t, byte f, uint c, byte m) { }
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
			public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) { }
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
			public void SpriteRaton(int i, int x, int y, byte m) { }
		}

		static readonly Fuentes LasFuentes = Fuentes.Cargar(Recursos.ArsFonts());

		/// <summary>Cada tarjeta se dibuja con el marco y la imagen de su campaña (o sin campaña, solo el sprite de encima) en su centro, y al
		/// pulsarla con un rango menor al que pide la campaña sale el aviso con el título de ese rango; con rango suficiente pasa su escenario a
		/// la siguiente pantalla (la transición 0x40 a FUN_0044109e).</summary>
		[ConRecursosFact]
		public void LasTarjetasSeDibujanYSeEligenComoEnElExe()
		{
			int avisos = 0, elegidas = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var n = c.GetProperty("n").GetInt32();
				var campanas = Enumerable.Range(0, n).Select(i => new Campana((byte)i, (byte)new[] { 0, 3, 0x12, 0x14 }[i % 4], $"camp{i}", $"esc{i}.asf", "")).ToList();
				var ui = new Interfaz { Fuentes = LasFuentes };
				ui.Texto = id => id == 0x2ef ? "need %s!" : id >= 0x140 && id < 0x152 ? $"rank{id - 0x140}" : id >= 0x3f0 && id < 0x3f3 ? $"hi{id - 0x3de}" : "";
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var f = new FilePanel(ui, campanas, 0x123456);
				var tarjetas = f.Lista.Hijos.Valores().OfType<TarjetaCampana>().ToList();
				var exe = c.GetProperty("tarjetas").EnumerateArray().ToList();
				Assert.Equal(exe.Count, tarjetas.Count);
				for (int k = 0; k < tarjetas.Count; k++)
				{
					var t = tarjetas[k];
					var p = new Sprites();
					t.Dibujar(p);
					Assert.Equal(exe[k].GetProperty("sprites").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(v => v.ToString()))), p.Ops);
					foreach (var q in exe[k].GetProperty("clics").EnumerateArray())
					{
						var hecho = new List<string>();
						t.RangoPerfil = (byte)q.GetProperty("rango").GetInt32();
						t.AlElegir = e => hecho.Add($"transicion 64 64 4 {0x44109e} {e}");
						raiz.Hijos.Cursor = raiz.Hijos.Inicio.Sig;
						while (raiz.Hijos.Cuenta != 0) raiz.Hijos.Baja();
						t.Accion();
						if (ui.BuscarId(0xcf) is OkPanel ok)
							hecho.Add($"aviso {ok.Hijos.Valores().OfType<TextBox>().First().Cortado.TrimEnd((char)0)} 0");
						var esperado = q.GetProperty("fuera").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(v => v.ToString()))).ToList();
						var escenario = q.GetProperty("escenario").GetString();
						if (escenario != "") esperado = esperado.Select(x => x + " " + escenario).ToList();
						Assert.Equal(esperado, hecho);
						if (hecho[0].StartsWith("aviso")) avisos++; else elegidas++;
					}
				}
			}
			Assert.True(avisos > 3 && elegidas > 3, $"sin ejercer: {avisos} avisos, {elegidas} elegidas");
		}
	}

	/// <summary>Dibujo de una entrada de la lista de archivos (FUN_0046a718) contra el exe: Sala/datos/filedraw.json lo vuelca
	/// herramientas/sala-exe.py filedraw (granate = 9, colores 1–7).</summary>
	public class FileWinDibujoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "filedraw.json"))).RootElement;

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
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a} {f}");
			public void TextoMultilinea(int x, int y, int ancho, string t, byte f, uint c, byte a, bool cursor) => Ops.Add($"m {x} {y} {ancho} {t} {f} {c} {a} {cursor}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"sr {i} {x} {y} {m}");
		}

		static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

		/// <summary>El jugador pasa el ratón por las entradas de la lista: cada una escribe su nombre en su color con el contorno y el lugar
		/// del exe, y solo la que tiene el ratón encima pinta antes su fondo granate.</summary>
		[Fact]
		public void LaEntradaSeDibujaComoEnElExe()
		{
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6, Granate = 9 };
				var a = c.GetProperty("args").EnumerateArray().Select(v => (short)v.GetInt32()).ToArray();
				var w = new FileWin(ui, a[0], a[1], a[2], a[3], c.GetProperty("nombre").GetString(), c.GetProperty("color").GetUInt32(), 7);
				var dibujos = c.GetProperty("dibujos").EnumerateArray().ToArray();
				for (var i = 0; i < 2; i++)
				{
					w.Estado = (ushort)(w.Estado & ~4 | (i == 1 ? 4 : 0));
					var g = new Grabador();
					w.Dibujar(g);
					Assert.Equal(dibujos[i].EnumerateArray().Select(Op), g.Ops);
				}
			}
		}
	}

	/// <summary>Selector de escenario y partida (FUN_0043f8ad) contra el exe sin archivos: Sala/datos/gamepanel.json lo vuelca
	/// herramientas/sala-exe.py gamepanel para cargar y guardar en los cuatro modos de partida.</summary>
	public class GamePanelTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "gamepanel.json"))).RootElement;

		static readonly Dictionary<long, System.Type> Clases = new()
		{
			[0x4aac18] = typeof(GamePanel), [0x4b4688] = typeof(ScrollPanel), [0x4b3ff4] = typeof(SprWin), [0x4b47f4] = typeof(ScrollBtn),
			[0x496968] = typeof(SprButton), [0x4aad74] = typeof(FichaPartida), [0x4b3d8c] = typeof(Button),
		};

		static void Igual(JsonElement n, Win w, string donde)
		{
			var d = n.GetProperty("w").EnumerateArray().Select(v => v.GetInt64()).ToArray();
			Assert.True(Clases[d[0]] == w.GetType(), $"{donde}: {w.GetType().Name} en vez de 0x{d[0]:x}");
			long? cuarenta = w switch { SprWin s => s.Sprite, ScrollBtn b => b.Sprite, Button b => b.Texto, _ => null };
			Assert.Equal(d[1..9], new long[] { w.Id, w.X0, w.Y0, w.X1, w.Y1, w.Estado, w.Estilo, w.Ayuda });
			if (cuarenta != null)
				Assert.Equal(d[9], cuarenta.Value);
			if (!n.TryGetProperty("hijos", out var hijos))
				return;
			var mios = new List<Win>();
			for (var x = ((Panel)w).Hijos.Inicio.Sig; x != ((Panel)w).Hijos.Fin; x = x.Sig)
				mios.Add(x.Valor);
			var suyos = hijos.EnumerateArray().ToList();
			Assert.Equal(suyos.Count, mios.Count);
			for (var i = 0; i < mios.Count; i++)
				Igual(suyos[i], mios[i], $"{donde}/{i}");
		}

		/// <summary>El jugador abre el selector para cargar o para guardar en cada modo de partida: el panel, la lista, el fondo, las flechas,
		/// el botón de salir y las diez fichas vacías (con o sin botón según guarde) quedan donde y como los pone el exe.</summary>
		[Fact]
		public void ElSelectorSeArmaComoEnElExe()
		{
			foreach (var c in Datos.EnumerateArray())
			{
				var g = new GamePanel(new Interfaz(), c.GetProperty("guardar").GetInt32() != 0, c.GetProperty("modo").GetInt32());
				var campos = c.GetProperty("campos").EnumerateArray().Select(v => v.GetInt32()).ToArray();
				Assert.Equal(campos, new[] { g.Fichas.Cuenta, g.Fichas.X, g.Fichas.Y, g.Fichas.Minimo, g.Fichas.Guardar ? 1 : 0, g.Fichas.Boton69 ? 1 : 0,
					g.Fichas.Boton6a ? 1 : 0 });
				Igual(c.GetProperty("arbol"), g, $"guardar {campos[4]} modo {c.GetProperty("modo").GetInt32()}");
			}
		}
	}

	/// <summary>Lista de archivos (FUN_0046a4dd, FUN_0046a5c6, FUN_0046a665) contra el exe: Sala/datos/filelist.json lo vuelca
	/// herramientas/sala-exe.py filelist (60 listas, colores globales 1–7).</summary>
	public class ListaDeArchivosTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "filelist.json"))).RootElement;

		static readonly Dictionary<long, System.Type> Clases = new()
		{
			[0x4aa7d4] = typeof(Panel), [0x4b19f0] = typeof(FileList), [0x4b1b5c] = typeof(FileWin), [0x4b47f4] = typeof(ScrollBtn),
		};

		static void Igual(JsonElement n, Win w, string donde)
		{
			var d = n.GetProperty("w").EnumerateArray().Select(v => v.GetInt64()).ToArray();
			Assert.True(Clases[d[0]] == w.GetType(), $"{donde}: {w.GetType().Name} en vez de 0x{d[0]:x}");
			Assert.Equal(d[1..9], new long[] { w.Id, w.X0, w.Y0, w.X1, w.Y1, w.Estado, w.Estilo, w.Ayuda });
			if (n.TryGetProperty("archivo", out var a))
				Assert.Equal((a.GetString(), n.GetProperty("color").GetUInt32()), (((FileWin)w).Archivo, ((FileWin)w).Color));
			if (n.TryGetProperty("sprite", out var s))
				Assert.Equal(s.GetInt32(), ((ScrollBtn)w).Sprite);
			if (n.TryGetProperty("tope", out var t))
				Assert.Equal((t.GetInt32(), n.GetProperty("eje").GetInt32() != 0), (((ScrollPanel)w).Tope, ((ScrollPanel)w).EjeY));
			if (n.TryGetProperty("colores", out var c))
				Assert.Equal(c.EnumerateArray().Select(v => v.GetUInt32()), new[] { w.ColorFondo, w.ColorBordeAlt, w.ColorBorde });
			if (!n.TryGetProperty("hijos", out var hijos))
				return;
			var mios = new List<Win>();
			for (var x = ((Panel)w).Hijos.Inicio.Sig; x != ((Panel)w).Hijos.Fin; x = x.Sig)
				mios.Add(x.Valor);
			var suyos = hijos.EnumerateArray().ToList();
			Assert.Equal(suyos.Count, mios.Count);
			for (var i = 0; i < mios.Count; i++)
				Igual(suyos[i], mios[i], $"{donde}/{i}");
		}

		/// <summary>El jugador abre el explorador con archivos, carpetas y «..\»: cada entrada queda en su fila con su color y su ayuda, y la
		/// lista desplazable con el tope del exe cuando no caben.</summary>
		[Fact]
		public void LaListaDeArchivosEsComoLaDelExe()
		{
			var desbordadas = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var col = c.GetProperty("colores").EnumerateArray().Select(v => v.GetUInt32()).ToArray();
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], RojoClaro = col[4], RojoOscuro = col[5] };
				var a = c.GetProperty("args").EnumerateArray().Select(v => v.GetInt32()).ToArray();
				var lista = c.GetProperty("nombres").EnumerateArray().Select(v => v.GetString()).ToList();
				var p = FileList.Crear(ui, (ushort)a[0], (short)a[1], (short)a[2], (short)a[3], (short)a[4], (short)a[5], lista, col[6]);
				Assert.Empty(lista);
				Igual(c.GetProperty("arbol"), p, $"lista {a[0]}");
				desbordadas += c.GetProperty("arbol").GetProperty("hijos")[0].GetProperty("tope").GetInt32() < 0 ? 1 : 0;
			}

			Assert.True(desbordadas > 5, $"listas que no caben: {desbordadas}");
		}
	}

	/// <summary>Palanca START/EXIT de la sala (LeverPanel FUN_0044fa17 y sus vslots 0x18/0x70/0x74/0x84/0x154; LeverBtn FUN_0044fb55, 0xf4,
	/// 0x18) contra el exe: Sala/datos/palanca.json lo vuelca herramientas/sala-exe.py palanca (60 secuencias al azar).</summary>
	public class PalancaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "palanca.json"))).RootElement;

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
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a} {f}");
			public void TextoMultilinea(int x, int y, int ancho, string t, byte f, uint c, byte a, bool cursor) => Ops.Add($"m {x} {y} {ancho} {t} {f} {c} {a} {cursor}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"sr {i} {x} {y} {m}");
		}

		/// <summary>El anfitrión tira de la palanca hacia START o EXIT: la manija recorre sus cuadros uno por cuadro animado, y al llegar
		/// se acciona el botón de esa posición; pedida de vuelta, regresa a reposo sin accionar nada, como en el exe; y responde como el exe si está
		/// en reposo (0x70) y si llegó a la posición pedida (0x74).</summary>
		[Fact]
		public void LaPalancaSeMueveYAccionaComoEnElExe()
		{
			var acciones = 0;
			var consultas = new int[4];
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6, Texto = id => $"#{id}" };
				var llamadas = new List<string>();
				var p = new LeverPanel(ui, 0xa3, 0x1ea, 0x151, 0x4e, 0x82, 0x1e);
				var b1 = new LeverBtn(ui, 0x26, 0, 0, 0x4e, 0x41, 0xe, 0x1b, 0x28, 0xe, _ => llamadas.Add("empezar"), false);
				var b2 = new LeverBtn(ui, 0x27, 0, 0x41, 0x4e, 0x41, 0xf, 0x21, 0x28, 0x36, _ => llamadas.Add("salir"), true);
				p.Agregar(b1);
				p.Agregar(b2);
				foreach (var q in c.GetProperty("pasos").EnumerateArray())
				{
					ui.Animar = q.GetProperty("animar").GetInt32() != 0;
					llamadas.Clear();
					var g = new Grabador();
					switch (q.GetProperty("op").GetString())
					{
						case "pulsar0": b1.Accion(); break;
						case "pulsar1": b2.Accion(); break;
						case "dibujar": p.Dibujar(g); break;
						case "reposo": p.Estado |= 0x40; break;
						case "mostrar": b1.Estado &= 0xffef; break;
					}

					Assert.Equal(q.GetProperty("llamadas").EnumerateArray().Select(x => x.GetString()), llamadas);
					Assert.Equal(q.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(x =>
						x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetInt64().ToString()))), g.Ops);
					var k = q.GetProperty("consultas").EnumerateArray().Select(x => x.GetInt32() != 0).ToArray();
					Assert.Equal(k[0], p.PuedeDesactivarse());   // vslot 0x70: ¿en reposo?
					Assert.Equal(k[1], p.PuedeActivarse());      // vslot 0x74: ¿en la posición pedida?
					consultas[(k[0] ? 1 : 0) + (k[1] ? 2 : 0)]++;
					acciones += llamadas.Count;
				}
			}

			Assert.True(acciones > 20);
			Assert.All(consultas, n => Assert.True(n > 0, string.Join(",", consultas)));   // las dos respuestas de cada consulta
		}
	}

	/// <summary>Fichas del selector de partidas contra el exe: Sala/datos/selector.json lo vuelca herramientas/sala-exe.py selector
	/// (FUN_0043fd22, FUN_0043fd7a, FUN_0043fe18, FUN_0044032d, FUN_004402ef y el borrado FUN_0043f7f5 / FUN_0043f7b9 con la lista real de FUN_0043f8ad).</summary>
	public class SelectorSalaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "selector.json"))).RootElement;

		static readonly Fuentes LasFuentes = Fuentes.Cargar(Recursos.ArsFonts());

		static IEnumerable<Win> Hijos(Panel p)
		{
			for (var n = p.Hijos.Inicio.Sig; n != p.Hijos.Fin; n = n.Sig)
				yield return n.Valor;
		}

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

		/// <summary>El jugador abre el selector con cierto número de partidas, algunas que no se pueden leer, y borra la elegida (FUN_0043f7f5,
		/// a veces una ficha vacía o un número que no existe): cada ficha queda en la columna y fila del exe, con su número, su partida, sus
		/// botones (incluidos los viejos que esperan borrarse al reutilizar una caja vacía), la partida borrada del .far es la del exe, y la
		/// lista desplazable queda con el mismo tope.</summary>
		sealed class Grabador : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) { }
			public void Vertical(int x, int y0, int y1, uint c) { }
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r|{x0}|{y0}|{x1}|{y1}|{c}");
			public void Restaurar(int x0, int y0, int x1, int y1) { }
			public void Texto(int x, int y, string t, byte f, uint c, byte m) { }
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
			public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s|{i}|{x}|{y}|{m}");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c|{x}|{y}|{t}|{c}|{m}|{f}|{k}");
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
			public void SpriteRaton(int i, int x, int y, byte m) { }
			public void Imagen(object img, int x, int y, int w, int h, int alfa) => Ops.Add($"img|{img}|{x}|{y}|{w}|{h}");
		}

		/// <summary>Lo que el selector manda a la partida al guardar en una ficha: el formato del nombre, escribir la abierta y reiniciar.</summary>
		sealed class G : IGuardarPartida
		{
			public readonly List<string> Fuera = new();
			public string Nombre { get; set; } = "";
			public byte Modo { get; set; }
			public byte JugadoresRed => 0;
			public bool Bloqueado() => false;
			public void PedirGuardadoRed() { }
			public void Escribir(string ruta, bool editor) => Fuera.Add("escribir");
			public void IntegrarAlFar(string ruta, string far) { }
			public byte[] Descripcion { get; } = new byte[0x1e];
			public Set256 Permitidos { get; } = new();
			public System.Action Pantalla(uint f) => () => { };
			public void PonerPuntero(uint p, uint f) { }
			public uint MapaEditor => 0;
			public void PonerNombre(string nombre) => Nombre = nombre;
			public void Reiniciar() => Fuera.Add("reiniciar");
		}

		[ConRecursosFact]
		public void LasFichasQuedanComoEnElExe()
		{
			int reutilizadas = 0, pasos = 0, borradas = 0, sinBorrar = 0, pulsados = 0, dibujadas = 0, guardadas = 0, preguntas = 0;
			foreach (var caso in Datos.EnumerateArray())
			{
				// los textos del arnés: «#id»; los colores, los del arnés (0)
				var ui = new Interfaz { Blanco = 0, Negro = 0, Texto = id => $"#{id}", Fuentes = LasFuentes };
				var b = Ints(caso.GetProperty("banderas"));
				var s = new Selector(ui, new ScrollPanel(ui, 0x49, 0xd, 0x14, 0x266, 0x1b5, 0, 0, false))
				{
					Minimo = (short)caso.GetProperty("minimo").GetInt32(), Guardar = b[0] != 0, Boton69 = b[1] != 0, Boton6a = b[2] != 0,
				};
				var entradas = new Dictionary<int, object>();
				object Nueva(int i)
				{
					var d = Ints(caso.GetProperty("entradas").GetProperty(i.ToString()));
					return new OpenArsenal.Motor.Infra.EntradaPartida { Ancho = d[0], Alto = d[1], B0 = (byte)d[2], Nombre = $"Nombre{i}", Autor = $"Autor{i}", VistaPrevia = i };
				}
				object Entrada(JsonElement e) => e.ValueKind == JsonValueKind.Null ? null : entradas.TryAdd(e.GetInt32(), Nueva(e.GetInt32())) || true ? entradas[e.GetInt32()] : null;
				foreach (var p in caso.GetProperty("pasos").EnumerateArray())
				{
					var e = Entrada(p.GetProperty("entrada"));
					var antes = s.Lista.Hijos.Cuenta;
					var borrados = new List<object>();
					switch (p.GetProperty("op").GetString())
					{
						case "e": s.AgregarCaja(e); break;
						case "f": s.AgregarEntrada(e); break;
						case "b": s.BorrarElegida((short)p.GetProperty("elegida").GetInt32(), borrados.Add); break;
						case "p":   // el botón pulsado (por su índice entre los botones de las fichas; −1 = un objeto sin padre)
							var el = Ints(p.GetProperty("elegida"));
							var botones = Hijos(s.Lista).SelectMany(c => Hijos((Panel)c)).ToList();
							var pulsado = el[2] >= 0 ? botones[el[2]] : new Win(new Interfaz(), 0, 0, 0, 1, 1, 0, 0, 6, 0, 0, 0, 0, 0, 0);
							Assert.Equal(el[1], Selector.ElegirPorBoton(pulsado, (short)el[0]));
							pulsados++;
							break;
						case "g": case "G": case "q":   // guardar en una ficha: FUN_0043f857 / FUN_0043f874 (con la elegida) / FUN_0043f87e (el botón pulsado)
						{
							var g = new G { Modo = (byte)p.GetProperty("modo").GetInt32() };
							var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
							ui.Raiz = raiz;
							var op = p.GetProperty("op").GetString();
							if (op == "g")
							{
								s.NumeroElegido = (short)p.GetProperty("elegida").GetInt32();
								Guardar.GuardarEnFicha(g, s.NumeroElegido);
							}
							else if (op == "G")
							{
								s.NumeroElegido = (short)p.GetProperty("elegida").GetInt32();
								s.SobrescribirElegida(borrados.Add, g);
							}
							else
							{
								var elq = Ints(p.GetProperty("elegida"));
								var botonesq = Hijos(s.Lista).SelectMany(c => Hijos((Panel)c)).ToList();
								var pulsadoq = elq[2] >= 0 ? botonesq[elq[2]] : new Win(new Interfaz(), 0, 0, 0, 1, 1, 0, 0, 6, 0, 0, 0, 0, 0, 0);
								s.NumeroElegido = (short)elq[0];
								s.AlPulsarFicha(pulsadoq, borrados.Add, g);
								Assert.Equal(elq[1], (int)s.NumeroElegido);
							}

							var esperados = new List<string>();
							foreach (var f in p.GetProperty("fuera").EnumerateArray())
								if (f.ValueKind == JsonValueKind.String)
									esperados.Add(f.GetString());
								else   // la pregunta: su texto, su aceptar (FUN_0043f874) y sin cancelar
								{
									var a = f.EnumerateArray().ToArray();
									Assert.Equal(0x43f874, a[2].GetInt32());
									Assert.Equal(0, a[3].GetInt32());
									var q = Assert.IsType<OkPanel>(ui.BuscarId(0x5f));
									Assert.NotNull(q.Aceptar);
									Assert.Null(q.Cancelar);
									Assert.Equal(a[1].GetString(), Hijos(q).OfType<TextBox>().Single().Cortado);
									preguntas++;
								}
							Assert.Equal(esperados, g.Fuera);
							Assert.Equal(p.GetProperty("nombre").GetString(), g.Nombre == "" ? "" : g.Nombre);
							if (op != "q" || esperados.Count > 0)
								guardadas++;
							if (op == "G")
							{
								var borrad = p.GetProperty("borrados").EnumerateArray()
									.Select(x => entradas[int.Parse(x[0].GetString()[..2])]).ToList();
								Assert.Equal(borrad, borrados);
							}

							break;
						}
						default: s.Completar(); break;
					}

					if (p.GetProperty("op").GetString() == "f" && e != null && s.Lista.Hijos.Cuenta == antes)
						reutilizadas++;
					if (p.GetProperty("op").GetString() == "b")
					{
						// el exe borra del .far por el nombre de la entrada («NNsaved.gam», NN = su índice en el arnés)
						var esperado = p.GetProperty("borrados").EnumerateArray()
							.Select(x => { Assert.Equal("arsenal2.far", x[1].GetString()); return entradas[int.Parse(x[0].GetString()[..2])]; }).ToList();
						Assert.Equal(esperado, borrados);
						if (esperado.Count > 0) borradas++; else sinBorrar++;
					}
					Assert.Equal(Ints(p.GetProperty("contadores")), new int[] { s.Cuenta, s.X, s.Y, s.Minimo });
					Assert.Equal(p.GetProperty("tope").GetInt32(), s.Lista.Tope);
					var cajas = new List<FichaPartida>();
					foreach (var w in Hijos(s.Lista))
						cajas.Add((FichaPartida)w);
					var esperadas = p.GetProperty("cajas").EnumerateArray().ToList();
					Assert.Equal(esperadas.Count, cajas.Count);
					for (var i = 0; i < cajas.Count; i++)
					{
						var c = cajas[i];
						var x = esperadas[i];
						var ent = x.GetProperty("entrada");
						Assert.Equal(Ints(x.GetProperty("rect")), new int[] { c.X0, c.Y0, c.X1, c.Y1 });
						Assert.Equal((x.GetProperty("id").GetInt32(), x.GetProperty("numero").GetInt32()), (c.Id, (int)c.Numero));
						Assert.Same(ent.ValueKind == JsonValueKind.Null ? null : entradas[ent.GetInt32()], c.Entrada);
						var botones = new List<int[]>();
						foreach (var w in Hijos(c))
							botones.Add(new int[] { w.Id, w.X0, w.Y0, w.X1, w.Y1, w.Ayuda, w.Estado });
						Assert.Equal(x.GetProperty("botones").EnumerateArray().Select(Ints).ToList(), botones);
					}

					pasos++;
				}

				// el dibujo de cada caja al final (FUN_0043ffaa): sprites, rectángulos, textos con sombra y la vista previa
				var cajasFin = Hijos(s.Lista).ToList();
				var dib = caso.GetProperty("dibujos").EnumerateArray().ToList();
				Assert.Equal(dib.Count, cajasFin.Count);
				for (int k = 0; k < cajasFin.Count; k++)
				{
					var g = new Grabador();
					cajasFin[k].Dibujar(g);
					var exe = dib[k].EnumerateArray().Select(o => string.Join("|", o.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()))).ToList();
					Assert.True(exe.SequenceEqual(g.Ops), $"caja {k}: exe [{string.Join("; ", exe)}] remake [{string.Join("; ", g.Ops)}]");
					dibujadas += g.Ops.Count(o => o.StartsWith("img"));
				}
			}

			Assert.True(pasos > 300 && reutilizadas > 10 && borradas > 5 && sinBorrar > 10 && pulsados > 10 && dibujadas > 20 && guardadas > 10 && preguntas > 3,
				$"pasos {pasos}, cajas vacías reutilizadas {reutilizadas}, borradas {borradas}, elegidas sin partida {sinBorrar}, pulsados {pulsados}, guardadas {guardadas}, preguntas {preguntas}");
		}
	}

	/// <summary>Guardar la partida desde el HUD contra el exe: Widgets/datos/guardar.json lo vuelca herramientas/widgets-exe.py guardar
	/// (FUN_00475d26, FUN_00475cf9, FUN_00475c69, FUN_00475a6a y FUN_00475ce1 con el escritor, el .far, el cuadro del nombre, la red y la
	/// salida con fundido enganchados).</summary>
	public class GuardarTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "guardar.json"))).RootElement;
		static readonly Fuentes LasFuentes = Fuentes.Cargar(Recursos.ArsFonts());

		sealed class D : IGuardarPartida, ISalidaConFundido
		{
			public readonly List<string> Fuera = new();
			public string Nombre { get; set; }
			public byte Modo { get; set; }
			public byte JugadoresRed { get; set; }
			public bool Bloqueo;
			public bool Bloqueado() { Fuera.Add("bloqueo"); return Bloqueo; }
			public void PedirGuardadoRed() { Fuera.Add("red 1"); Fuera.Add("red-byte"); }
			public void Escribir(string ruta, bool editor) => Fuera.Add($"escribir {ruta} {(editor ? 1 : 0)}");
			public void IntegrarAlFar(string ruta, string far) => Fuera.Add($"far {ruta} {far}");
			public byte[] Descripcion { get; } = new byte[0x1e];
			public Set256 Permitidos { get; } = new();
			public readonly List<uint> Pedidas = new();
			public System.Action Pantalla(uint f) { Pedidas.Add(f); return () => { }; }
			public readonly uint[] Punteros = { 0x7777, 0x7777, 0x7777 };
			public void PonerPuntero(uint p, uint f) => Punteros[p == 0x4bc1a0 ? 0 : p == 0x4bc198 ? 1 : 2] = f;
			public uint MapaEditor => 0;
			public void PonerNombre(string nombre) => Nombre = nombre;
			public void Reiniciar() => Fuera.Add("reiniciar");
			public Mezclador Mezclador { get; } = new();
			public bool Pulso => false;
			public void DetenerRocola() { }
		}

		/// <summary>Guardar escribe la partida abierta en «nombre.gam» (o «.map» en el editor, salvo el modo 0x20) y la integra al .far; sin
		/// nombre pide la descripción (cuadro 0x11e) como «Guardar como», con varios jugadores en red se pide a la red y el bloqueo de versión
		/// lo para todo; al nombrarla, el selector para guardar queda programado y se sale con fundido.</summary>
		[ConRecursosFact]
		public void GuardarLaPartidaEsComoEnElExe()
		{
			int escritas = 0, pedidas = 0, red = 0, nombradas = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Texto = _ => "", Fuentes = LasFuentes };
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var d = new D { Nombre = c.GetProperty("nombre").GetString(), Modo = (byte)c.GetProperty("modo").GetInt32(),
					JugadoresRed = (byte)c.GetProperty("red").GetInt32(), Bloqueo = c.GetProperty("bloqueo").GetInt32() != 0 };
				var esperado = new List<string>();
				foreach (var f in c.GetProperty("fuera").EnumerateArray())
				{
					var a = f.EnumerateArray().ToArray();
					switch (a[0].GetString())
					{
						case "pedir":
							Assert.Equal(new[] { 0x1d, 0x475ce1, 0x390, 0x11e }, new[] { a[2].GetInt32(), a[3].GetInt32(), a[4].GetInt32(), a[6].GetInt32() });
							esperado.Add("pedir"); break;
						case "fundido":
							Assert.Equal(new[] { 0x475c99, 0x41f223 }, new[] { a[1].GetInt32(), a[2].GetInt32() });
							esperado.Add("fundido"); break;
						case "red": esperado.Add($"red {a[1].GetInt32()}"); break;
						default: esperado.Add(string.Join(" ", a.Select(x => x.ToString()))); break;
					}
				}
				string ruta = null;
				switch (c.GetProperty("op").GetInt32())
				{
					case 0x475d26: Guardar.Rapido(ui, d, d); break;
					case 0x475cf9: Guardar.Como(ui, d, d); break;
					case 0x475c69: Guardar.EscribirAbierta(d); break;
					case 0x475a6a: ruta = Guardar.Ruta(d); break;
					default: Guardar.AlNombrar(ui, d, d); break;
				}
				if (ui.BuscarId(0x11e) is OkPanel) d.Fuera.Add("pedir");
				if (ui.Manejador != null && d.Pedidas.SequenceEqual(new uint[] { 0x00475c99, 0x0041f223 })) d.Fuera.Add("fundido");
				Assert.Equal(esperado, d.Fuera);
				if (c.GetProperty("op").GetInt32() == 0x475a6a)
				{
					Assert.Equal(c.GetProperty("devuelve").GetInt32() != 0, ruta != null);
					Assert.Equal(c.GetProperty("ruta").GetString(), ruta ?? "");
				}
				Assert.Equal(c.GetProperty("punteros").EnumerateArray().Select(x => (uint)x.GetInt32()), d.Punteros);
				escritas += d.Fuera.Count(x => x.StartsWith("escribir"));
				pedidas += d.Fuera.Count(x => x == "pedir");
				red += d.Fuera.Count(x => x == "red 1");
				nombradas += d.Fuera.Count(x => x == "fundido");
			}
			Assert.True(escritas > 10 && pedidas > 10 && red > 5 && nombradas > 10, $"escritas {escritas}, pedidas {pedidas}, red {red}, nombradas {nombradas}");
		}
	}
}
