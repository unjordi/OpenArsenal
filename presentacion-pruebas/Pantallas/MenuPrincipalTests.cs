using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Tests.Sala;
using OpenArsenal.Presentacion.Tests.Widgets;
using OpenArsenal.Presentacion.Widgets;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Pantallas;

/// <summary>Banco «Menú principal, créditos y salida»: cada sección es la prueba de una pieza de la pantalla contra el exe (casos volcados de diferencial/ y herramientas/*-exe.py, citados en la sección).</summary>
public static class MenuPrincipalTests
{
	/// <summary>Cilindros del menú principal contra el exe: Widgets/datos/cilindros.json lo vuelca herramientas/widgets-exe.py cilindros
	/// (FUN_00441e78, FUN_00441ecf, FUN_00441f91 por página y cuadros de dibujo y palancas, con las acciones del menú enganchadas).</summary>
	public class CilindrosTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "cilindros.json"))).RootElement;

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

		sealed class Menu : IMenuCilindros
		{
			public readonly List<uint> Llamadas = new();
			public bool SinPrimera { get; set; }
			public bool Bandera10 { get; set; }
			public bool Red { get; set; }
			public bool SinRed { get; set; }
			public Action Accion(uint f) => () => Llamadas.Add(f == 0x441cad ? 0x441818 : f);
		}

		/// <summary>Sin red (0.3), en Custom Game (página 5) On-Line Game y Network Game quedan inactivos (texto gris, el ratón no los toca, su palanca
		/// tampoco) y Solo Game sigue activo; con red, los tres activos. Diferencia con el exe: docs/diferencias-con-el-exe.md.</summary>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void SinRedLosBotonesDeRedQuedanInactivos(bool sinRed)
		{
			var ui = new Interfaz { Animar = false, Texto = id => $"T{id}" };
			ui.Raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
			var top = new TopCylinder(ui, new Menu { SinRed = sinRed });
			var btm = top.Abajo;
			btm.Pagina = 5;
			btm.Dibujar(new Grabador());
			btm.Mover(0, 600);   // en pantalla (en reposo el cilindro está arriba, en y negativas, donde el ratón no llega)
			var botones = Hijos(btm).OfType<CylButton>().Where(b => (b.Estado & 1) == 0).ToList();
			bool Tocable(Win w) { (ui.Raton.X, ui.Raton.Y) = ((short)w.CentroX(), (short)w.CentroY()); return w.Tocar() == w; }
			var solo = botones.Single(b => b.Funcion == 0x00441c1e);
			Assert.True(Tocable(solo) && Tocable(solo.Palanca));
			foreach (var f in new uint[] { 0x00441c3f, 0x00441c2a })
			{
				var b = botones.Single(x => x.Funcion == f);
				Assert.Equal(!sinRed, Tocable(b));
				Assert.Equal(!sinRed, Tocable(b.Palanca));
				Assert.Equal(sinRed, (b.Estado & 0x10) != 0);
			}
		}

		static IEnumerable<Win> Hijos(Panel p) { for (var n = p.Hijos.Inicio.Sig; n != p.Hijos.Fin; n = n.Sig) yield return n.Valor; }

		static void Igual(JsonElement e, Win w, string donde)
		{
			string clase = e.GetProperty("clase").GetString()!;
			Assert.True(clase == w.GetType().Name, $"{donde}: clase {clase} / {w.GetType().Name}");
			Assert.True(e.GetProperty("id").GetInt32() == w.Id && e.GetProperty("estado").GetInt32() == w.Estado && e.GetProperty("estilo").GetInt32() == w.Estilo
				&& e.GetProperty("ayuda").GetInt32() == w.Ayuda && e.GetProperty("fuente").GetInt32() == w.Fuente,
				$"{donde}: id/estado/estilo/ayuda/fuente exe {e.GetProperty("id")}/{e.GetProperty("estado")}/{e.GetProperty("estilo")}/{e.GetProperty("ayuda")}/{e.GetProperty("fuente")} remake {w.Id}/{w.Estado}/{w.Estilo}/{w.Ayuda}/{w.Fuente}");
			Assert.True(Ints(e.GetProperty("rect")).SequenceEqual(new int[] { w.X0, w.Y0, w.X1, w.Y1 }), $"{donde}: rect");
			Assert.True(Ints(e.GetProperty("colores")).Select(v => (uint)v).SequenceEqual(new[] { w.ColorFondo, w.ColorBordeAlt, w.ColorBorde, w.ColorFondoAlt, w.ColorTexto, w.ColorTextoAlt }), $"{donde}: colores");
			if (w is CylButton b)
			{
				Assert.Equal(e.GetProperty("texto").GetInt32(), b.Texto);
				Assert.Equal(e.GetProperty("accion").GetInt64(), b.Funcion);
			}
			if (w is LangButton l) { Assert.Equal(e.GetProperty("idioma").GetInt32(), l.Idioma); Assert.Equal(e.GetProperty("nombre").GetString(), l.NombreIdioma); }
			if (w is CylSwitch s) Assert.Equal(e.GetProperty("sprite").GetInt32(), s.Sprite);
			if (w is SprWin sw) Assert.Equal(e.GetProperty("sprite").GetInt32(), sw.Sprite);
		}

		/// <summary>Cada página del menú arma los botones, palancas, ayudas y acciones del exe (con sus condiciones) y marca para cerrar los
		/// de la anterior; cada cuadro dibuja los cilindros, la cuerda, los botones por estado y las palancas que suben y bajan como en el
		/// exe, y la palanca pulsada lanza la acción de su botón.</summary>
		[Fact]
		public void LosCilindrosDelMenuSonComoLosDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int pulsadas = 0, subidas = 0, bajadas = 0, k = 0;
			foreach (var c in Datos.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], GrisOscuro = 0xccc, Amarillo = 0xaaa, Animar = false };
				ui.Texto = id => $"T{id}";
				ui.IdiomaActual = (byte)c.GetProperty("idioma").GetInt32();
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var w83 = new Win(ui, 0x83, 300, 10, 40, 20, 0x50, 0, 6, 1, 2, 3, 4, 5, 6) { Estado = 0 };
				raiz.Agregar(w83);
				var menu = new Menu { SinPrimera = c.GetProperty("cf95").GetInt32() != 0, Bandera10 = (c.GetProperty("banderas").GetInt32() & 0x10) != 0, Red = c.GetProperty("red").GetInt32() != 0 };
				ui.ElegirIdioma = _ => menu.Llamadas.Add(0x4425ac); // FUN_004425ac (vslot 0xf4 del LangButton)
				var top = new TopCylinder(ui, menu);
				var btm = top.Abajo;
				int pagina = c.GetProperty("pagina").GetInt32();
				if (pagina != 1) { btm.Pagina = (byte)pagina; btm.Dibujar(new Grabador()); }
				var hijos = Hijos(btm).ToList();
				var palancas = Hijos(btm.Palancas).ToList();
				var eh = c.GetProperty("hijos").EnumerateArray().ToList();
				Assert.True(eh.Count == hijos.Count, $"caso {k}: {eh.Count} hijos en el exe, {hijos.Count} en el remake");
				for (int i = 0; i < hijos.Count; i++) Igual(eh[i], hijos[i], $"caso {k} hijo {i}");
				var ep = c.GetProperty("palancas").EnumerateArray().ToList();
				Assert.Equal(ep.Count, palancas.Count);
				for (int i = 0; i < palancas.Count; i++)
				{
					Igual(ep[i], palancas[i], $"caso {k} palanca {i}");
					Assert.Equal(ep[i].GetProperty("boton").GetInt32(), hijos.IndexOf(((CylSwitch)palancas[i]).Boton));
				}
				Igual(c.GetProperty("top"), top, $"caso {k} top");
				Igual(c.GetProperty("btm"), btm, $"caso {k} btm");
				Assert.Equal(c.GetProperty("estado83").GetInt32(), w83.Estado);
				ui.Sonidos.Clear();
				top.Activar();
				if (c.GetProperty("activarBtm").GetInt32() != 0) btm.Activar();
				Assert.Equal(c.GetProperty("sonidosActivar").EnumerateArray().Select(Ints).Select(v => (v[0], v[1])), ui.Sonidos.Select(t => ((int)t.Id, t.X)));
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				int j = 0;
				foreach (var cu in c.GetProperty("cuadros").EnumerateArray())
				{
					ui.Animar = cu.GetProperty("animar").GetInt32() != 0;
					if (cu.GetProperty("pagina").GetInt32() != 0) btm.Pagina = (byte)cu.GetProperty("pagina").GetInt32();
					var est = Ints(cu.GetProperty("estados"));
					hijos = Hijos(btm).ToList(); palancas = Hijos(btm.Palancas).ToList();
					var mov = hijos.Skip(2).Concat(palancas).ToList();
					for (int i = 0; i < mov.Count; i++) mov[i].Estado = (ushort)est[i];
					var antes = palancas.Select(w => (int)((CylSwitch)w).Sprite).ToArray();
					traza.Clear(); menu.Llamadas.Clear(); ui.Sonidos.Clear();
					int pulsa = cu.GetProperty("pulsa").GetInt32();
					if (pulsa >= 0) { palancas[pulsa].Accion(); pulsadas++; }
					var p = new Grabador();
					top.Dibujar(p);
					string donde = $"caso {k} cuadro {j}";
					var ed = cu.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(ed.SequenceEqual(p.Ops), $"{donde}:\n exe {string.Join(" | ", ed)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(cu.GetProperty("llamadas").EnumerateArray().Select(v => (uint)v.GetInt64()), menu.Llamadas);
					Assert.Equal(cu.GetProperty("sonidos").EnumerateArray().Select(Ints).Select(v => (v[0], v[1])), ui.Sonidos.Select(t => ((int)t.Id, t.X)));
					var despues = Ints(cu.GetProperty("sprites"));
					Assert.Equal(despues, palancas.Select(w => (int)((CylSwitch)w).Sprite).ToArray());
					Assert.Equal(cu.GetProperty("rects").EnumerateArray().Select(Ints).SelectMany(v => v), new Win[] { top, btm, btm.Palancas }.SelectMany(w => new int[] { w.X0, w.Y0, w.X1, w.Y1 }));
					subidas += despues.Zip(antes, (a, b) => a > b ? 1 : 0).Sum();
					bajadas += despues.Zip(antes, (a, b) => a < b ? 1 : 0).Sum();
					j++;
				}
				k++;
			}
			Assert.True(pulsadas > 20 && subidas > 20 && bajadas > 20, $"sin ejercer: {pulsadas} pulsadas, {subidas} subidas, {bajadas} bajadas");
		}
	}

	/// <summary>Las acciones del menú principal y la transición entre pantallas contra el exe: Widgets/datos/menu.json lo vuelca
	/// herramientas/widgets-exe.py menu (FUN_00441bd8 … FUN_00441d59 sobre el menú de cilindros; FUN_0043f615 + FUN_0043f575 cuadro a cuadro).</summary>
	public class MenuFlujoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "menu.json"))).RootElement;

		static int[] Ints(JsonElement e) => e.EnumerateArray().Select(v => v.GetInt32()).ToArray();

		sealed class Nulo : IPintor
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

		sealed class Flujo2 : IFlujoMenu, IMenuCilindros
		{
			public Interfaz Ui;
			public PerfilApf Perfil { get; } = new();
			public int[] Bloqueos = new int[2];
			public readonly List<int> Llamados = new();
			public bool Bloqueado() { Llamados.Add(0); return Bloqueos[0] != 0; }
			public bool Bloqueado2() { Llamados.Add(1); return Bloqueos[1] != 0; }
			public ushort OpcionesPartida { get; set; }
			public int Modo = 0x77;
			public byte ModoPartida { set => Modo = value; }
			public readonly Dictionary<System.Action, uint> Pantallas = new();
			public System.Action Pantalla(uint f) { System.Action a = f == 0x004084ca ? () => Reinicios++ : () => { }; Pantallas[a] = f; return a; }
			public uint P198 = 0x7777, P19c = 0x7777;
			public void PonerPuntero(uint p, uint f) { if (p == 0x4bc198) P198 = f; else if (p == 0x4bc19c) P19c = f; }
			public System.Action Accion(uint f) => Flujo.Accion(Ui, this, f);
			public int Editor, Editor2, Reinicios;
			public void SalirDelEditor() { Editor &= 0xc7; Editor2 = 0; }
			public bool SinPrimera => false;
			public bool Bandera10 => (OpcionesPartida & 0x10) != 0;
			public bool Red => false;
		}

		/// <summary>Cada acción del menú cambia la página del cilindro (cerrando sus palancas), abre la ficha de la carrera una sola vez,
		/// pone las opciones, el modo y los punteros, y programa la transición a su pantalla como el exe, respetando los bloqueos de versión.</summary>
		[Fact]
		public void LasAccionesDelMenuSonComoLasDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int transiciones = 0, paginas = 0, fichas = 0, k = 0, volver = 0;
			foreach (var a in Datos.GetProperty("acciones").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Animar = false };
				ui.Texto = id => $"T{id}";
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var ed = Ints(a.GetProperty("editor"));
				var d = new Flujo2 { Ui = ui, Bloqueos = Ints(a.GetProperty("bloqueos")), OpcionesPartida = (ushort)a.GetProperty("o835a").GetInt32(), Editor = ed[0], Editor2 = -1 };
				var top = new TopCylinder(ui, d);
				raiz.Agregar(top);
				uint f = (uint)a.GetProperty("funcion").GetInt32();
				if (a.GetProperty("previo").GetInt32() != 0) { Flujo.Accion(ui, d, 0x441d59)(); ui.Transicion = null; }
				Flujo.Accion(ui, d, f)();
				var g = a.GetProperty("global");
				var t = Ints(g.GetProperty("t"));
				if (t[2] == 0x77) Assert.Null(ui.Transicion);
				else
				{
					Assert.Equal(t, new int[] { ui.Transicion.Actual, ui.Transicion.Destino, ui.Transicion.Modo });
					Assert.Equal(g.GetProperty("sig").GetInt32(), (int)d.Pantallas[ui.Transicion.Siguiente]);
					transiciones++;
				}
				Assert.Equal(g.GetProperty("p198").GetInt32(), (int)d.P198);
				Assert.Equal(g.GetProperty("p19c").GetInt32(), (int)d.P19c);
				Assert.Equal(g.GetProperty("o835a").GetInt32(), d.OpcionesPartida);
				Assert.Equal(g.GetProperty("m36c").GetInt32(), d.Modo);
				Assert.Equal(a.GetProperty("pagina").GetInt32(), top.Abajo.Pagina);
				Assert.Equal(a.GetProperty("palancas").GetInt32(), top.Abajo.Palancas.Estado);
				Assert.Equal(Ints(a.GetProperty("llamados")), d.Llamados.ToArray());
				Assert.Equal(a.GetProperty("reinicios").GetInt32(), d.Reinicios);
				if (d.Editor2 != -1) { Assert.Equal(ed[1], d.Editor); Assert.Equal(ed[2], d.Editor2); volver++; }
				Assert.Equal(a.GetProperty("raiz").EnumerateArray().Select(r => $"{r[0].GetString()} {r[1].GetInt32()} {r[2].GetInt32()} [{string.Join(",", r[3].EnumerateArray().Select(x => x.GetString()))}]"),
					raiz.Hijos.Valores().Select(h => $"{h.Nombre()} {h.Id} {h.Estado} [{string.Join(",", ((Panel)h).Hijos.Valores().Select(x => $"{x.Nombre()}:{x.Id}"))}]"));
				if (top.Abajo.Pagina != 0) paginas++;
				if (raiz.Hijos.Valores().Any(h => h is PapersObj)) fichas++;
				k++;
			}
			Assert.True(transiciones > 30 && paginas > 30 && fichas > 10 && volver > 3, $"sin ejercer: {transiciones} transiciones, {paginas} páginas, {fichas} fichas, {volver} vueltas al menú");
		}

		/// <summary>La transición lleva cada ventana del id vigente a reposo (o la abre, con el modo 1), la marca con el modo 2, avanza el id
		/// hacia el destino y al llegar marca la raíz (modo 4) y pasa a lo siguiente, cuadro a cuadro como el exe.</summary>
		[Fact]
		public void LaTransicionEntrePantallasEsComoLaDelExe()
		{
			var col = Ints(Datos.GetProperty("colores")).Select(v => (uint)v).ToArray();
			int llegadas = 0;
			foreach (var p in Datos.GetProperty("pasos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Animar = true };
				ui.Texto = id => $"T{id}";
				var raiz = new Panel(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6);
				ui.Raiz = raiz;
				var d = new Flujo2 { Ui = ui };
				var pres = p.GetProperty("presentes").EnumerateArray().Select(x => x.GetString()).ToList();
				if (pres.Contains("top")) raiz.Agregar(new TopCylinder(ui, d));
				if (pres.Contains("ficha"))
				{
					var f = new PapersObj(ui, d.Perfil, 0x83, 0x28a, 0x50, -0x10e, 0, false);
					raiz.Agregar(f);
					if (pres.Contains("ficha-activa")) f.Activar();
				}
				var pr = Ints(p.GetProperty("programa"));
				bool llego = false;
				Flujo.Programar(ui, (ushort)pr[0], (ushort)pr[1], (byte)pr[2], () => { });
				var siguiente = ui.Transicion.Siguiente;
				int c = 0;
				foreach (var q in p.GetProperty("cuadros").EnumerateArray())
				{
					if (ui.Manejador != siguiente) ui.Manejador();
					raiz.Dibujar(new Nulo());
					Assert.True(q[0].GetInt32() == ui.Transicion.Actual, $"cuadro {c}: id");
					Assert.True((q[1].GetInt32() != 0) == (ui.Manejador == siguiente), $"cuadro {c}: manejador");
					Assert.Equal(q[2].EnumerateArray().Select(x => string.Join(" ", Ints(x))), raiz.Hijos.Valores().Select(h => $"{h.Id} {h.Estado} {h.X0} {h.Y0}"));
					llego |= ui.Manejador == siguiente;
					c++;
				}
				if (llego) llegadas++;
			}
			Assert.True(llegadas > 15, $"sin ejercer: {llegadas} llegadas");
		}
	}

	/// <summary>Menú principal (FUN_004427fc, dibujo FUN_004428b2) contra el exe: Sala/datos/menu.json lo vuelca herramientas/sala-exe.py menu
	/// (30 menús: pantalla, imagen y fecha al azar; temporizador al azar en cada cuadro).</summary>
	public class MenuPrincipalSalaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "menu.json"))).RootElement;

		sealed class Grabador : IPintor, IFondoMenu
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
			public void Imagen(int x, int y, int an, int al) => Ops.Add($"img {x} {y} {an} {al}");
			public void Fundido(int an, int al, int n) => Ops.Add($"fundido {an} {al} {n}");
		}

		/// <summary>Al entrar al menú, la imagen queda centrada, la fecha y la versión en sus esquinas y la pantalla anterior se desvanece 4
		/// niveles cada vez que vence el temporizador, hasta soltarse, como en el exe.</summary>
		[Fact]
		public void ElMenuSeDibujaYSeDesvaneceComoEnElExe()
		{
			var cuadros = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var pa = c.GetProperty("pantalla").EnumerateArray().Select(x => (short)x.GetInt32()).ToArray();
				var im = c.GetProperty("imagen").EnumerateArray().Select(x => (short)x.GetInt32()).ToArray();
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, Granate = 8, AnchoPantalla = pa[0], AltoPantalla = pa[1] };
				var g = new Grabador();
				var fecha = c.GetProperty("fecha").GetString();
				var m = new MenuPrincipal(ui, im[0], im[1], "v2.D") { Fecha = () => fecha, Fondo = g };
				foreach (var q in c.GetProperty("cuadros").EnumerateArray())
				{
					m.Temporizador = q.GetProperty("t").GetInt32();
					g.Ops.Clear();
					m.Dibujar(g);
					Assert.Equal(q.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(x =>
						x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetInt64().ToString()))), g.Ops);
					cuadros++;
				}
			}

			Assert.True(cuadros > 1000);
		}
	}
}
