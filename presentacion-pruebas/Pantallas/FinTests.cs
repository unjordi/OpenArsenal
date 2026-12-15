using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets
{
	// Banco «Fin de partida»: cuaderno, filas, conteo y libro de récords contra volcados del exe (Widgets/datos/*.json: herramientas/sala-exe.py cuaderno y filas, herramientas/widgets-exe.py libro).
	public class FinTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "filas-cuaderno.json"))).RootElement;

		sealed class Grabador : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) { }
			public void Vertical(int x, int y0, int y1, uint c) { }
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) { }
			public void Restaurar(int x0, int y0, int x1, int y1) { }
			public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add($"t|{x}|{y}|{t}|{f}|{c}|{m}");
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
			public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s|{i}|{x}|{y}|{m}");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) { }
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
			public void SpriteRaton(int i, int x, int y, byte m) { }
		}

		/// <summary>Una fila nace con su icono, su texto y su primera sub-línea; las entradas siguientes se suman a la última sub-línea si es la
		/// misma víctima, abren otra debajo si no, y se rechazan si son de otra fila; la fila crece con sus sub-líneas y se dibuja (icono,
		/// texto, puntos, cuenta, marcas con su factor) como en el exe.</summary>
		[Fact]
		public void LasFilasSeArmanYSeDibujanComoEnElExe()
		{
			var medidas = Datos.GetProperty("medidas").EnumerateArray().Select(m => ((short)m[0].GetInt32(), (short)m[1].GetInt32())).ToArray();
			int subs = 0, sumas = 0, rechazos = 0, negativos = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = 0x111, Gris = 0x222, Blanco = 0x333, Verde = 0x444, GrisOscuro = 0x777, Azul = 0xbbb, Rojo = 0x999,
					Texto = id => $"T{id}", ColorJugador = (j, t) => (uint)(0x10000 | j << 8 | t), Tam4 = i => medidas[i] };
				var pr = c.GetProperty("primera").EnumerateArray().Select(x => x.GetInt32()).ToArray();
				var f = new FilaCuaderno(ui, (byte)c.GetProperty("cat").GetInt32(), (byte)c.GetProperty("sub").GetInt32(), (byte)pr[0], (short)pr[1], (byte)pr[2],
					(short)c.GetProperty("y").GetInt32());
				foreach (var m in c.GetProperty("mas").EnumerateArray())
				{
					var v = m.EnumerateArray().Select(x => x.GetInt32()).ToArray();
					bool r = f.Fundir(v[0], (byte)v[1], (byte)v[2], (short)v[3], (byte)v[4]);
					Assert.Equal(v[5] != 0, r);
					if (r) sumas++; else rechazos++;
				}
				Assert.Equal(c.GetProperty("estado").GetInt32(), (int)f.Estado);
				Assert.Equal(c.GetProperty("campos").EnumerateArray().Select(x => x.GetInt32()), new[] { (int)f.Categoria, f.Subtipo, f.Icono, f.Marca, f.TextoFila });
				var mias = f.Hijos.Valores().OfType<SubLineaCuaderno>().ToList();
				var suyas = c.GetProperty("subs").EnumerateArray().ToList();
				Assert.True(suyas.Count == mias.Count, $"cat {f.Categoria} sub {f.Subtipo}: exe {suyas.Count} subs [{string.Join(",", suyas.Select(x => x.GetProperty("victima").GetInt32() + ":" + x.GetProperty("puntos").GetInt32()))}] remake [{string.Join(",", mias.Select(x => x.Victima + ":" + x.Puntos))}] primera {string.Join(",", pr)} mas {c.GetProperty("mas")}");
				for (int k = 0; k < mias.Count; k++)
				{
					var e = suyas[k]; var s = mias[k];
					Assert.True(e.GetProperty("rect").EnumerateArray().Select(x => x.GetInt32()).SequenceEqual(new[] { (int)s.X0, s.Y0, s.X1, s.Y1 }),
						$"sub {k} de cat {f.Categoria}: exe {e} remake [{s.X0} {s.Y0} {s.X1} {s.Y1}] marcas {s.Marcas.Count} ancho {s.AnchoMarca} alto {s.AltoMarca}");
					Assert.Equal((e.GetProperty("victima").GetInt32(), e.GetProperty("puntos").GetInt32(), e.GetProperty("cursor").GetInt32(), e.GetProperty("marca").GetInt32()),
						((int)s.Victima, s.Puntos, (int)s.Cursor, (int)s.Marca));
					Assert.Equal(e.GetProperty("marcas").EnumerateArray().Select(x => x.GetInt32()), s.Marcas.Select(x => (int)x));
					if (s.Puntos < 0) negativos++;
				}
				subs += mias.Count;
				Assert.Equal(c.GetProperty("rect").EnumerateArray().Select(x => x.GetInt32()), new[] { (int)f.X0, f.Y0, f.X1, f.Y1 });
				var g = new Grabador();
				f.Dibujar(g);
				var exe = c.GetProperty("dibujo").EnumerateArray().Select(o => o[0].GetString() == "s"
					? $"s|{o[1].GetInt32()}|{o[2].GetInt32()}|{o[3].GetInt32()}|{o[4].GetInt32()}"
					: $"t|{o[1].GetInt32()}|{o[2].GetInt32()}|{o[3].GetString()}|{o[4].GetInt32()}|{o[5].GetInt64()}|{o[6].GetInt32()}").ToList();
				Assert.True(exe.SequenceEqual(g.Ops), $"fila {f.Categoria}: exe [{string.Join("; ", exe)}] remake [{string.Join("; ", g.Ops)}]");
			}
			Assert.True(subs > 60 && sumas > 50 && rechazos > 5 && negativos > 5, $"{subs} sub-líneas, {sumas} sumas, {rechazos} rechazos, {negativos} negativas");
		}
	

		static readonly JsonElement DatosLibro = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "libro.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
		static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

		sealed class GrabadorLibro : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add($"h {x0} {y} {x1} {c}");
			public void Vertical(int x, int y0, int y1, uint c) => Ops.Add($"v {x} {y0} {y1} {c}");
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r {x0} {y0} {x1} {y1} {c}");
			public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add($"f {x0} {y0} {x1} {y1}");
			public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add($"x {x} {y} {f} {c} {m}");
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add($"b {x} {y} {t} {c} {m} {f}");
			public void Sprite(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
			public void SpriteEscalado(int b, int i, int x, int y, byte e, byte m) => Ops.Add($"e {b} {i} {x} {y} {e} {m}");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"t {x} {y} {t} {f} {c} {a}");
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"raton {i} {x} {y} {m}");
		}

		sealed class LibroFalso : ILibroRecords
		{
			public LibroRecords Libro { get; set; }
			public int Puesto { get; set; }
			public System.Action Despues { get; } = () => { };
			public int Estado => 0x100;
			public uint Banderas => 0;
			public IEnumerable<Campana> Campanas => new List<Campana>();
			public readonly Dictionary<System.Action, uint> Funciones = new();
			public System.Action Funcion(uint f) { System.Action a = () => { }; Funciones[a] = f; return a; }
		}

		static LibroRecords.Entrada Entrada(byte[] e) => new()
		{
			Nombre = e[0..20], B1 = e[0x14], B2 = e[0x15], Ciudad = e[0x16..0x28], B3 = e[0x28], B4 = e[0x29], Puntos = System.BitConverter.ToUInt32(e, 0x2c),
		};

		/// <summary>El libro abre en la página del puesto nuevo (la última si no llega; negativa con el libro vacío, como el exe), entra
		/// deslizándose y dibuja sus páginas, cada entrada con su galón, ideología, ciudad, cinta, estrellas, grado, puesto y puntos, los nombres
		/// en un color que avanza en vaivén y el puesto nuevo parpadeando; los botones de página la cambian hasta su límite.</summary>
		[ConRecursosFact]
		public void ElLibroDeRecordsEsComoElDelExe()
		{
			var col = Ints(DatosLibro.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			int conBotones = 0, cambios = 0, parpadeos = 0, k = 0, cierres = 0, llegan = 0;
			foreach (var c in DatosLibro.GetProperty("casos").EnumerateArray())
			{
				var g = c.GetProperty("datos");
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], GrisOscuro = 0x777, Azul = 0xbbb, Rojo = 0x999,
					Fuentes = fuentes, Animar = g.GetProperty("animar").GetInt32() != 0 };
				ui.Texto = id => $"T{id}";
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var lr = new LibroRecords();
				foreach (var e in g.GetProperty("entradas").EnumerateArray()) lr.Entradas.Add(Entrada(Ints(e).Select(v => (byte)v).ToArray()));
				var d = new LibroFalso { Libro = lr, Puesto = (short)g.GetProperty("puesto").GetInt32() };
				PantallaLibro.Abrir(ui, d);
				var libro = (BookObj)raiz.Hijos.Valores().First();
				Assert.Equal(Ints(c.GetProperty("creado")), new int[] { libro.Pagina, libro.Ultima, libro.Hijos.Cuenta });
				if (libro.Hijos.Cuenta > 0) conBotones++;
				var inter = Ints(g.GetProperty("intermitencia"));
				int pulsa = g.GetProperty("pulsa").GetInt32(), j = 0;
				foreach (var q in c.GetProperty("cuadros").EnumerateArray())
				{
					string donde = $"caso {k} cuadro {j}";
					ui.Intermitencia = inter[j] != 0;
					ui.Sonidos.Clear();
					if (!d.Funciones.ContainsKey(ui.Manejador)) ui.Manejador();
					int antes = libro.Pagina;
					if (j == 30 && pulsa >= 0 && libro.Hijos.Cuenta > pulsa) libro.Hijos.Valores().ElementAt(pulsa).Accion();
					if (j == 35 && g.GetProperty("cierra").GetInt32() != 0) { raiz.Hijos.Valores().ElementAt(1).Accion(); cierres++; }
					if (libro.Pagina != antes) cambios++;
					var p = new GrabadorLibro();
					raiz.Dibujar(p);
					var ed = q.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
					string man = ui.Manejador == d.Despues ? "despues" : d.Funciones.ContainsKey(ui.Manejador) ? "otro" : "paso";
					Assert.True(q.GetProperty("man").GetString() == man, $"{donde}: manejador exe {q.GetProperty("man").GetString()} · remake {man}");
					if (man == "despues") llegan++;
					Assert.Equal(Ints(q.GetProperty("libro")), new int[] { libro.Pagina, libro.Color, libro.Paso, libro.Espera, libro.X0 });
					Assert.Equal(q.GetProperty("sonidos").EnumerateArray().Select(Ints).Select(v => (v[0], v[1])), ui.Sonidos.Select(t => ((int)t.Id, t.X)));
					if (!ui.Intermitencia && d.Puesto >= 0) parpadeos++;
					j++;
				}
				k++;
			}
			Assert.True(conBotones > 4 && cambios > 2 && parpadeos > 100 && cierres > 5 && llegan > 0,
				$"sin ejercer: {conBotones} con botones, {cambios} cambios de página, {parpadeos} parpadeos, {cierres} cierres, {llegan} cuadros tras cerrar");
		}
	

		static readonly JsonElement DatosCuaderno = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "cuaderno.json"))).RootElement;

		static readonly Dictionary<long, System.Type> Clases = new()
		{
			[0x4b0a4c] = typeof(Cuaderno), [0x4b4688] = typeof(ScrollPanel), [0x4b47f4] = typeof(ScrollBtn), [0x4b0bc0] = typeof(FichaJugador),
		};

		sealed class GrabadorCuaderno : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add("h");
			public void Vertical(int x, int y0, int y1, uint c) => Ops.Add("v");
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add("r");
			public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add("f");
			public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add($"t|{x}|{y}|{t}|{f}|{c}|{m}");
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add("b");
			public void Sprite(int i, int x, int y, byte m) => Ops.Add("s");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add("c");
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add("a");
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add("m");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add("s");
			public void SpriteEscalado(int banco, int cuadro, int x, int y, byte escala, byte modo) => Ops.Add($"e|{banco}|{cuadro}|{x}|{y}|{escala}|{modo}");
		}

		/// <summary>Los registros de la partida como los sembró el arnés; anota lo que el cuaderno pide (resumen, alta en el libro).</summary>
		sealed class Partida : IDatosCuaderno
		{
			readonly JsonElement c;
			public readonly List<string> Llamadas = new();
			public byte ComandanteLocal;
			public string NombreLocal;
			JsonElement R(int j) => c.GetProperty("registros")[j];
			bool B(string k, int j) => c.GetProperty(k)[j].GetInt32() != 0;

			public Partida(JsonElement caso)
			{
				c = caso;
				ComandanteLocal = (byte)R(Local).GetProperty("comandante").GetInt32();
				NombreLocal = R(Local).GetProperty("nombre").GetString();
			}

			public int Local => c.GetProperty("local").GetInt32();
			public ushort Banderas35a => (ushort)c.GetProperty("banderas").GetInt32();
			public bool Presente(int j) => R(j).GetProperty("presente").GetInt32() != 0;
			public byte Nacion(int j) => (byte)R(j).GetProperty("nacion").GetInt32();
			public byte Comandante(int j) => j == Local ? ComandanteLocal : (byte)R(j).GetProperty("comandante").GetInt32();
			public string Nombre(int j) => j == Local ? NombreLocal : R(j).GetProperty("nombre").GetString();
			public byte Rango(int j) => (byte)R(j).GetProperty("rango").GetInt32();
			public byte Ideologia(int j) => (byte)R(j).GetProperty("ideologia").GetInt32();
			public byte Nivel(int j) => (byte)R(j).GetProperty("nivel").GetInt32();
			public int Territorio(int j) => R(j).GetProperty("territorio").GetInt32();
			public int Total(int j) => R(j).GetProperty("total").GetInt32();
			public int Maximo => c.GetProperty("maximo").GetInt32();
			public bool Derrotado(int j) => B("derrotado", j);
			public bool Gano(int j) => B("gano", j);
			public bool CuentaComoGanador(int j) => B("cuenta", j);
			public void PerfilAlLocal()
			{
				ComandanteLocal = (byte)c.GetProperty("perfil").GetProperty("comandante").GetInt32();
				NombreLocal = c.GetProperty("perfil").GetProperty("nombre").GetString();
			}
			public void Resumen(int j) => Llamadas.Add($"resumen {j}");
			public void AltaLibro(int j) => Llamadas.Add($"alta {j}");
		}

		static Interfaz NuevaUi() => new()
		{
			Negro = 0x111, Gris = 0x222, Blanco = 0x333, Verde = 0x444, GrisOscuro = 0x777, Azul = 0xbbb, Rojo = 0x999,
			Texto = id => $"T{id}", ColorJugador = (j, t) => (uint)(0x10000 | j << 8 | t), ColoresDificultad = new uint[8],
		};

		static void Igual(JsonElement n, Win w, string donde)
		{
			var d = n.GetProperty("w").EnumerateArray().Select(v => v.GetInt64()).ToArray();
			Assert.True(Clases[d[0]] == w.GetType(), $"{donde}: {w.GetType().Name} en vez de 0x{d[0]:x}");
			Assert.Equal(d[1..9], new long[] { w.Id, w.X0, w.Y0, w.X1, w.Y1, w.Estado, w.Estilo, w.Ayuda });
			if (w is ScrollBtn b)
				Assert.Equal(d[9], b.Sprite);
			if (w is FichaJugador f)
			{
				Assert.Equal(d[9], f.Jugador);
				Assert.Equal(d[11], (long)f.Resultado);
			}
			if (!n.TryGetProperty("hijos", out var hijos))
				return;
			var mios = ((Panel)w).Hijos.Valores().Cast<Win>().ToList();
			var suyos = hijos.EnumerateArray().ToList();
			Assert.Equal(suyos.Count, mios.Count);
			for (var i = 0; i < mios.Count; i++)
				Igual(suyos[i], mios[i], $"{donde}/{i}");
		}

		/// <summary>Al terminar la partida se arma el cuaderno: el panel, su lista y flechas y una ficha por campamento presente (con su
		/// resultado) quedan como en el exe; el perfil pasa al registro del local; el resumen se pide para cada presente en orden y el alta en
		/// el libro para cada presente que alcanzó el máximo; queda elegida la ficha del local con su nivel, su texto, su factor, su territorio
		/// y la lista vacía, como en el exe.</summary>
		[Fact]
		public void ElCuadernoSeArmaComoEnElExe()
		{
			int altas = 0, fichas = 0;
			foreach (var c in DatosCuaderno.EnumerateArray())
			{
				var datos = new Partida(c);
				var cu = new Cuaderno(NuevaUi(), datos);
				Igual(c.GetProperty("arbol"), cu, $"local {datos.Local}");
				var exeLlamadas = c.GetProperty("llamadas").EnumerateArray().Select(l => $"{l[0].GetString()} {l[1].GetInt32()}").ToList();
				Assert.Equal(exeLlamadas, datos.Llamadas);
				var rl = c.GetProperty("registro_local");
				Assert.Equal(rl[0].GetInt32(), datos.Comandante(datos.Local));
				Assert.Equal(rl[1].GetString(), datos.Nombre(datos.Local));
				var f = c.GetProperty("ficha");
				Assert.Equal(new object[] { f[0].GetInt32(), f[1].GetInt32(), f[2].GetInt32(), f[3].GetInt64(), f[4].GetInt32(), f[5].GetInt32(), f[6].GetInt32(),
					f[7].GetInt32(), f[8].GetInt32(), f[9].GetString() },
					new object[] { (int)cu.Jugador, (int)cu.Fase, (int)cu.Nivel, (long)cu.ColorNivel, cu.CuentaGanador ? 1 : 0, cu.Derrotado ? 1 : 0, cu.Territorio,
					cu.Espera, (int)cu.TextoNivel, cu.FactorNivel });
				Assert.Equal(f[10].EnumerateArray().Select(v => v.GetInt32()), new[] { cu.Lista.Direccion, cu.Lista.Posicion, cu.Lista.Tope, cu.Lista.Velocidad });
				Assert.Equal(f[11].GetInt32(), cu.Lista.Hijos.Count);
				altas += exeLlamadas.Count(l => l.StartsWith("alta"));
				fichas += cu.Hijos.Valores().OfType<FichaJugador>().Count(x => x.Resultado != 0);
			}

			Assert.True(altas > 0 && fichas > 0, $"{altas} altas, {fichas} fichas con resultado");
		}

		/// <summary>El encabezado del cuaderno (retratos, nombre, nación, rango, actitud, rótulos, contadores, nivel, resultado, bono y total)
		/// se dibuja como en el exe para cada estado del panel: fases 0–3, con y sin bono, total positivo o negativo, ganador o no, derrotado o
		/// no, el local o no.</summary>
		[Fact]
		public void ElEncabezadoSeDibujaComoEnElExe()
		{
			var n = 0;
			var ramas = new HashSet<string>();
			foreach (var c in DatosCuaderno.EnumerateArray())
			{
				var datos = new Partida(c);
				var cu = new Cuaderno(NuevaUi(), datos);
				foreach (var e in c.GetProperty("dibujos").EnumerateArray())
				{
					cu.ElegirFicha((byte)e.GetProperty("jugador").GetInt32());
					cu.Fase = (byte)e.GetProperty("fase").GetInt32();
					cu.Bono = e.GetProperty("bono").GetInt32();
					cu.Total = e.GetProperty("total").GetInt32();
					cu.CuentaGanador = e.GetProperty("cuenta").GetInt32() != 0;
					cu.Derrotado = e.GetProperty("derrotado").GetInt32() != 0;
					var k = e.GetProperty("cont").EnumerateArray().Select(v => v.GetInt32()).ToArray();
					(cu.UnidadesDestruidas, cu.EdificiosDestruidos, cu.UnidadesPerdidas, cu.EdificiosPerdidos) = (k[0], k[1], k[2], k[3]);
					var g = new GrabadorCuaderno();
					cu.Dibujar(g);
					// el arnés vuelca lo que sigue a los hijos: se quitan los dibujos de las fichas (los mide LasFichasSeDibujanYSeEligen…)
					var resto = new List<string>(g.Ops);
					foreach (var fi in cu.Hijos.Valores().OfType<FichaJugador>())
					{
						var gf = new GrabadorCuaderno();
						fi.Dibujar(gf);
						foreach (var o in gf.Ops) resto.Remove(o);
					}
					var mios = resto.SkipWhile(o => !o.StartsWith("e|")).ToList();
					var suyos = e.GetProperty("ops").EnumerateArray().Select(o => o[0].GetString() == "e"
						? $"e|{o[1].GetInt32()}|{o[2].GetInt32()}|{o[3].GetInt32()}|{o[4].GetInt32()}|{o[5].GetInt32()}|{o[6].GetInt32()}"
						: $"t|{o[1].GetInt32()}|{o[2].GetInt32()}|{o[3].GetString()}|{o[4].GetInt32()}|{o[5].GetInt64()}|{o[6].GetInt32()}").ToList();
					Assert.True(suyos.SequenceEqual(mios), $"fase {cu.Fase} jugador {cu.Jugador}: exe [{string.Join("; ", suyos)}] remake [{string.Join("; ", mios)}]");
					ramas.Add($"f{System.Math.Min((int)cu.Fase, 2)} g{(cu.CuentaGanador ? 1 : 0)} b{(cu.Bono != 0 ? 1 : 0)} d{(cu.Derrotado ? 1 : 0)} l{(cu.Jugador == datos.Local ? 1 : 0)}");
					n++;
				}
			}

			Assert.Equal(180, n);
			Assert.True(ramas.Count >= 20, $"{ramas.Count} combinaciones de ramas");
		}

		/// <summary>Cada ficha se dibuja como en el exe (marco del color del jugador bajo el ratón, retratos, resultado y total con la fuente
		/// vigente, ocultos para el máximo con la intermitencia encendida) y al pulsarla el cuaderno pasa a su jugador.</summary>
		[ConRecursosFact]
		public void LasFichasSeDibujanYSeEligenComoEnElExe()
		{
			int n = 0, marcos = 0, textos = 0;
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			foreach (var c in DatosCuaderno.EnumerateArray())
			{
				var datos = new Partida(c);
				var ui = NuevaUi();
				ui.Fuentes = fuentes;
				var cu = new Cuaderno(ui, datos);
				var fichas = cu.Hijos.Valores().OfType<FichaJugador>().ToList();
				var exe = c.GetProperty("fichas").EnumerateArray().ToList();
				Assert.Equal(exe.Count, fichas.Count);
				for (int k = 0; k < fichas.Count; k++)
				{
					var e = exe[k];
					var f = fichas[k];
					Assert.Equal(e.GetProperty("jugador").GetInt32(), f.Jugador);
					f.Estado = (ushort)((f.Estado & ~4) | (e.GetProperty("bajo").GetInt32() != 0 ? 4 : 0));
					ui.Intermitencia = e.GetProperty("inter").GetInt32() != 0;
					fuentes.Elegir((byte)e.GetProperty("fuente").GetInt32());
					var g = new GrabadorCuaderno();
					f.Dibujar(g);
					var suyos = e.GetProperty("ops").EnumerateArray().Select(o => o[0].GetString() switch
					{
						"e" => $"e|{o[1].GetInt32()}|{o[2].GetInt32()}|{o[3].GetInt32()}|{o[4].GetInt32()}|{o[5].GetInt32()}|{o[6].GetInt32()}",
						"t" => $"t|{o[1].GetInt32()}|{o[2].GetInt32()}|{o[3].GetString()}|{o[4].GetInt32()}|{o[5].GetInt64()}|{o[6].GetInt32()}",
						_ => "r",
					}).ToList();
					Assert.True(suyos.SequenceEqual(g.Ops), $"ficha {f.Jugador}: exe [{string.Join("; ", suyos)}] remake [{string.Join("; ", g.Ops)}]");
					f.Accion();
					Assert.Equal(e.GetProperty("elegido").GetInt32(), cu.Jugador);
					marcos += g.Ops.Count(o => o == "r"); textos += g.Ops.Count(o => o.StartsWith("t|"));
					n++;
				}
			}

			Assert.True(n > 50 && marcos > 5 && textos > 5, $"{n} fichas, {marcos} marcos, {textos} textos");
		}
	

		sealed class DatosCuadernoConteo : IDatosCuaderno
		{
			public int Local => 0;
			public ushort Banderas35a => 0;
			public int Maximo => 0;
			public bool Presente(int j) => j == 0;
			public byte Nacion(int j) => 0;
			public byte Comandante(int j) => 0;
			public string Nombre(int j) => "x";
			public byte Rango(int j) => 0;
			public byte Ideologia(int j) => 0;
			public byte Nivel(int j) => 3;
			public int Territorio(int j) => 5;
			public int Total(int j) => 0;
			public bool Derrotado(int j) => false;
			public bool Gano(int j) => true;
			public bool CuentaComoGanador(int j) => true;
			public void PerfilAlLocal() { }
			public void Resumen(int j) { }
			public void AltaLibro(int j) { }
			public List<ConteoFin.Entrada> Entradas = new();
			public int Bono = 700;
			public ConteoFin Conteo(int j) => new(Entradas, j, () => Bono);
		}

		static Interfaz Ui() => new()
		{
			Negro = 1, Gris = 2, Blanco = 3, Verde = 4, GrisOscuro = 7, Azul = 8, Rojo = 9, Texto = id => $"T{id}",
			ColorJugador = (j, t) => 0, ColoresDificultad = new uint[8], Tam4 = _ => ((short)20, (short)10),
		};

		[Fact]
		public void LasEntradasLlenanLaListaYElTotalYElBonoLlegan()
		{
			var d = new DatosCuadernoConteo();
			// dos unidades destruidas del mismo tipo (una fila, una sub-línea) y un edificio perdido (fila nueva)
			d.Entradas.Add(new ConteoFin.Entrada(2, 5, 1, 10, 2));
			d.Entradas.Add(new ConteoFin.Entrada(2, 5, 1, 10, 2));
			d.Entradas.Add(new ConteoFin.Entrada(4, 1, 0, 30, 2));
			var cu = new Cuaderno(Ui(), d);
			cu.Estado |= 0x40;
			for (var t = 0; t < 3000 && cu.Fase != 0; t++)
				cu.Contar();

			Assert.Equal(0, cu.Fase);
			Assert.Equal(2, cu.Lista.Hijos.Count);
			Assert.Equal(2, cu.UnidadesDestruidas);
			Assert.Equal(1, cu.EdificiosPerdidos);
			Assert.Equal(50 + 700, cu.Total);
			Assert.Equal(0, cu.Bono);
		}

		[Fact]
		public void SinLaVentanaEnSuLugarElConteoNoAvanza()
		{
			var d = new DatosCuadernoConteo();
			d.Entradas.Add(new ConteoFin.Entrada(2, 5, 1, 10, 2));
			var cu = new Cuaderno(Ui(), d);   // la ventana sigue fuera (X0 = −0x280) y nadie la pidió
			for (var t = 0; t < 500; t++)
				cu.Contar();

			Assert.Equal(1, cu.Fase);
			Assert.Equal(0, cu.Lista.Hijos.Count);
			Assert.Equal(0, cu.Total);
		}
	
	}
}
