using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.Tests.Widgets;
using OpenArsenal.Presentacion.Widgets;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Pantallas;

/// <summary>Banco «HUD de partida (barra, cajones, contadores, mensajes)»: cada sección es la prueba de una pieza de la pantalla contra el exe (casos volcados de diferencial/ y herramientas/*-exe.py, citados en la sección).</summary>
public static class HudTests
{
	/// <summary>CountBox con sus botones − y + contra el exe: Widgets/datos/contador.json lo vuelca herramientas/widgets-exe.py contador
	/// (FUN_0043b137 → FUN_0047cda1) con ratón al azar sobre los botones.</summary>
	public class ContadorTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "contador.json"))).RootElement;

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

		/// <summary>Un jugador sube y baja contadores con sus botones: el valor se queda entre el mínimo y el máximo y avisa cada cambio
		/// como en el exe, los botones se ocultan en el tope, y la secuencia de vslots, los estados y el dibujo (número o texto de la tabla,
		/// rótulo, signos + y −, bisel invertido al hundirse) son los del exe.</summary>
		[Fact]
		public void ElContadorEsComoElDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int cambios = 0, enTope = 0, dibujos = 0, ocultos = 0, recortes = 0;
			foreach (var esc in Datos.GetProperty("escenarios").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4],
					RojoClaro = col[5], RojoOscuro = col[6], Granate = col[7], Rojo = col[8], Texto = id => $"#{id}" };
				var traza = new List<string>();
				var avisos = new List<int>();
				var P = new Panel(ui, 1, 0, 0, 320, 240, 0x50, 10, 11, 12, 6);
				var cajas = new List<CountBox>();
				foreach (var c in Datos.GetProperty("contadores").EnumerateArray())
				{
					var a = Ints(c);
					var caja = CountBox.Rojo(ui, (ushort)a[0], (short)a[1], (short)a[2], (short)a[3], (short)a[4], a[5], a[6], a[7], a[8],
						(ushort)a[9], (ushort)a[10], v => avisos.Add(v), (ushort)a[11], (byte)a[12]);
					P.Agregar(caja);
					cajas.Add(caja);
				}
				ui.Raiz = P;
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				int k = 0;
				foreach (var c in esc.GetProperty("cuadros").EnumerateArray())
				{
					traza.Clear(); ui.Sonidos.Clear(); avisos.Clear();
					if (c.GetProperty("ocultar").GetBoolean())
					{
						if ((cajas[2].Estado & 0x10) != 0) cajas[2].Mostrar(); else cajas[2].Ocultar();
					}
					if (c.GetProperty("paso").ValueKind == JsonValueKind.Array)
					{
						var pz = Ints(c.GetProperty("paso"));
						if (pz[1] != 0) cajas[pz[0]].Aumentar(); else cajas[pz[0]].Disminuir();
						if (cajas[pz[0]].Paso > 1 && (cajas[pz[0]].Valor == cajas[pz[0]].Maximo || cajas[pz[0]].Valor == cajas[pz[0]].Minimo)) recortes++;
					}
					var e = Ints(c.GetProperty("entrada"));
					ui.Raton.CrudoX = (short)e[0]; ui.Raton.CrudoY = (short)e[1]; ui.Raton.CrudoBotones = (ushort)(e[2] | 0x400);
					ui.Cuadro(40);
					var g = new Grabador();
					if (k % 4 == 3) { P.Dibujar(g); dibujos++; }
					Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(Op), g.Ops);
					Assert.Equal(Ints(c.GetProperty("avisos")), avisos.ToArray());
					Assert.Equal(Ints(c.GetProperty("valores")), cajas.Select(x => x.Valor).ToArray());
					Assert.Equal(Ints(c.GetProperty("estados")), cajas.SelectMany(x => new Win[] { x }.Concat(x.Hijos.Valores())).Select(w => (int)w.Estado).ToArray());
					Assert.Equal(c.GetProperty("sonidos").EnumerateArray().Select(s => (s[0].GetInt32(), s[1].GetInt32())), ui.Sonidos.Select(s => ((int)s.Id, s.X)));
					cambios += avisos.Count;
					if (cajas.Any(x => x.Valor == x.Minimo || x.Valor == x.Maximo)) enTope++;
					if ((cajas[2].Estado & 0x10) != 0 && k % 4 == 3) ocultos++;
					k++;
				}
			}
			Assert.True(cambios > 15 && enTope > 200 && dibujos == 450 && ocultos > 50 && recortes > 5, $"sin ejercer: {cambios} cambios, {enTope} cuadros con un contador en tope, {dibujos} dibujos, {ocultos} dibujos con uno oculto, {recortes} pasos > 1 que terminan en un tope");
		}
	}

	/// <summary>Cuadro de mensaje común contra el exe: Widgets/datos/mensaje.json lo vuelca herramientas/widgets-exe.py mensaje (FUN_004752eb
	/// por tipo, FUN_0047583d, FUN_004758c6, FUN_00475963 y diez cuadros de teclado, dibujo y pulsaciones de cada uno).</summary>
	public class MensajeTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "mensaje.json"))).RootElement;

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
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"s {i} {x} {y} {m}");
		}

		static byte[] Pcx()
		{
			for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var p = Path.Combine(d.FullName, "recursos", "V2", "graficos", "fuentes", "arsfonts.pcx");
				if (File.Exists(p)) return File.ReadAllBytes(p);
			}
			throw new FileNotFoundException("[MensajeTests] falta recursos/V2/graficos/fuentes/arsfonts.pcx: inicializa el submódulo recursos/");
		}

		static IEnumerable<Win> Hijos(Panel p)
		{
			for (var n = p.Hijos.Inicio.Sig; n != p.Hijos.Fin; n = n.Sig) yield return n.Valor;
		}

		/// <summary>Cada tipo de cuadro pone los botones, textos, posiciones y colores del exe y se vuelve modal con el foco; el aviso reusa
		/// el que ya está, la espera puede correr la entrada y redibujar, y el mensaje se programa y se coloca. Después, con teclas, cambios
		/// del parpadeo y pulsaciones, acepta o cancela (y se marca) cuando el exe, se muestra a su tiempo y dibuja lo mismo.</summary>
		[ConRecursosFact]
		public void ElCuadroDeMensajeEsComoElDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var rojos = Ints(Datos.GetProperty("rojos")).Select(v => (uint)v).ToArray();
			var fuentes = Fuentes.Cargar(Pcx());
			int pulsados = 0, mostrados = 0, solos = 0, cierres = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz
				{
					Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4],
					Granate = rojos[0], RojoOscuro = rojos[1], RojoClaro = rojos[2], Rojo = rojos[3], Fuentes = fuentes,
				};
				var marcas = new List<string>();
				ui.Redibujar = () => marcas.Add("D");
				var P = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = P;
				ui.Raton.CrudoBotones = 0x400;
				var texto = Ints(c.GetProperty("texto")).Select(v => (byte)v).Append((byte)0).ToArray();
				System.Action A = () => marcas.Add("A"), C = () => marcas.Add("C");
				bool Si(string n) => c.TryGetProperty(n, out var v) && v.GetInt32() != 0;
				switch (c.GetProperty("modo").GetString())
				{
					case "tipo":
						P.Agregar(new OkPanel(ui, (ushort)c.GetProperty("id").GetInt32(), (byte)c.GetProperty("tipo").GetInt32(), Si("aceptar") ? A : null,
							Si("cancelar") ? C : null, (short)c.GetProperty("w").GetInt32(), (short)c.GetProperty("h").GetInt32()));
						break;
					case "ok":
						OkPanel.Aviso(ui, texto, Si("aceptar") ? A : null);
						if (Si("repetir")) OkPanel.Aviso(ui, System.Text.Encoding.Latin1.GetBytes("otro\0"), C);
						break;
					case "pregunta":
						OkPanel.Pregunta(ui, texto, Si("aceptar") ? A : null, Si("cancelar") ? C : null);
						if (Si("repetir")) OkPanel.Pregunta(ui, System.Text.Encoding.Latin1.GetBytes("otra\0"), C, A);
						break;
					case "espera": OkPanel.Espera(ui, texto, Si("cancelar") ? C : null, Si("esperar")); break;
					default:
						OkPanel.Mensaje(ui, 0x60, texto, c.GetProperty("ocultar").GetInt32(), c.GetProperty("teclaEn").GetInt32(),
							(short)c.GetProperty("x").GetInt32(), (short)c.GetProperty("y").GetInt32());
						break;
				}
				Assert.Equal(c.GetProperty("creacion").EnumerateArray().Select(v => v.GetString()), marcas);
				var q = (OkPanel)Hijos(P).Last();
				var ws = new List<Win> { q };
				ws.AddRange(Hijos(q));
				var esperados = c.GetProperty("widgets").EnumerateArray().ToList();
				Assert.Equal(esperados.Count, ws.Count);
				for (int i = 0; i < ws.Count; i++)
				{
					var e = esperados[i]; var w = ws[i];
					string donde = $"caso {k} widget {i}";
					Assert.True(e.GetProperty("id").GetInt32() == w.Id, donde);
					Assert.True(Ints(e.GetProperty("rect")).SequenceEqual(new int[] { w.X0, w.Y0, w.X1, w.Y1 }), $"{donde}: rect");
					Assert.True(e.GetProperty("estado").GetInt32() == w.Estado && e.GetProperty("estilo").GetInt32() == w.Estilo
						&& e.GetProperty("fuente").GetInt32() == w.Fuente, $"{donde}: estado/estilo/fuente");
					Assert.True(Ints(e.GetProperty("colores")).Select(v => (uint)v).SequenceEqual(new[] { w.ColorFondo, w.ColorBordeAlt, w.ColorBorde, w.ColorFondoAlt, w.ColorTexto, w.ColorTextoAlt }), $"{donde}: colores");
					if (w is Button b) Assert.Equal(e.GetProperty("texto").GetInt32(), b.Texto);
					if (w is TextBox t)
					{
						Assert.Equal(e.GetProperty("alto").GetInt32(), t.AltoTexto);
						Assert.Equal(e.GetProperty("cortado").GetString(), t.Cortado);
					}
					if (w is OkPanel o)
					{
						var f = Ints(e.GetProperty("campos"));
						int Cual(System.Action a) => a == null ? 0 : a == A ? 1 : a == C ? 2 : 3;
						Assert.Equal(f, new[] { Cual(o.Aceptar), Cual(o.Cancelar), o.AlMostrar, o.TeclaEn, o.Tipo });
					}
				}
				Assert.Equal(c.GetProperty("modal").GetInt32(), ui.Modal?.Id ?? 0);
				Assert.Equal(c.GetProperty("foco").GetInt32(), ui.Foco?.Id ?? 0);
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var botones = Hijos(q).OfType<Button>().ToList();
				int j = 0;
				foreach (var cu in c.GetProperty("cuadros").EnumerateArray())
				{
					traza.Clear(); marcas.Clear();
					ui.TickParpadeo = cu.GetProperty("tick").GetInt32() != 0;
					ui.Tecla = (ushort)cu.GetProperty("tecla").GetInt32();
					int pulsa = cu.GetProperty("pulsa").GetInt32();
					if (pulsa >= 0) { ui.Capturado = botones[pulsa]; botones[pulsa].AlPulsar(botones[pulsa]); pulsados++; }
					bool oculto = q.AlMostrar != 0;
					q.Teclado();
					var p = new Grabador();
					q.Dibujar(p);
					string donde = $"caso {k} cuadro {j}";
					var ed = cu.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(cu.GetProperty("marcas").EnumerateArray().Select(v => v.GetString()), marcas);
					Assert.Equal(cu.GetProperty("despues").GetInt32(), (int)ui.Tecla);
					Assert.Equal(cu.GetProperty("estado").GetInt32(), (int)q.Estado);
					Assert.Equal(Ints(cu.GetProperty("contadores")), new[] { q.AlMostrar, q.TeclaEn });
					if (oculto && q.AlMostrar == 0) mostrados++;
					if (cu.GetProperty("tecla").GetInt32() != 0x103 && ui.Tecla == 0x103) solos++;
					if ((q.Estado & 1) != 0) cierres++;
					j++;
				}
				k++;
			}
			Assert.True(pulsados > 30 && mostrados > 5 && solos > 5 && cierres > 100, $"sin ejercer: {pulsados} pulsados, {mostrados} mostrados, {solos} pulsados solos, {cierres} cierres");
		}
	}

	/// <summary>Mensajes de texto a la lista del HUD contra el exe: Widgets/datos/mensaje-texto.json lo vuelca herramientas/widgets-exe.py
	/// mensaje-texto (FUN_00443064, FUN_00443003 y FUN_0044307c con FUN_00442fbf, con y sin la lista 0x23 en la raíz).</summary>
	public class MensajeTextoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "mensaje-texto.json"))).RootElement;

		static string Cadena(JsonElement e) => System.Text.Encoding.Latin1.GetString(e.EnumerateArray().Select(b => (byte)b.GetInt32()).ToArray());

		/// <summary>Un mensaje de texto (con su color y, si lo trae, su celda) o el de un texto de la tabla entra al principio de la lista de
		/// mensajes recortado a 49 caracteres (el de la tabla hasta su '$'), oculto si no tiene celda; sin la lista no entra nada.</summary>
		[Fact]
		public void LosMensajesDeTextoEntranALaListaComoEnElExe()
		{
			ushort sinCelda = (ushort)Datos.GetProperty("sinCelda").GetInt32();
			var textos = Datos.GetProperty("textos").EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => Cadena(p.Value));
			int conDolar = 0, sinLista = 0, pasos = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Texto = id => textos[id] };
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				MessageList lista = null;
				if (c.GetProperty("lista").GetBoolean())
					raiz.Agregar(lista = new MessageList(ui, 400, 0x96, 0x28, 200));
				foreach (var p in c.GetProperty("pasos").EnumerateArray())
				{
					var l = p.GetProperty("llamada").EnumerateArray().ToArray();
					uint color = (uint)l[2].GetInt32();
					switch (l[0].GetString())
					{
						case "64": Hud.AgregarMensaje(ui, Cadena(l[1]), color, sinCelda); break;
						case "03": Hud.AgregarMensaje(ui, Cadena(l[1]), color, (ushort)l[3].GetInt32(), sinCelda); break;
						default:
							var id = (ushort)l[1].GetInt32();
							Hud.AgregarMensaje(ui, id, color, sinCelda);
							if (textos[id].IndexOf('$') is >= 0 and < 49) conDolar++;
							break;
					}
					var esperado = p.GetProperty("mensajes").EnumerateArray()
						.Select(m => $"{Cadena(m[0])}|{string.Join(",", m.EnumerateArray().Skip(1).Select(v => v.GetInt64()))}").ToList();
					var remake = lista == null ? new System.Collections.Generic.List<string>() : lista.Hijos.Valores().OfType<MessageObj>()
						.Select(m => $"{m.Mensaje}|{m.Color},{m.Celda},{m.Estado},{m.Aviso},{m.Dato1},{m.Dato2}").ToList();
					Assert.Equal(esperado, remake);
					if (lista == null) sinLista++;
					pasos++;
				}
			}
			Assert.True(pasos > 200 && conDolar > 10 && sinLista > 20, $"pasos {pasos}, con '$' {conDolar}, sin lista {sinLista}");
		}
	}

	/// <summary>La pantalla de partida contra el exe: Widgets/datos/pantalla.json lo vuelca herramientas/widgets-exe.py pantalla
	/// (FUN_004797c7 sobre raíces con widgets previos, con la vista, el modo de pantalla y el jugador local al azar).</summary>
	public class PantallaPartidaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "pantalla.json"))).RootElement;

		static readonly Fuentes LasFuentes = Fuentes.Cargar(Recursos.ArsFonts());

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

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

		sealed class Partida : IPantallaPartida, IRocola, IDatosReloj, IDatosSuministro
		{
			public (short X, short Y, short Ancho, short Alto) VistaRect { get; set; }
			public short DerechaVista { get; set; }
			public short AltoJuego { get; set; }
			public byte LocalJugador;
			public (short X, short YVista, short Ancho) Vista => (VistaRect.X, (short)(VistaRect.Y + VistaRect.Alto - 1), VistaRect.Ancho);
			public byte Opciones => 0x10;
			public byte Pantalla { get; set; }
			public byte Modo => 1;
			public bool MiniMapa => false;
			public (bool, bool, bool) Radares => (false, false, false);
			public int Radar => 0;
			public byte Sonido => 0;
			public byte Velocidad => 0;
			public byte Reparacion => 0;
			public byte Opciones3601 => 0;
			public ushort OpcionesPartida => 0;
			public byte[] Volumenes => new byte[5];
			public IGruposControl Grupos { get; set; }
			public IReadOnlyList<ModoVideo> Modos => new List<ModoVideo>();
			public IRocola Rocola => this;
			public IDatosReloj Reloj => this;
			public IDatosSuministro Suministro => this;
			public bool Sonando => false;
			public bool EnPausa => false;
			public string Marquesina(int a, byte f) => null;
			public (ushort Horas, ushort Minutos, ushort Segundos) Hora => (0, 0, 0);
			public byte Local => LocalJugador;
			public int Registro(int c, int d) => 0;
			public int Cuenta => 0;
			public (short X, short Y) CeldaRaton() => (0, 0);
			public uint Campamento(int c, int d) => 0;
			public readonly List<uint> Llamados = new();
			public System.Action<Button> Accion(uint f) => null;
			public System.Action<int> AlCambiar(uint f) => null;
			public void Laterales(uint f) => Llamados.Add(f);
			public void AlTerminar() { Llamados.Add(0x456493); Llamados.Add(0x42235f); }
		}

		static string Arbol(Win w)
		{
			var s = $"{w.Nombre()} {w.Id} {w.Estado} {w.Estilo} {w.Ayuda} [{w.X0} {w.Y0} {w.X1} {w.Y1}]";
			if (w is Panel pa) s += " (" + string.Join(", ", pa.Hijos.Valores().Select(Arbol)) + ")";
			return s;
		}

		static string Arbol(JsonElement e)
		{
			var r = Ints(e.GetProperty("rect"));
			var s = $"{e.GetProperty("nombre").GetString()} {e.GetProperty("id").GetInt32()} {e.GetProperty("estado").GetInt32()} {e.GetProperty("estilo").GetInt32()} {e.GetProperty("ayuda").GetInt32()} [{r[0]} {r[1]} {r[2]} {r[3]}]";
			if (e.TryGetProperty("hijos", out var h)) s += " (" + string.Join(", ", h.EnumerateArray().Select(Arbol)) + ")";
			return s;
		}

		/// <summary>La pantalla de partida destruye lo anterior de la raíz y deja la vista, el reloj, los paneles de recursos, la lista de
		/// mensajes y el HUD con las mismas clases, ids, estados, estilos, ayudas y posiciones que el exe, sin los de recursos y mensajes con la
		/// pantalla 8, y llama a lo mismo al terminar; luego la bienvenida (FUN_00479f01) abre la misma carpeta y el mismo mensaje.</summary>
		[ConRecursosFact]
		public void LaPantallaDePartidaEsComoLaDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int sinRecursos = 0, conRecursos = 0, previos = 0;
			var mensajes = new int[2];
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Animar = false, Fuentes = LasFuentes };
				// los textos del arnés: los bytes del puntero 0x30000000 + 4·id hasta el primer 0
				ui.Texto = id => System.Text.Encoding.Latin1.GetString(System.BitConverter.GetBytes(0x30000000 + 4 * id).TakeWhile(x => x != 0).ToArray());
				var g = c.GetProperty("datos");
				var v = Ints(g.GetProperty("vista"));
				var d = new Partida
				{
					VistaRect = ((short)v[0], (short)v[1], (short)v[2], (short)v[3]), DerechaVista = (short)g.GetProperty("derecha").GetInt32(),
					AltoJuego = (short)g.GetProperty("altoJuego").GetInt32(), Pantalla = (byte)g.GetProperty("pantalla").GetInt32(),
					LocalJugador = (byte)g.GetProperty("local").GetInt32(), Grupos = new SinGrupos { Elegido = (byte)c.GetProperty("elegido").GetInt32() },
				};
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				for (int i = 0; i < g.GetProperty("previos").GetInt32(); i++) { raiz.Agregar(new Panel(ui, (ushort)(0x50 + i), (short)(10 * i), 10, 50, 50, 0x50, 1, 2, 3, 6)); previos++; }
				var vista = PantallaPartida.Armar(ui, d);
				int cierres = 0;
				vista.CerrarMenu = () => cierres++;
				Assert.Equal(c.GetProperty("raiz").EnumerateArray().Select(Arbol), raiz.Hijos.Valores().Select(Arbol));
				Assert.Equal(Ints(c.GetProperty("llamados")).Select(x => (uint)x), d.Llamados);
				if ((d.Pantalla & 8) != 0) sinRecursos++; else conRecursos++;
				var bv = c.GetProperty("bienvenida");
				int antes = raiz.Hijos.Cuenta;
				PantallaPartida.Bienvenida(ui, d.Pantalla, (byte)bv.GetProperty("perfil40ac").GetInt32(), bv.GetProperty("canciones").GetInt32());
				Assert.Equal(bv.GetProperty("raiz").EnumerateArray().Select(Arbol), raiz.Hijos.Valores().Select(Arbol));
				if (raiz.Hijos.Cuenta > antes) mensajes[bv.GetProperty("perfil40ac").GetInt32() == 0 ? 0 : 1]++;
				// al destruirse, la vista cierra el menú de la selección una vez
				vista.Destruir();
				Assert.Equal(c.GetProperty("cierres").GetInt32(), cierres);
				Assert.Equal(1, cierres);
			}
			Assert.True(mensajes[0] > 1 && mensajes[1] > 0, $"bienvenida sin ejercer: {mensajes[0]} con la carpeta de opciones, {mensajes[1]} con MUSIC");
			Assert.True(sinRecursos > 2 && conRecursos > 2 && previos > 5, $"sin ejercer: {sinRecursos} sin recursos, {conRecursos} con recursos, {previos} previos");
		}
	}

	/// <summary>La pantalla de campañas y el aviso «pulsa una tecla» contra el exe: Widgets/datos/campanas.json lo vuelca
	/// herramientas/widgets-exe.py campanas (FUN_00440bbc con estado, banderas, ancho y animación al azar; 60 cuadros del manejador y del
	/// dibujo del aviso, que a veces se pulsa).</summary>
	public class PulsaTeclaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "campanas.json"))).RootElement;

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
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"raton {i} {x} {y} {m}");
		}

		static void CompararSalida(string salida, Interfaz ui, System.Collections.Generic.IReadOnlyDictionary<System.Action, uint> funciones)
		{
			var s = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "destinos-salidas.json"))).RootElement.GetProperty("salidas")
				.EnumerateArray().First(x => x.GetProperty("salida").GetString() == salida).GetProperty("llamadas")[0];
			var e = s.EnumerateArray().Select(v => (long)v.GetInt64()).ToArray();   // FUN_0043f615: desde, hasta, modo, pantalla siguiente
			Assert.Equal(new long[] { e[1], e[2], e[3], e[4] }, new long[] { ui.Transicion.Actual, ui.Transicion.Destino, ui.Transicion.Modo, funciones[ui.Transicion.Siguiente] });
		}

		/// <summary>El jugador sale de la pantalla de campañas: la transición es la del exe (FUN_00440b97) y sigue con el menú principal.
		/// Datos: Widgets/datos/destinos-salidas.json lo vuelca herramientas/widgets-exe.py destinos-salidas.</summary>
		[Fact]
		public void SalirDeCampanasVuelveAlMenuComoElExe()
		{
			var ui = new Interfaz();
			var d = new Pantalla();
			PantallaCampanas.Salir(ui, d);
			CompararSalida("campanas", ui, d.Funciones);
		}

		sealed class Pantalla : IPantallaCampanas
		{
			public int Estado { get; set; }
			public uint Banderas { get; set; }
			public IEnumerable<Campana> Campanas { get; set; }
			public readonly Dictionary<System.Action, uint> Funciones = new();
			public System.Action Funcion(uint f) { System.Action a = () => { }; Funciones[a] = f; return a; }
		}

		/// <summary>La pantalla pone el selector de campañas y el aviso con los mismos datos que el exe; el aviso espera oculto, parpadea en
		/// vaivén, se pulsa solo sin las banderas 0xc fuera del estado 0x100 y al pulsarse (o con el estado 0x102) la pantalla sale como el exe.</summary>
		[ConRecursosFact]
		public void LaPantallaDeCampanasYElAvisoSonComoLosDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int solas = 0, pulsadas = 0, vaiven = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var g = c.GetProperty("datos");
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], GrisOscuro = 0x123456,
					Animar = g.GetProperty("animar").GetInt32() != 0, AnchoPantalla = (short)g.GetProperty("ancho").GetInt32() };
				ui.Texto = id => $"#{id}";
				int n = g.GetProperty("campanas").GetInt32();
				var d = new Pantalla { Estado = g.GetProperty("estado").GetInt32(), Banderas = (uint)g.GetProperty("banderas").GetInt32(),
					Campanas = Enumerable.Range(0, n).Select(i => new Campana((byte)i, 0, $"camp{i}", "", "")).ToList() };
				var raiz = new Panel(ui, 1, 0, 0, (short)g.GetProperty("ancho").GetInt32(), 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				PantallaCampanas.Abrir(ui, d);
				Assert.Equal(c.GetProperty("creado").EnumerateArray().Select(e => string.Join(" ", e.EnumerateArray().Select(v => v.ToString()))),
					raiz.Hijos.Valores().Select(w => $"{w.Nombre()} {w.Id} {w.Estado} {w.Estilo} {w.X0} {w.Y0} {w.X1} {w.Y1}"));
				var hk = (HitAnyKey)raiz.Hijos.Valores().ElementAt(1);
				var cada = ui.Manejador;
				uint Man() => d.Funciones.TryGetValue(ui.Manejador, out var f) ? f : ui.Manejador == cada ? 0x440babu : 0x43f575u;
				int pulsa = g.GetProperty("pulsa").GetInt32(), j = 0;
				var traza = new List<string>();
				foreach (var q in c.GetProperty("cuadros").EnumerateArray())
				{
					string donde = $"caso {k} cuadro {j}";
					traza.Clear();
					ui.Traza = (id, s) => { if (id != 0x40) traza.Add($"{id}:{s}"); }; // el arnés no rastrea el FilePanel (0x40)
					if (!d.Funciones.ContainsKey(ui.Manejador)) ui.Manejador();
					if (j == pulsa) { hk.Accion(); pulsadas++; }
					var p = new Grabador();
					int antes = hk.Color;
					hk.Dibujar(p);
					ui.Traza = null;
					Assert.True(q.GetProperty("man").GetInt32() == Man(), $"{donde}: manejador {q.GetProperty("man").GetInt32():x} / {Man():x}");
					if (ui.Transicion != null) Assert.Equal(q.GetProperty("t").GetInt32(), ui.Transicion.Actual);
					var ed = q.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(Ints(q.GetProperty("aviso")), new int[] { hk.Estado, hk.Espera, hk.Color, (byte)hk.Paso });
					if (hk.Color < antes) vaiven++;
					j++;
				}
				if ((d.Banderas & 0xc) == 0 && d.Estado != 0x100 && ui.Animar) solas++;
				k++;
			}
			Assert.True(solas > 2 && pulsadas > 5 && vaiven > 3, $"sin ejercer: {solas} solas, {pulsadas} pulsadas, {vaiven} vaivenes");
		}

		static byte[] Menupal()
		{
			for (var d = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var p = System.IO.Path.Combine(d.FullName, "recursos", "V2", "graficos", "paletas", "menupal.pcx");
				if (System.IO.File.Exists(p)) return System.IO.File.ReadAllBytes(p);
			}
			throw new System.IO.FileNotFoundException("[PulsaTeclaTests] falta recursos/V2/graficos/paletas/menupal.pcx: inicializa el submódulo recursos/");
		}

		/// <summary>Con la paleta de los menús (menupal.pcx del juego), el texto del aviso sale con el color que el exe ve en su índice (0x2a →
		/// 0x53ab4f).</summary>
		[ConRecursosFact]
		public void ElAvisoTomaSuColorDeLaPaleta()
		{
			string Color(System.Func<int, uint> paleta)
			{
				var ui = new Interfaz { Animar = true, Paleta = paleta };
				ui.Texto = id => "x";
				var d = new Pantalla { Estado = 0x100, Banderas = 0xc, Campanas = new List<OpenArsenal.Motor.Infra.Campana>() };
				var hk = new HitAnyKey(ui, 0x1cc, 0, null, d);
				var p = new Grabador();
				hk.Dibujar(p);
				return p.Ops.Single().Split(' ')[5];
			}
			// el primer cuadro visible avanza el color de 0x29 a 0x2a
			Assert.Equal($"{0x53ab4f}", Color(Interfaz.PaletaDePcx(Menupal())));
		}
	}

	/// <summary>Barra del sistema y panel del reloj contra el exe: Widgets/datos/reloj.json lo vuelca herramientas/widgets-exe.py reloj
	/// (FUN_00479710/FUN_0047975b y FUN_00479875/FUN_00479b01, con la celda del ratón y el color del jugador enganchados).</summary>
	public class RelojTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "reloj.json"))).RootElement;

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

		sealed class Partida : IDatosReloj
		{
			public (ushort, ushort, ushort) Hora { get; set; }
			public byte Local { get; set; }
			public int[][] Registros = new int[8][];
			public int Registro(int c, int off) => Registros[c][Array.IndexOf(new[] { 0, 4, 0xc, 0x10, 0x14, 0x18, 0x1c }, off)];
			public int Cuenta { get; set; }
			public (short, short) Celda;
			public (short X, short Y) CeldaRaton() => Celda;
		}

		/// <summary>La barra del sistema se arma y dibuja su franja de sprites como el exe; el panel del reloj nace en reposo arriba y cada
		/// cuadro escribe la hora, la cuenta del modo 9 o las teclas modificadoras, y la línea de estado de cada modo con los textos, valores
		/// y colores del exe (pasando por la vslot de la licencia sin correrla).</summary>
		[Fact]
		public void LaBarraYElRelojSonComoLosDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var ui = new Interfaz
			{
				Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Rojo = 0x999, Amarillo = 0xaaa, Azul = 0xbbb,
				ColoresDificultad = Enumerable.Range(0, 8).Select(i => (uint)(0xd00 + i)).ToArray(),
				ColorJugador = (j, t) => (uint)(0xe000 + 16 * j + t),
			};
			ui.Texto = id => $"T{id}";
			ui.Teclado = new Teclado(ui);
			ui.Animar = false; // DAT_004d4b6c = 0 en el volcado: el panel no se desliza (el deslizamiento lo prueban DeslizantesTests)
			var traza = new List<int>();
			ui.Traza = (id, s) => traza.Add(s);
			var ini = Datos.GetProperty("inicial");
			var sb = new SysBar(ui, 12, 450, 600);
			Assert.Equal(ini.GetProperty("sysbar").GetProperty("estado").GetInt32(), sb.Estado);
			Assert.Equal(Ints(ini.GetProperty("sysbar").GetProperty("rect")), new int[] { sb.X0, sb.Y0, sb.X1, sb.Y1 });
			var p = new Grabador();
			traza.Clear();
			sb.Dibujar(p);
			Assert.Equal(Datos.GetProperty("sysbar").GetProperty("dibujo").EnumerateArray().Select(Op), p.Ops);
			var partida = new Partida();
			var q = new ClockPanel(ui, partida);
			Assert.Equal(ini.GetProperty("reloj").GetProperty("estado").GetInt32(), q.Estado);
			Assert.Equal(Ints(ini.GetProperty("reloj").GetProperty("rect")), new int[] { q.X0, q.Y0, q.X1, q.Y1 });
			Assert.Equal(Ints(ini.GetProperty("campos")), new int[] { q.Temporizador, q.Contador, q.Cuadros, q.Modo, q.Tope });
			Assert.Equal(Ints(ini.GetProperty("relojSlide")), new int[] { q.ActivoX, q.ActivoY, q.ReposoX, q.ReposoY, q.VelX, q.VelY, q.SpriteFondo });
			int k = 0;
			var modos = new HashSet<int>();
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var regs = c.GetProperty("registros").EnumerateArray().Select(Ints).ToArray();
				partida.Registros = regs;
				partida.Local = (byte)c.GetProperty("local").GetInt32();
				var h = Ints(c.GetProperty("hora"));
				partida.Hora = ((ushort)h[0], (ushort)h[1], (ushort)h[2]);
				partida.Cuenta = c.GetProperty("cuenta").GetInt32();
				var ce = Ints(c.GetProperty("celda"));
				partida.Celda = ((short)ce[0], (short)ce[1]);
				q.Modo = (byte)c.GetProperty("modo").GetInt32();
				q.Cuadros = c.GetProperty("cuadros").GetInt32();
				ui.Teclado.Banderas = (ushort)c.GetProperty("banderas").GetInt32();
				p = new Grabador(); traza.Clear();
				q.Dibujar(p);
				var e = c.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(e.SequenceEqual(p.Ops), $"caso {k} modo {q.Modo}:\n exe {string.Join(" | ", e)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(Ints(c.GetProperty("rect")), new int[] { q.X0, q.Y0, q.X1, q.Y1 });
				if (ui.Teclado.Banderas == 0) modos.Add(q.Modo);
				k++;
			}
			Assert.True(modos.Count == 11, $"modos con la línea de estado a la vista: {string.Join(",", modos.OrderBy(m => m))}");
		}
	}

	/// <summary>Botones de zoom contra el exe: Widgets/datos/zoom.json lo vuelca herramientas/widgets-exe.py zoom (FUN_0045dbbd, FUN_0045dc0e,
	/// FUN_0045dc41, FUN_0045dcac con el guardado de configuración y el aviso al padre enganchados).</summary>
	public class ZoomTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "zoom.json"))).RootElement;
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
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"raton {i} {x} {y} {m}");
		}

		/// <summary>Cada botón de zoom se oculta en el extremo de su dirección, dibuja su flecha (hundida un píxel) y al pulsarse cambia el
		/// zoom (dando la vuelta pasado 2), guarda la configuración y avisa al panel, como en el exe.</summary>
		[Fact]
		public void LosBotonesDeZoomSonComoLosDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int cambios = 0, ocultos = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4] };
				var marcas = new List<string>();
				ui.GuardarConfiguracion = () => marcas.Add("G");
				var r = Ints(c.GetProperty("rect"));
				var b = new ZoomButton(ui, (ushort)c.GetProperty("id").GetInt32(), (short)r[0]) { AlCambiar = () => marcas.Add("P") };
				Assert.Equal(r, new int[] { b.X0, b.Y0, b.X1, b.Y1 });
				Assert.Equal(c.GetProperty("estilo").GetInt32(), b.Estilo);
				Assert.Equal(Ints(c.GetProperty("colores")).Select(v => (uint)v), new[] { b.ColorFondo, b.ColorBordeAlt, b.ColorBorde, b.ColorFondoAlt, b.ColorTexto, b.ColorTextoAlt });
				b.Estado = (ushort)c.GetProperty("estadoAntes").GetInt32();
				ui.Zoom = (byte)c.GetProperty("zoom").GetInt32();
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				if (c.GetProperty("pulsa").GetInt32() != 0) b.Accion();
				var p = new Grabador();
				b.Dibujar(p);
				Assert.True(c.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()))).SequenceEqual(p.Ops), $"caso {k}");
				Assert.Equal(c.GetProperty("marcas").EnumerateArray().Select(v => v.GetString()), marcas);
				Assert.Equal(c.GetProperty("zoomDespues").GetInt32(), ui.Zoom);
				Assert.Equal(c.GetProperty("estado").GetInt32(), b.Estado);
				if (marcas.Count > 0) cambios++;
				if ((b.Estado & 0x10) != 0) ocultos++;
				k++;
			}
			Assert.True(cambios > 50 && ocultos > 50, $"sin ejercer: {cambios} cambios, {ocultos} ocultos");
		}
	}
}
