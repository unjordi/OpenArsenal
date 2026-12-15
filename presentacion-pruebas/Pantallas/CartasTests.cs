using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text;
using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets
{
	// Banco «Cartas y documentos»: la carta con sus acciones, los créditos, el medallero de citaciones y la ficha de carrera, contra volcados del exe (Widgets/datos/*.json: herramientas/sala-exe.py carta, herramientas/widgets-exe.py medallero y papeles).
	public class CartasTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "carta.json"))).RootElement;

		static readonly Dictionary<long, System.Type> Clases = new()
		{
			[0x4b0e28] = typeof(Carta), [0x4b4688] = typeof(ScrollPanel), [0x4b47f4] = typeof(ScrollBtn), [0x4b3d8c] = typeof(Button),
			[0x4b0cf4] = typeof(DocumentoWin),
		};

		sealed class SinDibujo : IPintor
		{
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
		}

		static Interfaz NuevaUi() => new() { Negro = 0x111, Gris = 0x222, Blanco = 0x333, Verde = 0x444 };

		static void Igual(JsonElement n, Win w, string donde)
		{
			var d = n.GetProperty("w").EnumerateArray().Select(v => v.GetInt64()).ToArray();
			Assert.True(Clases[d[0]] == w.GetType(), $"{donde}: {w.GetType().Name} en vez de 0x{d[0]:x}");
			Assert.Equal(d[1..9], new long[] { w.Id, w.X0, w.Y0, w.X1, w.Y1, w.Estado, w.Estilo, w.Ayuda });
			long? cuarenta = w switch { ScrollBtn b => b.Sprite, Button b => b.Texto, DocumentoWin t => t.FuenteTexto | t.B41 << 8, _ => null };
			if (cuarenta != null)
				Assert.Equal(d[9], cuarenta.Value);
			if (w is DocumentoWin doc)
				Assert.Equal(d[11], doc.ColorTexto44);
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

		/// <summary>La transición programada tras una tecla o un botón: qué acción sigue ("a", "b" o ninguna), su modo, los ids y el contador del
		/// documento, como los dejó el exe.</summary>
		static void Transicion(JsonElement e, Interfaz ui, System.Action a, System.Action b, string donde)
		{
			var t = ui.Transicion;
			var accion = t == null ? "" : t.Siguiente == a ? "a" : t.Siguiente == b ? "b" : "otra";
			Assert.True(e.GetProperty("accion").GetString() == accion, $"{donde}: acción {accion}");
			Assert.Equal(e.GetProperty("modo").GetInt32(), t?.Modo ?? 0);
			Assert.Equal(e.GetProperty("desde").GetInt32(), t?.Actual ?? 0);
			Assert.Equal(e.GetProperty("hasta").GetInt32(), t?.Destino ?? 0);
			Assert.Equal(e.GetProperty("paso").GetBoolean(), t != null);
			Assert.Equal(e.GetProperty("c43b8").GetInt32(), ui.CaracteresDocumento);
		}

		/// <summary>El fin de una partida abre la carta de un documento con la acción del botón 2, la del 0x27, ninguna o las dos, animada o no:
		/// la ventana, su lista con el documento, las flechas y los botones quedan como en el exe; la tecla 0x20 la deja escrita entera y las
		/// teclas 0x102 / 0x103 y los botones siguen a la acción que toca (o a la otra si falta), como en el exe.</summary>
		[Fact]
		public void LaCartaSeArmaYSigueASuAccionComoEnElExe()
		{
			int teclas = 0, botones = 0, conAccion = 0;
			foreach (var c in Datos.GetProperty("cartas").EnumerateArray())
			{
				System.Action a = c.GetProperty("a").GetBoolean() ? () => { } : null, b = c.GetProperty("b").GetBoolean() ? () => { } : null;
				var ui = NuevaUi();
				ui.Raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.CaracteresDocumento = 0x1234;
				var carta = Carta.Abrir(ui, "carta", a, b, c.GetProperty("animar").GetInt32() != 0, 0x123456);
				Igual(c.GetProperty("arbol"), carta, $"a {a != null} b {b != null}");
				var abrir = c.GetProperty("abrir");
				Assert.Equal(abrir.GetProperty("modo").GetInt32(), ui.Transicion.Modo);
				Assert.Equal(abrir.GetProperty("c43b8").GetInt32(), ui.CaracteresDocumento);

				foreach (var e in c.GetProperty("teclas").EnumerateArray())
				{
					ui.Transicion = null;
					ui.CaracteresDocumento = (short)e.GetProperty("antes").GetInt32();
					ui.Tecla = (ushort)e.GetProperty("tecla").GetInt32();
					carta.Dibujar(new SinDibujo());
					Transicion(e, ui, a, b, $"tecla 0x{ui.Tecla:x}");
					teclas++;
					conAccion += e.GetProperty("accion").GetString() != "" ? 1 : 0;
				}

				ui.Tecla = 0x100;
				foreach (var e in c.GetProperty("botones").EnumerateArray())
				{
					ui.Transicion = null;
					ui.CaracteresDocumento = 0;
					var boton = carta.Hijos.Inicio.Sig;
					while (boton != carta.Hijos.Fin && !(boton.Valor is Button { } bt && bt.Id == e.GetProperty("id").GetInt32()))
						boton = boton.Sig;
					var bb = (Button)boton.Valor;
					bb.AlPulsar(bb);
					Transicion(e, ui, a, b, $"botón {bb.Id}");
					botones++;
				}
			}

			Assert.Equal(200, teclas);
			Assert.True(botones > 0 && conAccion > 0, $"{botones} botones, {conAccion} teclas con acción");
		}

		sealed class Menu : IFlujoMenu
		{
			public readonly Dictionary<System.Action, uint> Funciones = new();
			public OpenArsenal.Logica.Puntuacion.PerfilApf Perfil => null;
			public bool Bloqueado() => false;
			public bool Bloqueado2() => false;
			public ushort OpcionesPartida { get; set; }
			public byte ModoPartida { set { } }
			public System.Action Pantalla(uint funcion) { System.Action a = () => { }; Funciones[a] = funcion; return a; }
			public void PonerPuntero(uint puntero, uint funcion) { }
		}

		/// <summary>Los créditos (FUN_00441493) abren la carta del documento «credits» como el exe, animada, con solo el botón 2, que sigue a
		/// FUN_00441473.</summary>
		[Fact]
		public void LosCreditosSonLaCartaDelExe()
		{
			var c = Datos.GetProperty("creditos");
			var ui = NuevaUi();
			ui.GrisOscuro = 0x123456;
			ui.Raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
			ui.CaracteresDocumento = 0x1234;
			var d = new Menu();
			var carta = Flujo.Creditos(ui, d);
			Igual(c.GetProperty("arbol"), carta, "créditos");
			Assert.Equal(System.Convert.ToUInt32(c.GetProperty("a").GetString(), 16), d.Funciones[carta.AccionA]);
			Assert.Equal(c.GetProperty("b").GetInt32() != 0, carta.AccionB != null);
			var abrir = c.GetProperty("abrir");
			Assert.Equal((abrir.GetProperty("modo").GetInt32(), abrir.GetProperty("desde").GetInt32(), abrir.GetProperty("c43b8").GetInt32()),
				((int)ui.Transicion.Modo, (int)ui.Transicion.Actual, (int)ui.CaracteresDocumento));
			var boton = carta.Hijos.Valores().OfType<Button>().Single(x => x.Id == 2);
			ui.Transicion = null;
			boton.AlPulsar(boton);
			var e = c.GetProperty("botones")[0];
			Assert.Equal(System.Convert.ToUInt32(e.GetProperty("accion").GetString(), 16), d.Funciones[ui.Transicion.Siguiente]);
			Assert.Equal(e.GetProperty("modo").GetInt32(), (int)ui.Transicion.Modo);
		}
	

		static readonly JsonElement DatosMedallero = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "medallero.json"))).RootElement;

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
			public void SpriteEscalado(int b, int i, int x, int y, byte e, byte m) => Ops.Add($"e {b} {i} {x} {y} {e} {m}");
		}

		/// <summary>Al armarse y al rearmarse con otro zoom, el medallero vuelve a su origen y reparte las tarjetas en columnas y filas con
		/// su tamaño, renglón alterno, medalla, cinta y estrellas como el exe, con el tope de desplazamiento si no caben; cada tarjeta dibuja
		/// sus tres sprites escalados y su texto, puntos y fecha igual.</summary>
		[Fact]
		public void LasTarjetasDeLasCitacionesSonComoLasDelExe()
		{
			var col = Ints(DatosMedallero.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int topes = 0, fechas = 0, k = 0;
			var zooms = new HashSet<int>();
			foreach (var c in DatosMedallero.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4] };
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var cit = c.GetProperty("citaciones").EnumerateArray().Select(e => new Citacion(e.GetProperty("puntos").GetInt32(), e.GetProperty("fecha").GetUInt32(),
					Encoding.Latin1.GetString(Ints(e.GetProperty("texto")).Select(b => (byte)b).ToArray()))).ToList();
				var z = Ints(c.GetProperty("zooms"));
				Medallero m = null;
				int i = 0;
				foreach (var a in c.GetProperty("armados").EnumerateArray())
				{
					ui.Zoom = (byte)z[i];
					zooms.Add(z[i]);
					if (m == null) m = new Medallero(ui, cit);
					else { m.Direccion = 7; m.Posicion = -9; m.Destino = 3; m.Tope = -40; m.Velocidad = 2; m.Rellenar(cit); }
					var l = Ints(a.GetProperty("lista"));
					Assert.Equal(l, new[] { m.Direccion, m.Posicion, m.Destino, m.Tope, m.Velocidad, m.Estado });
					if (m.Tope < 0) topes++;
					var tarjetas = m.Hijos.Valores().Cast<MedalObj>().ToList();
					var et = a.GetProperty("tarjetas").EnumerateArray().ToList();
					Assert.Equal(et.Count, tarjetas.Count);
					foreach (var (e, t) in et.Zip(tarjetas))
					{
						Assert.True(Ints(e.GetProperty("rect")).SequenceEqual(new int[] { t.X0, t.Y0, t.X1, t.Y1 })
							&& Ints(e.GetProperty("sprites")).SequenceEqual(new int[] { t.SpriteGrado, t.SpriteCinta, t.SpriteEstrellas })
							&& e.GetProperty("renglon").GetInt32() == t.Renglon && e.GetProperty("escala").GetInt32() == t.Escala && e.GetProperty("estado").GetInt32() == t.Estado,
							$"caso {k} armado {i}: tarjeta");
					}
					traza.Clear();
					var p = new Grabador();
					foreach (var t in tarjetas) t.Dibujar(p);
					var esperado = a.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k} armado {i}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
					fechas += p.Ops.Count(o => o.Contains("days") || o.Contains("mn "));
					i++;
				}
				k++;
			}
			Assert.True(topes > 10 && fechas > 50 && zooms.Count == 3, $"sin ejercer: {topes} topes, {fechas} fechas, zooms {string.Join(",", zooms)}");
		}
	

		static readonly JsonElement DatosPapeles = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "papeles.json"))).RootElement;

		static int[] IntsPapeles(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();
		static byte[] Bytes(JsonElement e) => e.EnumerateArray().Select(v => (byte)v.GetInt32()).ToArray();
		static string OpPapeles(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

		sealed class GrabadorPapeles : IPintor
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
			public void SpriteEscalado(int b, int i, int x, int y, byte e, byte m) => Ops.Add($"e {b} {i} {x} {y} {e} {m}");
			public void SpritePaquete(int b, int i, int x, int y, byte m) => Ops.Add($"p {b} {i} {x} {y} {m}");
		}

		static void Cargar(PerfilApf p, JsonElement v, Interfaz ui)
		{
			var j = Bytes(v.GetProperty("jugador")); p.Jugador = new byte[20]; j.CopyTo(p.Jugador, 0);
			var n = Bytes(v.GetProperty("nacionalidad")); p.Nacionalidad = new byte[20]; n.CopyTo(p.Nacionalidad, 0);
			p.Bytes6 = Bytes(v.GetProperty("bytes6"));
			p.Total = v.GetProperty("total").GetUInt32();
			p.Reputacion = v.GetProperty("reputacion").GetInt32();
			p.DiploFecha = Bytes(v.GetProperty("diplo"));
			var f = IntsPapeles(v.GetProperty("faltas"));
			p.Amonestaciones = (ushort)f[0]; p.Degradaciones = (ushort)f[1]; p.Prisiones = (ushort)f[2];
			p.Acumulado = v.GetProperty("acumulado").GetUInt32();
			ui.IdiomaActual = (byte)v.GetProperty("idioma").GetInt32();
		}

		static void Citaciones(PerfilApf p, JsonElement cs)
		{
			p.Citaciones.Clear();
			foreach (var e in cs.EnumerateArray())
			{
				var c = new byte[18];
				var t = Bytes(e.GetProperty("texto"));
				t.Take(18).ToArray().CopyTo(c, 0);
				p.Citaciones.Add(((uint)e.GetProperty("puntos").GetInt32(), e.GetProperty("fecha").GetUInt32(), c));
			}
		}

		/// <summary>La ficha nace oculta sin armar o con su medallero, flechas y zoom; rearmada con otras citaciones reapunta las flechas y
		/// rellena el medallero; cada cuadro se desliza y dibuja fondo, galón, rótulos, valores del perfil (con los contadores de diplomacia
		/// acotados y las faltas solo si las hay), retrato con o sin la reja de la prisión y su fecha, bandera e hijos iguales al exe.</summary>
		[Fact]
		public void LaFichaDeLaCarreraEsComoLaDelExe()
		{
			var col = IntsPapeles(DatosPapeles.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int presos = 0, libres = 0, rearmados = 0, sinRetrato = 0, k = 0;
			foreach (var c in DatosPapeles.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Rotulos = 0x9a4, GrisOscuro = 0xcb0, Rojo = 0x999 };
				ui.Texto = id => $"T{id}";
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var perfil = new PerfilApf();
				Cargar(perfil, c.GetProperty("perfil0"), ui);
				Citaciones(perfil, c.GetProperty("citaciones0"));
				ui.Zoom = (byte)c.GetProperty("zoom0").GetInt32();
				var pos = IntsPapeles(c.GetProperty("pos"));
				bool preso = false;
				var f = new PapersObj(ui, perfil, 0x83, (short)pos[0], (short)pos[1], (short)pos[2], (short)pos[3], c.GetProperty("armar").GetInt32() != 0) { EnPrision = () => preso };
				var cr = c.GetProperty("creado");
				Assert.Equal(cr.GetProperty("estado").GetInt32(), f.Estado);
				Assert.Equal(cr.GetProperty("estilo").GetInt32(), f.Estilo);
				Assert.Equal(IntsPapeles(cr.GetProperty("rect")), new int[] { f.X0, f.Y0, f.X1, f.Y1 });
				Assert.Equal(IntsPapeles(cr.GetProperty("hijos")), f.Hijos.Valores().Select(h => (int)h.Id).ToArray());
				int q = 0;
				foreach (var paso in c.GetProperty("cuadros").EnumerateArray())
				{
					if (paso.TryGetProperty("perfil", out var pv)) Cargar(perfil, pv, ui);
					if (paso.TryGetProperty("citaciones", out var cs))
					{
						Citaciones(perfil, cs);
						ui.Zoom = (byte)paso.GetProperty("zoom").GetInt32();
						traza.Clear();
						f.Armar();
						rearmados++;
					}
					preso = paso.GetProperty("prision").GetInt32() != 0;
					ui.Animar = paso.GetProperty("animar").GetInt32() != 0;
					int orden = paso.GetProperty("orden").GetInt32();
					if (orden == 0x68) f.Activar(); else if (orden == 0x6c) f.Desactivar();
					traza.Clear();
					var p = new GrabadorPapeles();
					f.Dibujar(p);
					var esperado = paso.GetProperty("dibujo").EnumerateArray().Select(OpPapeles).ToList();
					Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k} cuadro {q}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(IntsPapeles(paso.GetProperty("hijos")), f.Hijos.Valores().Select(h => (int)h.Id).ToArray());
					var d = paso.GetProperty("despues");
					Assert.Equal(d.GetProperty("estado").GetInt32(), f.Estado);
					Assert.Equal(IntsPapeles(d.GetProperty("rect")), new int[] { f.X0, f.Y0, f.X1, f.Y1 });
					if (p.Ops.Any(o => o.StartsWith("e 1 7 "))) presos++;
					if (p.Ops.Any(o => o.StartsWith("s 67 "))) libres++;
					if (!p.Ops.Any(o => o.StartsWith("e 1 "))) sinRetrato++;
					q++;
				}
				k++;
			}
			Assert.True(presos > 10 && libres > 10 && rearmados > 10 && sinRetrato > 10, $"sin ejercer: {presos} presos, {libres} libres, {rearmados} rearmados, {sinRetrato} sin retrato");
		}

		/// <summary>Pulsar cualquiera de las dos lupas de la ficha cambia el zoom y rearma la ficha (vslot 0x15c del padre, FUN_0045dcac → FUN_0045da60): el
		/// medallero queda con la disposición del zoom nuevo, la misma que tiene una ficha armada ya con ese zoom.</summary>
		[Fact]
		public void LaLupaRearmaElMedallero()
		{
			var c = DatosPapeles.GetProperty("casos").EnumerateArray().First(x => x.GetProperty("armar").GetInt32() != 0 && x.GetProperty("citaciones0").GetArrayLength() > 8);
			string Disposicion(byte zoom, bool pulsar, ushort lupa = 0x1a)
			{
				var ui = new Interfaz { Texto = id => $"T{id}", Zoom = pulsar ? (byte)(lupa == 0x1a ? zoom - 1 : zoom + 1) : zoom };
				var perfil = new PerfilApf();
				Cargar(perfil, c.GetProperty("perfil0"), ui);
				Citaciones(perfil, c.GetProperty("citaciones0"));
				var f = new PapersObj(ui, perfil, 0x83, 0, 0, 0, 0, true);
				if (pulsar) f.Buscar(lupa).Accion();
				Assert.Equal(zoom, ui.Zoom);
				var m = (Medallero)f.Buscar(0xab);
				return string.Join(" ", m.Hijos.Valores().Select(h => $"{h.X0},{h.Y0}"));
			}
			Assert.NotEqual(Disposicion(0, false), Disposicion(1, false));
			Assert.Equal(Disposicion(1, false), Disposicion(1, true));
			Assert.Equal(Disposicion(1, false), Disposicion(1, true, 0x19));   // la otra lupa, del zoom 2 al 1
		}
	
	}
}
