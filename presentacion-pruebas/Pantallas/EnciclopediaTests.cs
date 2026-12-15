using OpenArsenal.Presentacion.Tests.Widgets;
using OpenArsenal.Presentacion.Widgets;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Pantallas;

/// <summary>Banco «Enciclopedia y ayuda»: cada sección es la prueba de una pieza de la pantalla contra el exe (casos volcados de diferencial/ y herramientas/*-exe.py, citados en la sección).</summary>
public static class EnciclopediaTests
{
	/// <summary>La enciclopedia contra el exe: Widgets/datos/enciclopedia.json lo vuelca herramientas/widgets-exe.py enciclopedia
	/// (FUN_0041c5a2 con textos al azar, la transición cuadro a cuadro, un botón del índice pulsado y la lista desplazada).</summary>
	public class EnciclopediaWidgetsTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "enciclopedia.json"))).RootElement;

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
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"t {x} {y} {t} {f} {c} {a}");
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add($"m {x} {y} {w} {t} {f} {c} {a} {(k ? 1 : 0)}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"raton {i} {x} {y} {m}");
		}

		sealed class Datos2 : IEnciclopedia
		{
			public JsonElement Tablas;
			public byte[] Bytes(string t, int i) => Tablas.GetProperty(t)[i].EnumerateArray().Select(v => (byte)v.GetInt32()).ToArray();
			public byte[] Unidad(int tipo) => Bytes("unidades", tipo);
			public byte[] Avion(int tipo) => Bytes("aviones", tipo - 0x2d);
			public byte[] Arma(int n) => Bytes("armas", n);
			public string Texto(int id) => Tablas.GetProperty("textos")[id].GetString();
			public int Estado { get; set; }
			public readonly Dictionary<System.Action, uint> Funciones = new();
			public System.Action Funcion(uint f) { System.Action a = () => { }; Funciones[a] = f; return a; }
		}

		static void CompararSalida(string salida, Interfaz ui, System.Collections.Generic.IReadOnlyDictionary<System.Action, uint> funciones)
		{
			var s = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "destinos-salidas.json"))).RootElement.GetProperty("salidas")
				.EnumerateArray().First(x => x.GetProperty("salida").GetString() == salida).GetProperty("llamadas")[0];
			var e = s.EnumerateArray().Select(v => (long)v.GetInt64()).ToArray();   // FUN_0043f615: desde, hasta, modo, pantalla siguiente
			Assert.Equal(new long[] { e[1], e[2], e[3], e[4] }, new long[] { ui.Transicion.Actual, ui.Transicion.Destino, ui.Transicion.Modo, funciones[ui.Transicion.Siguiente] });
		}

		/// <summary>El jugador sale de la enciclopedia: la transición cierra con los mismos ids y modo que el exe (FUN_0041c572) y sigue con el menú principal.
		/// Datos: Widgets/datos/destinos-salidas.json lo vuelca herramientas/widgets-exe.py destinos-salidas.</summary>
		[Fact]
		public void SalirDeLaEnciclopediaVuelveAlMenuComoElExe()
		{
			var ui = new Interfaz();
			var d = new Datos2();
			Enciclopedia.Salir(ui, d);
			CompararSalida("enciclopedia", ui, d.Funciones);
		}

		static string Arbol(Win w)
		{
			var s = $"{w.Nombre()} {w.Id} {w.Estado} {w.Estilo} [{w.X0} {w.Y0} {w.X1} {w.Y1}]";
			if (w is Card c)
				s += $" <{c.Lamina} {c.Oro} {c.Combustible} {c.Hierro} {c.Demora} {c.Vida} {c.Blindaje} {c.Autonomia} {c.AltoTexto} {c.Movimiento | c.Velocidad << 8} {c.Movimiento} {c.Velocidad} {c.Arma1} {c.Arma2} {c.Arma3} {c.ArmaEspecial} {c.Cuenta} {c.ArmaExtra}> {c.Texto}";
			if (w is ScrollPanel sp) s += $" tope {sp.Tope}";
			if (w is Panel pa) s += " (" + string.Join(", ", pa.Hijos.Valores().Select(Arbol)) + ")";
			return s;
		}

		static string Arbol(JsonElement e)
		{
			var r = Ints(e.GetProperty("rect"));
			var s = $"{e.GetProperty("nombre").GetString()} {e.GetProperty("id").GetInt32()} {e.GetProperty("estado").GetInt32()} {e.GetProperty("estilo").GetInt32()} [{r[0]} {r[1]} {r[2]} {r[3]}]";
			if (e.TryGetProperty("ficha", out var f)) s += $" <{string.Join(" ", Ints(f))}> {e.GetProperty("texto").GetString()}";
			if (e.TryGetProperty("tope", out var tp)) s += $" tope {tp.GetInt32()}";
			if (e.TryGetProperty("hijos", out var h)) s += " (" + string.Join(", ", h.EnumerateArray().Select(Arbol)) + ")";
			return s;
		}

		/// <summary>La enciclopedia arma la ventana con las 39 fichas (datos, armas y texto partido de cada tipo) y las 3 láminas y el índice
		/// con sus botones como el exe; la transición la abre cuadro a cuadro con el mismo dibujo de las fichas visibles, las mismas vslots y las
		/// mismas posiciones; con el estado 0x102 sale en cuanto se abre; los botones del índice llevan la lista a su ficha o salen, y la lista
		/// se desplaza como en el exe.</summary>
		[ConRecursosFact]
		public void LaEnciclopediaEsComoLaDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			int abiertas = 0, salidas = 0, saltos = 0, armas = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Crema = col[5], Animar = true, Fuentes = fuentes };
				ui.Texto = id => $"T{id}";
				var d = new Datos2 { Tablas = Datos.GetProperty("tablas"), Estado = c.GetProperty("estado").GetInt32() };
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				Enciclopedia.Abrir(ui, d);
				var enc = (EncycloObj)raiz.Hijos.Valores().First();
				var bob = (Panel)raiz.Hijos.Valores().ElementAt(1);
				Assert.Equal(c.GetProperty("creado").EnumerateArray().Select(Arbol), raiz.Hijos.Valores().Select(Arbol));
				var siguiente = ui.Transicion.Siguiente;
				uint Man() => d.Funciones.TryGetValue(ui.Manejador, out var f) ? f : ui.Manejador == siguiente ? 0x41c58cu : ui.Manejador == enc.Salir ? 0x41c572u : 0x43f575u;
				var traza = new List<string>();
				int boton = c.GetProperty("boton").GetInt32(), b8 = c.GetProperty("b8").GetInt32(), j = 0;
				foreach (var q in c.GetProperty("cuadros").EnumerateArray())
				{
					string donde = $"caso {k} cuadro {j}";
					traza.Clear();
					ui.Traza = (id, s) => traza.Add($"{id}:{s}");
					if (!d.Funciones.ContainsKey(ui.Manejador)) ui.Manejador();
					var hijos = raiz.Hijos.Valores().ToList();
					if (j == 85 && hijos.Count > 1) { ((Panel)hijos[1]).Hijos.Valores().ElementAt(boton).Accion(); if (boton == 5) salidas++; else saltos++; }
					if (j == 100 && hijos.Count > 0 && hijos[0].Id == 0xc0) ((Panel)hijos[0]).Hijos.Valores().First().DireccionB8(b8);
					var p = new Grabador();
					raiz.Dibujar(p);
					ui.Traza = null;
					Assert.True(q.GetProperty("man").GetInt32() == Man(), $"{donde}: manejador {q.GetProperty("man").GetInt32():x} / {Man():x}");
					Assert.True(q.GetProperty("t").GetInt32() == ui.Transicion.Actual, $"{donde}: id de la transición");
					var ed = q.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(q.GetProperty("raiz").EnumerateArray().Select(r => string.Join(" ", Ints(r))), raiz.Hijos.Valores().Select(h => $"{h.Id} {h.Estado} {h.X0} {h.Y0}"));
					armas += p.Ops.Count(o => o.Contains("T694:"));
					j++;
				}
				if (c.GetProperty("cuadros").EnumerateArray().Any(q => q.GetProperty("man").GetInt32() == 0x41c58c)) abiertas++;
				Assert.Equal(c.GetProperty("final").EnumerateArray().Select(Arbol), raiz.Hijos.Valores().Select(Arbol));
				k++;
			}
			Assert.True(abiertas > 5 && salidas > 1 && saltos > 2 && armas > 20, $"sin ejercer: {abiertas} abiertas, {salidas} salidas, {saltos} saltos, {armas} líneas de armas");
		}
	}
}
