using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// Menú del recuadro contra el exe: datos/menu.json lo genera `herramientas/seleccion-exe.py menu … --casos 150 --semilla 1` (secuencias
	// al azar de abrir, agregar celdas, rellenar, colocar junto al ratón, cerrar, pulsar el botón de cerrar y consultar si tiene una celda).
	public class MenuTests
	{
		sealed record Estado(int estado, int[] rect);
		sealed record Hijo(int estado, int[] rect, int id, int texto, int sprite, int ayuda, int estilo, int cierra, int spr);
		sealed record MenuExe(int estado, int[] rect, int id, Hijo[] hijos);
		sealed record Paso(string op, JsonElement arg, int[] xy, MenuExe menu, int[] colgados, int opciones, int[] traza);
		sealed record Caso(Estado raiz, Paso[] pasos);
		sealed record Datos(int[] colores, Caso[] casos);

		/// <summary>El menú se abre (o se rehace) con su botón de cerrar, crece de fila en fila con sus celdas de tres en tres, se completa con
		/// celdas vacías, se coloca junto al ratón dentro de la vista y se cierra (también con su botón); menú, celdas, menús viejos y la
		/// bandera 4 iguales al exe tras cada paso.</summary>
		[Fact]
		public void ElMenuDelRecuadroSeArmaComoElDelExe()
		{
			var d = JsonSerializer.Deserialize<Datos>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "menu.json")));
			var c0 = d.colores.Select(v => (uint)v).ToArray();
			var cuenta = new Dictionary<string, int>();
			int rehechos = 0, recolocados = 0, k = 0;
			foreach (var c in d.casos)
			{
				var ui = new Interfaz { Negro = c0[0], Gris = c0[1], Blanco = c0[2], Verde = c0[3], GrisClaro = c0[4], Granate = 0x888 };
				var traza = new List<int>();
				ui.Traza = (id, s) => traza.Add(id << 16 | s);
				var r = c.raiz.rect;
				var raiz = new Panel(ui, 1, 0, (short)r[1], 640, (short)(r[3] - r[1] + 1), 0x50, 10, 11, 12, 6);
				var menu = new MenuDelRecuadro(ui, raiz) { Opcion4 = true };
				var colgados = new List<UserPanel>();
				short x = 0, y = 0;
				foreach (var p in c.pasos)
				{
					traza.Clear();
					switch (p.op)
					{
						case "abrir":
							if (menu.Actual != null) rehechos++;
							menu.Abrir((ushort)p.arg.GetInt32());
							if (!colgados.Contains(menu.Actual)) colgados.Add(menu.Actual);
							x = y = 0;
							menu.Opcion4 = true;   // el escenario: el generador deja DAT_004d6678 = 4 tras abrir
							menu.Opcion2 = false;
							break;
						case "celda":
							var a = p.arg.EnumerateArray().Select(e => e.GetInt32()).ToArray();
							Action<Button> accion = a[5] != 0 ? _ => menu.Cerrar() : _ => { };
							menu.AgregarCelda(new ToggleButton(ui, x, y, (ushort)a[0], (ushort)a[1], accion, a[2] != 0, a[3] != 0, (ushort)a[4]), ref x, ref y);
							break;
						case "muchas":
							for (var i = 0; i < p.arg.GetInt32(); i++)
								menu.AgregarCelda(new ToggleButton(ui, x, y, (ushort)i, (ushort)(0x100 + i), _ => { }, false, false, 5), ref x, ref y);
							break;
						case "rellenar": menu.Rellenar(x, y); break;
						case "colocar":
							if (p.arg[2].GetInt32() != 0) menu.Actual.Estado &= 0xfff7;   // el escenario: vuelve a colocarse desde cero
							if ((menu.Actual.Estado & 8) != 0) recolocados++;
							menu.Colocar(p.arg[0].GetInt32(), p.arg[1].GetInt32());
							break;
						case "cerrar": menu.Cerrar(); break;
						case "pulsar": menu.Actual.Hijos.Valores().OfType<SprButton>().First().Accion(); break;
						case "una": Assert.Equal(p.arg.GetInt32() != 0, menu.UnaCelda()); break;
					}

					var lugar = $"caso {k}, {p.op} {p.arg}";
					cuenta[p.op] = cuenta.GetValueOrDefault(p.op) + 1;
					Assert.True(p.xy.SequenceEqual(new int[] { x, y }), $"{lugar}: x/y");
					Assert.True((p.menu == null) == (menu.Actual == null), $"{lugar}: menú");
					if (p.menu != null)
					{
						var m = menu.Actual;
						Assert.True(p.menu.estado == m.Estado && p.menu.id == m.Id && p.menu.rect.SequenceEqual(new int[] { m.X0, m.Y0, m.X1, m.Y1 }), $"{lugar}: panel");
						var hijos = m.Hijos.Valores().ToList();
						Assert.Equal(p.menu.hijos.Length, hijos.Count);
						foreach (var (e, h) in p.menu.hijos.Zip(hijos))
						{
							var b = (Button)h;
							var esperado = $"{e.id} {e.estado} {string.Join(",", e.rect)} {e.texto} {e.sprite} {e.ayuda} {e.estilo} {e.spr}";
							Assert.Equal(esperado, $"{b.Id} {b.Estado} {b.X0},{b.Y0},{b.X1},{b.Y1} {b.Texto} {b.Sprite} {b.Ayuda} {b.Estilo} {(b is SprButton ? 1 : 0)}");
						}
					}

					Assert.True(p.colgados.SequenceEqual(colgados.Select(u => (int)u.Estado)), $"{lugar}: colgados");
					Assert.True(((p.opciones & 4) != 0) == menu.Opcion4 && ((p.opciones & 2) != 0) == menu.Opcion2, $"{lugar}: DAT_004d6678");
					if (p.op == "colocar")
						Assert.Equal(p.traza, traza.Where(t => menu.Actual != null && t >> 16 == menu.Actual.Id).Select(t => t & 0xffff));
				}

				k++;
			}

			Assert.True(new[] { "abrir", "celda", "rellenar", "colocar", "cerrar", "pulsar", "una" }.All(o => cuenta.GetValueOrDefault(o) > 30)
				&& rehechos > 20 && recolocados > 5, $"sin ejercer: {string.Join(",", cuenta)}, {rehechos} rehechos, {recolocados} recolocados");
		}
	
		sealed class Enfocada : ISeleccionable
		{
			public int Tipo { get; init; }
			public byte Grupo { get; set; }
			public bool Marcada { get; set; }
			public bool EsUnidad { get; init; }
			public string NombreUnidad { get; init; }
			public byte Rango { get; init; }
			public bool PuedePatrullar { get; init; }
			public uint Banderas30Fija { init => B30 = value; }
			public byte Banderas32 { get; init; }
			public Dictionary<int, int> Variables = new();
			public int Variable(int n) => Variables.GetValueOrDefault(n);
			public byte Dueno { get; init; }
			public bool TieneVida { get; init; }
			public bool Destruible { get; init; }
			public Dictionary<int, string> Lineas = new();
			public string Linea(int vslot) => Lineas.GetValueOrDefault(vslot);
			public List<string> Llamadas;
			public void MostrarAlcance() => Llamadas.Add("alcance 0");
			public uint B30;
			public uint Banderas30 => B30;
			public void AlternarConservar() => B30 ^= 0x80000000;
			public bool NecesitaServicioFijo { init => servicio = value; }
			bool servicio;
			public bool NecesitaServicio => servicio;
			public int Indice;
			public int Id { get; init; }
			public void Recuadro() => Llamadas.Add($"recuadro {Indice}");
			public byte Encargo { get; init; } = 0xff;
			public byte Cantidad { get; init; }
			public bool Produce { get; init; }
			public bool ConCantidad { get; init; }
			public bool ConReunion { get; init; }
			public bool ConPuntoReunion { get; init; }
			public int Desde;
			public int[] Puede = Array.Empty<int>();
			public bool PuedeProducir(int t) => t - Desde >= 0 && t - Desde < Puede.Length && Puede[t - Desde] != 0;
			public void Encargar(int t) => Llamadas.Add($"encargar {t}");
			public List<ISeleccionable> Lleva = new();
			public IReadOnlyList<ISeleccionable> Pasajeros => Lleva;
		}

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

		static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

		/// <summary>El menú se dibuja como en el exe: su ícono y su título según el tipo (la enfocada con su rango y nombre, el tipo de la
		/// enfocada o los textos fijos) y luego sus celdas; dibujo y vslots iguales.</summary>
		[Fact]
		public void ElMenuDelRecuadroSeDibujaComoElDelExe()
		{
			var raizJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "menu-dibujo.json"))).RootElement;
			var c0 = raizJson.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt32()).ToArray();
			var titulos = new Dictionary<int, int>();
			int k = 0;
			foreach (var c in raizJson.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = c0[0], Gris = c0[1], Blanco = c0[2], Verde = c0[3], GrisClaro = c0[4], Granate = 0x888, Texto = id => $"#{id}" };
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var raiz = new Panel(ui, 1, 0, 0, 640, 456, 0x50, 10, 11, 12, 6);
				var menu = new MenuDelRecuadro(ui, raiz);
				var e = c.GetProperty("enfocada");
				var donde = e.GetProperty("donde").GetString();
				ISeleccionable enf = donde == "nada" ? null : new Enfocada { EsUnidad = donde == "unidad", Tipo = e.GetProperty("tipo").GetInt32(),
					Rango = (byte)e.GetProperty("rango").GetInt32(), NombreUnidad = e.GetProperty("nombre").GetString() };
				menu.Enfocada = () => enf;
				var tipo = c.GetProperty("tipo").GetInt32();
				menu.Abrir((ushort)tipo);
				short x = 0, y = 0;
				foreach (var a in c.GetProperty("celdas").EnumerateArray().Select(v => v.EnumerateArray().Select(z => z.GetInt32()).ToArray()))
					menu.AgregarCelda(new ToggleButton(ui, x, y, (ushort)a[0], (ushort)a[1], null, a[2] != 0, a[3] != 0, (ushort)a[4]), ref x, ref y);
				if (c.GetProperty("raton").ValueKind != JsonValueKind.Null)
					menu.Colocar(c.GetProperty("raton")[0].GetInt32(), c.GetProperty("raton")[1].GetInt32());
				traza.Clear();
				var p = new Grabador();
				menu.Actual.Dibujar(p);
				var esperado = c.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"caso {k}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(c.GetProperty("traza").EnumerateArray().Select(t => $"{t[0].GetInt32()}:{t[1].GetInt32()}"), traza);
				if (p.Ops.Any(o => o.StartsWith("c ") && o.Split(' ')[2] == "18")) titulos[tipo] = titulos.GetValueOrDefault(tipo) + 1;
				k++;
			}

			Assert.True(new[] { 0x6f, 0x70, 0x71, 0x72, 0x73 }.All(t => titulos.GetValueOrDefault(t) > 5), $"sin ejercer: {string.Join(",", titulos)}");
		}
	
		/// <summary>Las celdas propias de los menús (patrulla, producción con su barra y tipo de la selección con su cuenta) se dibujan como en
		/// el exe según la enfocada, y la de la selección responde al ratón (sale, se pulsa, se suelta y hace su acción) igual.</summary>
		[Fact]
		public void LasCeldasDeLosMenusSonComoLasDelExe()
		{
			var raizJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "menu-celdas.json"))).RootElement;
			var c0 = raizJson.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt32()).ToArray();
			var visto = new Dictionary<string, int>();
			int k = 0;
			foreach (var c in raizJson.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = c0[0], Gris = c0[1], Blanco = c0[2], Verde = c0[3], GrisClaro = c0[4], Granate = 0x888, Rojo = 0x999, Texto = id => $"#{id}" };
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var menu = new MenuDelRecuadro(ui, new Panel(ui, 1, 0, 0, 640, 456, 0x50, 10, 11, 12, 6));
				Enfocada enf = null;
				if (c.GetProperty("enfocada").ValueKind != JsonValueKind.Null)
				{
					var e = c.GetProperty("enfocada");
					enf = new Enfocada { EsUnidad = true, PuedePatrullar = e.GetProperty("patrulla").GetInt32() != 0, Banderas30Fija = e.GetProperty("b30").GetUInt32(),
						Banderas32 = (byte)(e.GetProperty("b30").GetUInt32() >> 16) };
					enf.Variables[0x1d] = e.GetProperty("v1d").GetInt32();
					enf.Variables[10] = e.GetProperty("v10").GetInt32();
					enf.Variables[9] = e.GetProperty("v9").GetInt32();
				}
				menu.Enfocada = () => enf;
				menu.Abrir(0x6f);
				var xy = c.GetProperty("xy").EnumerateArray().Select(v => (short)v.GetInt32()).ToArray();
				var a = c.GetProperty("celda").EnumerateArray().Select(v => v.GetInt32()).ToArray();
				int acciones = 0;
				Action<Button> accion = _ => acciones++;
				var clase = c.GetProperty("clase").GetString();
				ToggleButton celda = clase switch
				{
					"patrulla" => new CeldaPatrulla(ui, menu, xy[0], xy[1], accion, a[2] != 0),
					"produccion" => new CeldaProduccion(ui, menu, xy[0], xy[1], (ushort)a[0], (ushort)a[1], accion, a[2] != 0, a[3] != 0, (ushort)a[4]),
					_ => new CeldaSeleccion(ui, xy[0], xy[1], (ushort)a[1], accion, (ushort)a[4], (short)c.GetProperty("cuenta").GetInt32()),
				};
				short x0 = 0, y0 = 0;
				menu.AgregarCelda(celda, ref x0, ref y0);
				celda.Estado = (ushort)c.GetProperty("estado").GetInt32();
				var lugar = $"caso {k} ({clase})";
				Assert.True(c.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()).SequenceEqual(new int[] { celda.X0, celda.Y0, celda.X1, celda.Y1 }), $"{lugar}: rect");
				traza.Clear();
				var p = new Grabador();
				celda.Dibujar(p);
				var esperado = c.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"{lugar}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(c.GetProperty("traza").EnumerateArray().Select(t => $"{t[0].GetInt32()}:{t[1].GetInt32()}"), traza);
				if (p.Ops.Any(o => o.StartsWith("b ") && o.Contains(" 5 9"))) visto["patrulla"] = visto.GetValueOrDefault("patrulla") + 1;
				if (p.Ops.Count(o => o.StartsWith("r ")) >= 2 && clase == "produccion") visto["barra"] = visto.GetValueOrDefault("barra") + 1;
				if (c.TryGetProperty("raton", out var r))
				{
					ui.Raton.X = (short)r.GetProperty("x").GetInt32();
					ui.Raton.Y = (short)r.GetProperty("y").GetInt32();
					ui.Raton.Palabra = (ushort)r.GetProperty("palabra").GetInt32();
					traza.Clear();
					celda.ProcesarRaton();
					Assert.Equal(r.GetProperty("traza").EnumerateArray().Select(v => v.GetInt32()), traza.Where(t => t.StartsWith("56:")).Select(t => int.Parse(t[3..])));
					Assert.True(r.GetProperty("despues").GetInt32() == celda.Estado && r.GetProperty("acciones").GetInt32() == acciones, $"{lugar}: ratón");
					visto["raton" + acciones] = visto.GetValueOrDefault("raton" + acciones) + 1;
				}

				k++;
			}

			Assert.True(visto.GetValueOrDefault("patrulla") > 30 && visto.GetValueOrDefault("barra") > 30 && visto.GetValueOrDefault("raton1") > 5
				&& visto.GetValueOrDefault("raton0") > 30, $"sin ejercer: {string.Join(",", visto)}");
		}
	
		/// <summary>El menú de una unidad propia y enfocada se arma con las celdas que le tocan (ícono, información, armas si tiene vida,
		/// patrulla, destruir y conservar en el editor), se dibuja con sus renglones y su alcance, y sus celdas mandan patrullar o destruir,
		/// alternan conservar o cierran; todo igual al exe.</summary>
		[Fact]
		public void ElMenuDeUnidadEsComoElDelExe()
		{
			var raizJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "menu-unidad.json"))).RootElement;
			var c0 = raizJson.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt32()).ToArray();
			var visto = new Dictionary<string, int>();
			int k = 0;
			foreach (var c in raizJson.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = c0[0], Gris = c0[1], Blanco = c0[2], Verde = c0[3], GrisClaro = c0[4], Granate = 0x888, Rojo = 0x999, Texto = id => $"#{id}" };
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var llamadas = new List<string>();
				var resp = c.GetProperty("resp");
				int R(int off) => resp.TryGetProperty(off.ToString(), out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;
				var u = new Enfocada { EsUnidad = true, Id = c.GetProperty("id").GetInt32(), Tipo = c.GetProperty("tipo").GetInt32(), Dueno = (byte)c.GetProperty("dueno").GetInt32(),
					Rango = (byte)c.GetProperty("rango").GetInt32(), NombreUnidad = c.GetProperty("nombre").GetString(), TieneVida = R(0x8c) != 0,
					PuedePatrullar = R(0x50) != 0, Destruible = R(0x40) != 0, Banderas30Fija = c.GetProperty("b30").GetUInt32(),
					Banderas32 = (byte)(c.GetProperty("b30").GetUInt32() >> 16), Llamadas = llamadas };
				foreach (var off in new[] { 0x358, 0x360, 0x364, 0x368, 0x36c, 0x370 })
					if (resp.TryGetProperty(off.ToString(), out var t)) u.Lineas[off] = t.GetString();
				var opciones = c.GetProperty("opciones").GetInt32();
				var menu = new MenuDelRecuadro(ui, new Panel(ui, 1, 0, 0, 640, 456, 0x50, 10, 11, 12, 6))
				{
					JugadorLocal = 2, Editor = (opciones & 8) != 0, Opcion2 = (opciones & 2) != 0, Opcion4 = (opciones & 4) != 0,
					Patrullar = _ => llamadas.Add("patrullar 0"), DestruirPorRed = id => llamadas.Add($"destruir {id}"),
				};
				ISeleccionable enf = c.GetProperty("enfocada").GetInt32() != 0 ? u : null;
				menu.Enfocada = () => enf;
				menu.MenuUnidad(u, c.GetProperty("raton")[0].GetInt32(), c.GetProperty("raton")[1].GetInt32());
				var lugar = $"caso {k}";
				Assert.True(c.TryGetProperty("menu", out var m) == (menu.Actual != null), $"{lugar}: menú");
				if (menu.Actual == null) visto["sin menú"] = visto.GetValueOrDefault("sin menú") + 1;
				if (menu.Actual != null)
				{
					var a = menu.Actual;
					Assert.True(m.GetProperty("id").GetInt32() == a.Id && m.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()).SequenceEqual(new int[] { a.X0, a.Y0, a.X1, a.Y1 }), $"{lugar}: panel");
					var hijos = a.Hijos.Valores().ToList();
					var clases = new Dictionary<Type, string> { [typeof(SprButton)] = "Cerrar", [typeof(ToggleButton)] = "Toggle", [typeof(CeldaPatrulla)] = "Patrulla",
						[typeof(CeldaIcono)] = "Icono", [typeof(CeldaInfo)] = "Info", [typeof(CeldaArmas)] = "Armas" };
					Assert.Equal(c.GetProperty("hijos").EnumerateArray().Select(h => $"{h.GetProperty("clase").GetString()} {h.GetProperty("estado").GetInt32()} {string.Join(",", h.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()))} {h.GetProperty("texto").GetInt32()} {h.GetProperty("sprite").GetInt32()} {h.GetProperty("ayuda").GetInt32()}"),
						hijos.Select(h => $"{clases[h.GetType()]} {h.Estado} {h.X0},{h.Y0},{h.X1},{h.Y1} {(h as Button)?.Texto ?? 0} {(h as Button)?.Sprite ?? 0} {h.Ayuda}"));
					if (c.GetProperty("edificio").GetInt32() != 0)
						enf = new Enfocada { EsUnidad = false, Llamadas = llamadas };   // el escenario: la enfocada pasa a ser un edificio
					traza.Clear(); llamadas.Clear();
					var p = new Grabador();
					a.Dibujar(p);
					var esperado = c.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
					Assert.True(esperado.SequenceEqual(p.Ops), $"{lugar}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.Equal(c.GetProperty("traza").EnumerateArray().Select(t => $"{t[0].GetInt32()}:{t[1].GetInt32()}"), traza);
					Assert.Equal(c.GetProperty("al_dibujar").EnumerateArray().Select(l => $"{l[0].GetString()} {l[1].GetInt32()}"), llamadas);
					foreach (var h in hijos) visto[clases[h.GetType()]] = visto.GetValueOrDefault(clases[h.GetType()]) + 1;
					if (c.TryGetProperty("pulsa", out var pu))
					{
						llamadas.Clear();
						var h = hijos[pu.GetProperty("hijo").GetInt32()];
						h.Accion();
						Assert.Equal(pu.GetProperty("llamadas").EnumerateArray().Select(l => $"{l[0].GetString()} {l[1].GetInt32()}"), llamadas);
						Assert.True(pu.GetProperty("b30").GetUInt32() == u.B30 && (pu.GetProperty("menu").GetInt32() != 0) == (menu.Actual != null)
							&& ((pu.GetProperty("opciones").GetInt32() & 4) != 0) == menu.Opcion4 && ((pu.GetProperty("opciones").GetInt32() & 2) != 0) == menu.Opcion2,
							$"{lugar}: pulsar {pu.GetProperty("hijo").GetInt32()}");
						foreach (var l in llamadas) visto[l.Split(' ')[0]] = visto.GetValueOrDefault(l.Split(' ')[0]) + 1;
						if (pu.GetProperty("b30").GetUInt32() != c.GetProperty("b30").GetUInt32()) visto["conservar"] = visto.GetValueOrDefault("conservar") + 1;
					}
				}

				k++;
			}

			Assert.True(new[] { "Icono", "Info", "Armas", "Patrulla", "Toggle", "patrullar", "destruir", "conservar", "sin menú" }.All(v => visto.GetValueOrDefault(v) > 3),
				$"sin ejercer: {string.Join(",", visto)}");
		}
	
		/// <summary>Al terminar una selección el menú se arma como en el exe: sin nada o con una sola unidad no hay menú (la única queda
		/// seleccionada), con varias una celda de servicio y una por tipo con su cuenta (ninguna si todas son del mismo tipo); y sus celdas
		/// dejan solo ese tipo o las que piden servicio (con el bit 7 del ratón, al revés) y rehacen el menú; selección, marcas, enfocada,
		/// recuadro y menú iguales al exe.</summary>
		[Fact]
		public void ElMenuDeLaSeleccionEsComoElDelExe()
		{
			var raizJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "menu-seleccion.json"))).RootElement;
			var c0 = raizJson.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt32()).ToArray();
			// el tipo del ícono de una celda (FUN_004182e9) para cada sprite, con sus cuatro tramos y sus bordes
			var iconos = raizJson.GetProperty("tipo_de_icono").EnumerateArray().Select(v => v.GetInt32()).ToArray();
			Assert.NotEmpty(iconos);
			for (var sp = 0; sp < iconos.Length; sp++)
				Assert.True(iconos[sp] == MenuDelRecuadro.TipoDeIcono((ushort)sp), $"sprite {sp:x}: exe {iconos[sp]}, remake {MenuDelRecuadro.TipoDeIcono((ushort)sp)}");
			var visto = new Dictionary<string, int>();
			int k = 0;
			foreach (var c in raizJson.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = c0[0], Gris = c0[1], Blanco = c0[2], Verde = c0[3], GrisClaro = c0[4], Granate = 0x888, Texto = id => $"#{id}" };
				var llamadas = new List<string>();
				var tipos = c.GetProperty("tipos").EnumerateArray().Select(v => v.GetInt32()).ToArray();
				var serv = c.GetProperty("servicio").EnumerateArray().Select(v => v.GetInt32()).ToArray();
				var us = tipos.Select((t, i) => new Enfocada { EsUnidad = true, Tipo = t, Dueno = 2, NecesitaServicioFijo = serv[i] != 0, Llamadas = llamadas, Indice = i }).ToArray();
				var menu = new MenuDelRecuadro(ui, new Panel(ui, 1, 0, 0, 640, 456, 0x50, 10, 11, 12, 6)) { JugadorLocal = 2 };
				var g = new GruposDeControl { JugadorLocal = 2 };
				menu.Grupos = g;
				g.MenuSeleccion = m => menu.MenuSeleccion(g, m);
				menu.Enfocada = () => g.Enfocada;
				foreach (var u in us)
				{
					g.Seleccion.Add(u);
					u.Marcada = true;
					g.TiposSeleccion |= 1ul << u.Tipo;
				}

				var r = c.GetProperty("raton");
				ui.Raton.X = (short)r[0].GetInt32();
				ui.Raton.Y = (short)r[1].GetInt32();
				ui.Raton.Palabra = (ushort)r[2].GetInt32();
				menu.MenuSeleccion(g, c.GetProperty("armar").GetInt32() != 0);
				void Comparar(JsonElement t, string lugar)
				{
					Assert.True(((t.GetProperty("opciones").GetInt32() & 4) != 0) == menu.Opcion4 && ((t.GetProperty("opciones").GetInt32() & 2) != 0) == menu.Opcion2,
						$"{lugar}: DAT_004d6678");
					Assert.Equal(t.GetProperty("seleccion").EnumerateArray().Select(v => v.GetInt32()), g.Seleccion.Select(u => Array.IndexOf(us, (Enfocada)u)));
					Assert.True(t.GetProperty("enfocada").GetInt32() == (g.Enfocada == null ? -1 : Array.IndexOf(us, (Enfocada)g.Enfocada)), $"{lugar}: enfocada");
					Assert.Equal(t.GetProperty("marcada").EnumerateArray().Select(v => v.GetInt32()), us.Select(u => u.Marcada ? 1 : 0));
					Assert.Equal(t.GetProperty("llamadas").EnumerateArray().Select(l => $"{l[0].GetString()} {l[1].GetInt32()}"), llamadas);
					var m = t.GetProperty("menu");
					Assert.True((m.ValueKind == JsonValueKind.Null) == (menu.Actual == null), $"{lugar}: menú");
					if (menu.Actual == null)
						return;
					var a = menu.Actual;
					Assert.True(m.GetProperty("id").GetInt32() == a.Id && m.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()).SequenceEqual(new int[] { a.X0, a.Y0, a.X1, a.Y1 }), $"{lugar}: panel");
					Assert.Equal(m.GetProperty("hijos").EnumerateArray().Select(h => $"{h.GetProperty("clase").GetString()} {h.GetProperty("estado").GetInt32()} {string.Join(",", h.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()))} {h.GetProperty("sprite").GetInt32()} {h.GetProperty("ayuda").GetInt32()} {h.GetProperty("cuenta").GetInt32()}"),
						a.Hijos.Valores().Select(h => $"{(h is SprButton ? "Cerrar" : h is CeldaSeleccion ? "Seleccion" : "Toggle")} {h.Estado} {h.X0},{h.Y0},{h.X1},{h.Y1} {((Button)h).Sprite} {h.Ayuda} {(h as CeldaSeleccion)?.Cuenta ?? 0}"));
				}

				Comparar(c.GetProperty("tras"), $"caso {k}");
				visto[menu.Actual == null ? "sin menú" : "menú"] = visto.GetValueOrDefault(menu.Actual == null ? "sin menú" : "menú") + 1;
				if (c.TryGetProperty("pulsa", out var p))
				{
					llamadas.Clear();
					ui.Raton.Palabra = (ushort)p.GetProperty("palabra").GetInt32();
					var celda = (CeldaSeleccion)menu.Actual.Hijos.Valores().ElementAt(p.GetProperty("celda").GetInt32());
					var clave = $"{(celda.Sprite == 0x16be ? "servicio" : "tipo")} {(ui.Raton.Palabra & 0x80) >> 7}";
					visto[clave] = visto.GetValueOrDefault(clave) + 1;
					celda.Accion();
					Comparar(p.GetProperty("tras"), $"caso {k} (pulsa)");
				}

				k++;
			}

			Assert.True(new[] { "menú", "sin menú", "servicio 0", "servicio 1", "tipo 0", "tipo 1" }.All(v => visto.GetValueOrDefault(v) > 10), $"sin ejercer: {string.Join(",", visto)}");
		}
	
		/// <summary>El menú de un edificio propio y enfocado se arma con «Destroy it!», sus celdas de producción (las que puede producir o
		/// el encargo), el panel de cantidades y el punto de reunión que le tocan y, en el editor, «Keep»; se dibuja; y sus celdas encargan,
		/// mandan la cantidad, empiezan el punto de reunión o mandan el comando 5; todo igual al exe.</summary>
		[Fact]
		public void ElMenuDeEdificioEsComoElDelExe()
		{
			var raizJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "menu-edificio.json"))).RootElement;
			var c0 = raizJson.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt32()).ToArray();
			var visto = new Dictionary<string, int>();
			int k = 0;
			foreach (var c in raizJson.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = c0[0], Gris = c0[1], Blanco = c0[2], Verde = c0[3], GrisClaro = c0[4], Granate = 0x888, Rojo = 0x999, Texto = id => $"#{id}" };
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var llamadas = new List<string>();
				var r = c.GetProperty("resp");
				bool R(int off) => r.GetProperty(off.ToString()).GetInt32() != 0;
				var b = new Enfocada { EsUnidad = false, Id = c.GetProperty("id").GetInt32(), Tipo = c.GetProperty("tipo").GetInt32(), Dueno = (byte)c.GetProperty("dueno").GetInt32(),
					Encargo = (byte)c.GetProperty("encargo").GetInt32(), Cantidad = (byte)c.GetProperty("cantidad").GetInt32(), Produce = R(0x7c),
					ConCantidad = R(0x80), ConReunion = R(0x84), ConPuntoReunion = R(0x1a4), Banderas30Fija = c.GetProperty("b30").GetUInt32(),
					Banderas32 = (byte)(c.GetProperty("b30").GetUInt32() >> 16), Desde = c.GetProperty("desde").GetInt32(),
					Puede = c.GetProperty("puede").EnumerateArray().Select(v => v.GetInt32()).ToArray(), Llamadas = llamadas };
				b.Variables[9] = c.GetProperty("variables").GetProperty("9").GetInt32();
				b.Variables[10] = c.GetProperty("variables").GetProperty("10").GetInt32();
				var opciones = c.GetProperty("opciones").GetInt32();
				bool red = false; int grupo = 0;
				var menu = new MenuDelRecuadro(ui, new Panel(ui, 1, 0, 0, 640, 456, 0x50, 10, 11, 12, 6))
				{
					JugadorLocal = 2, Editor = (opciones & 8) != 0, Opcion2 = (opciones & 2) != 0, DestruirPorRed = id => llamadas.Add($"destruir {id}"),
					OrdenCantidad = q => llamadas.Add($"cantidad {q.Texto}"), RedCaida = () => red, GrupoEnEdificio = _ => grupo != 0 ? grupo : null,
					RangoProduccion = _ => (c.GetProperty("desde").GetInt32(), c.GetProperty("hasta").GetInt32()),
				};
				ISeleccionable enf = c.GetProperty("enfocada").GetInt32() != 0 ? b : null;
				menu.Enfocada = () => enf;
				ui.Raton.X = (short)c.GetProperty("raton")[0].GetInt32();
				ui.Raton.Y = (short)c.GetProperty("raton")[1].GetInt32();
				menu.MenuEdificio(b);
				var lugar = $"caso {k}";
				Assert.True(c.TryGetProperty("menu", out var m) == (menu.Actual != null), $"{lugar}: menú");
				if (menu.Actual == null) { visto["sin menú"] = visto.GetValueOrDefault("sin menú") + 1; k++; continue; }
				var clases = new Dictionary<Type, string> { [typeof(SprButton)] = "Cerrar", [typeof(ToggleButton)] = "Toggle", [typeof(CeldaProduccion)] = "Produccion",
					[typeof(QtyPanel)] = "QtyPanel", [typeof(QtyButton)] = "QtyButton" };
				string Arbol(IEnumerable<Win> hs) => string.Join(" | ", hs.Select(h => $"{clases[h.GetType()]} {h.Estado} {h.X0},{h.Y0},{h.X1},{h.Y1} {(h as Button)?.Texto ?? 0} {(h as Button)?.Sprite ?? 0} {h.Ayuda} [{(h is Panel q ? Arbol(q.Hijos.Valores()) : "")}]"));
				string ArbolExe(JsonElement hs) => string.Join(" | ", hs.EnumerateArray().Select(h => $"{h.GetProperty("clase").GetString()} {h.GetProperty("estado").GetInt32()} {string.Join(",", h.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()))} {(h.GetProperty("clase").GetString() == "QtyPanel" ? 0 : h.GetProperty("texto").GetInt32())} {(h.GetProperty("clase").GetString() == "QtyPanel" ? 0 : h.GetProperty("sprite").GetInt32())} {h.GetProperty("ayuda").GetInt32()} [{ArbolExe(h.GetProperty("hijos"))}]"));
				Assert.Equal(ArbolExe(m.GetProperty("hijos")), Arbol(menu.Actual.Hijos.Valores()));
				traza.Clear();
				var p = new Grabador();
				menu.Actual.Dibujar(p);
				var esperado = c.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"{lugar}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(c.GetProperty("traza").EnumerateArray().Select(t => $"{t[0].GetInt32()}:{t[1].GetInt32()}"), traza);
				foreach (var h in menu.Actual.Hijos.Valores()) visto[clases[h.GetType()]] = visto.GetValueOrDefault(clases[h.GetType()]) + 1;
				if (c.TryGetProperty("pulsa", out var pu))
				{
					var h = (Win)menu.Actual.Hijos.Valores().ElementAt(pu.GetProperty("hijo").GetInt32());
					if (pu.GetProperty("qty").ValueKind != JsonValueKind.Null)
						h = ((Panel)h).Hijos.Valores().ElementAt(pu.GetProperty("qty").GetInt32());
					if (pu.GetProperty("forzado").GetInt32() != 0) h.Estado |= 0x20;
					red = pu.GetProperty("red").GetInt32() != 0;
					grupo = pu.GetProperty("grupo").GetInt32();
					llamadas.Clear();
					h.Accion();
					Assert.Equal(pu.GetProperty("llamadas").EnumerateArray().Select(l => $"{l[0].GetString()} {l[1].GetInt32()}"), llamadas);
					Assert.True(pu.GetProperty("b30").GetUInt32() == b.B30 && (pu.GetProperty("menu").GetInt32() != 0) == (menu.Actual != null)
						&& (pu.GetProperty("reunion").GetInt32() != 0) == menu.PoniendoReunion && ((pu.GetProperty("opciones").GetInt32() & 2) != 0) == menu.Opcion2,
						$"{lugar}: pulsar {clases[h.GetType()]}");
					foreach (var l in llamadas) visto[l.Split(' ')[0]] = visto.GetValueOrDefault(l.Split(' ')[0]) + 1;
					if (menu.PoniendoReunion) visto["reunion"] = visto.GetValueOrDefault("reunion") + 1;
				}

				k++;
			}

			Assert.True(new[] { "Produccion", "QtyPanel", "encargar", "cantidad", "destruir", "reunion", "sin menú" }.All(v => visto.GetValueOrDefault(v) > 3), $"sin ejercer: {string.Join(",", visto)}");
		}
	
		/// <summary>El menú de investigación del HQ (los temas que puede investigar o el encargo; en el editor los que no tiene, que lo dan
		/// por investigado) y el de la casa (sus civiles) se arman, se dibujan y sus celdas actúan como en el exe.</summary>
		[Fact]
		public void LosMenusDelHqYDeLaCasaSonComoLosDelExe()
		{
			var raizJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "menu-hq.json"))).RootElement;
			var c0 = raizJson.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt32()).ToArray();
			var visto = new Dictionary<string, int>();
			int k = 0;
			foreach (var c in raizJson.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = c0[0], Gris = c0[1], Blanco = c0[2], Verde = c0[3], GrisClaro = c0[4], Granate = 0x888, Rojo = 0x999, Texto = id => $"#{id}" };
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var llamadas = new List<string>();
				var tipo = c.GetProperty("tipo").GetInt32();
				var b = new Enfocada { EsUnidad = false, Id = c.GetProperty("id").GetInt32(), Tipo = tipo, Dueno = (byte)c.GetProperty("dueno").GetInt32(),
					Encargo = (byte)c.GetProperty("encargo").GetInt32(), Cantidad = (byte)c.GetProperty("civiles").GetInt32(),
					Banderas30Fija = c.GetProperty("b30").GetUInt32(), Banderas32 = (byte)(c.GetProperty("b30").GetUInt32() >> 16), Llamadas = llamadas };
				var puede = c.GetProperty("puede").EnumerateArray().Select(v => v.GetInt32() != 0).ToArray();
				var tiene = c.GetProperty("tiene").EnumerateArray().Select(v => v.GetInt32()).ToHashSet();
				var opciones = c.GetProperty("opciones").GetInt32();
				var menu = new MenuDelRecuadro(ui, new Panel(ui, 1, 0, 0, 640, 456, 0x50, 10, 11, 12, 6))
				{
					JugadorLocal = 2, Editor = (opciones & 8) != 0, Opcion2 = (opciones & 2) != 0, DestruirPorRed = id => llamadas.Add($"destruir {id}"),
					PuedeInvestigar = (_, i) => puede[i], Investigado = (d, i) => d == b.Dueno && tiene.Contains(i),
					MarcarInvestigado = (d, i) => llamadas.Add($"investigado {d} {i}"),
				};
				ISeleccionable enf = c.GetProperty("enfocada").GetInt32() != 0 ? b : null;
				menu.Enfocada = () => enf;
				ui.Raton.X = (short)c.GetProperty("raton")[0].GetInt32();
				ui.Raton.Y = (short)c.GetProperty("raton")[1].GetInt32();
				if (tipo == 10) menu.MenuInvestigacion(b); else menu.MenuCasa(b);
				var lugar = $"caso {k}";
				Assert.True(c.TryGetProperty("menu", out var m) == (menu.Actual != null), $"{lugar}: menú");
				if (menu.Actual == null) { visto["sin menú"] = visto.GetValueOrDefault("sin menú") + 1; k++; continue; }
				var clases = new Dictionary<Type, string> { [typeof(SprButton)] = "Cerrar", [typeof(ToggleButton)] = "Toggle", [typeof(CeldaProduccion)] = "Produccion", [typeof(CeldaCasa)] = "Casa" };
				if (c.GetProperty("otra").ValueKind == JsonValueKind.String)   // el escenario: la enfocada cambia (una unidad u otra casa, sin civiles)
					enf = new Enfocada { EsUnidad = c.GetProperty("otra").GetString() == "unidad", Tipo = c.GetProperty("otra_tipo").GetInt32(), Llamadas = llamadas,
						Cantidad = (byte)c.GetProperty("otra_civiles").GetInt32(), Banderas30Fija = c.GetProperty("otra_b30").GetUInt32() };
				Assert.Equal(m.GetProperty("hijos").EnumerateArray().Select(h => $"{h.GetProperty("clase").GetString()} {h.GetProperty("estado").GetInt32()} {string.Join(",", h.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()))} {h.GetProperty("texto").GetInt32()} {h.GetProperty("sprite").GetInt32()} {h.GetProperty("ayuda").GetInt32()}"),
					menu.Actual.Hijos.Valores().Select(h => $"{clases[h.GetType()]} {h.Estado} {h.X0},{h.Y0},{h.X1},{h.Y1} {(h as Button)?.Texto ?? 0} {(h as Button)?.Sprite ?? 0} {h.Ayuda}"));
				traza.Clear();
				var p = new Grabador();
				menu.Actual.Dibujar(p);
				var esperado = c.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"{lugar}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(c.GetProperty("traza").EnumerateArray().Select(t => $"{t[0].GetInt32()}:{t[1].GetInt32()}"), traza);
				visto[tipo == 10 ? (menu.Editor ? "hq editor" : "hq") : "casa"] = visto.GetValueOrDefault(tipo == 10 ? (menu.Editor ? "hq editor" : "hq") : "casa") + 1;
				if (p.Ops.Any(o => o.StartsWith("s 437 "))) visto["civiles"] = visto.GetValueOrDefault("civiles") + 1;
				if (c.TryGetProperty("pulsa", out var pu))
				{
					var h = menu.Actual.Hijos.Valores().ElementAt(pu.GetProperty("hijo").GetInt32());
					llamadas.Clear();
					h.Accion();
					Assert.Equal(pu.GetProperty("llamadas").EnumerateArray().Select(l => l[0].GetString() == "investigado" ? $"investigado {l[1].GetInt32()} {l[2].GetInt32()}" : $"{l[0].GetString()} {l[1].GetInt32()}"), llamadas);
					Assert.True((pu.GetProperty("menu").GetInt32() != 0) == (menu.Actual != null) && ((pu.GetProperty("opciones").GetInt32() & 4) != 0) == menu.Opcion4
						&& ((pu.GetProperty("opciones").GetInt32() & 2) != 0) == menu.Opcion2, $"{lugar}: pulsar");
					foreach (var l in llamadas) visto[l.Split(' ')[0]] = visto.GetValueOrDefault(l.Split(' ')[0]) + 1;
				}

				k++;
			}

			Assert.True(new[] { "hq", "hq editor", "casa", "civiles", "encargar", "investigado", "recuadro", "sin menú" }.All(v => visto.GetValueOrDefault(v) > 5), $"sin ejercer: {string.Join(",", visto)}");
		}
	
		/// <summary>El menú de un transporte propio (su información y una celda por pasajero con su ícono, su barra y sus marcas mientras
		/// siga adentro; sin pasajeros, nada) y el de los edificios 11 y 12 en el editor (solo «Destroy it!») se arman y se dibujan como en el
		/// exe.</summary>
		[Fact]
		public void ElMenuDelTransporteEsComoElDelExe()
		{
			var raizJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "menu-transporte.json"))).RootElement;
			var c0 = raizJson.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt32()).ToArray();
			var visto = new Dictionary<string, int>();
			int k = 0;
			foreach (var c in raizJson.GetProperty("casos").EnumerateArray())
			{
				var ui = new Interfaz { Negro = c0[0], Gris = c0[1], Blanco = c0[2], Verde = c0[3], GrisClaro = c0[4], Granate = 0x888, Rojo = 0x999, Texto = id => $"#{id}" };
				var traza = new List<string>();
				ui.Traza = (id, s) => traza.Add($"{id}:{s}");
				var llamadas = new List<string>();
				var clase = c.GetProperty("clase").GetString();
				var t = new Enfocada { EsUnidad = clase == "transporte", Tipo = c.GetProperty("tipo").GetInt32(), Dueno = (byte)c.GetProperty("dueno").GetInt32(),
					Rango = (byte)c.GetProperty("rango").GetInt32(), NombreUnidad = c.GetProperty("nombre").GetString(), Llamadas = llamadas };
				if (c.TryGetProperty("lineas", out var li))
					foreach (var l in li.EnumerateObject())
						if (l.Value.ValueKind == JsonValueKind.String) t.Lineas[Convert.ToInt32(l.Name)] = l.Value.GetString();
				var fuera = new HashSet<ISeleccionable>();
				foreach (var pj in c.GetProperty("pasajeros").EnumerateArray())
				{
					var u = new Enfocada { EsUnidad = true, Tipo = pj.GetProperty("tipo").GetInt32(), Banderas30Fija = pj.GetProperty("b30").GetUInt32(), Llamadas = llamadas };
					u.Variables[10] = pj.GetProperty("v10").GetInt32();
					u.Variables[9] = pj.GetProperty("v9").GetInt32();
					t.Lleva.Add(u);
					if (pj.GetProperty("adentro").GetInt32() == 0) fuera.Add(u);
				}

				var opciones = c.GetProperty("opciones").GetInt32();
				var menu = new MenuDelRecuadro(ui, new Panel(ui, 1, 0, 0, 640, 456, 0x50, 10, 11, 12, 6))
				{
					JugadorLocal = 2, Editor = (opciones & 8) != 0, Opcion2 = (opciones & 2) != 0, Opcion4 = (opciones & 4) != 0, Adentro = u => !fuera.Contains(u),
				};
				ISeleccionable enf = c.GetProperty("enfocada").GetInt32() != 0 ? t : null;
				menu.Enfocada = () => enf;
				ui.Raton.X = (short)c.GetProperty("raton")[0].GetInt32();
				ui.Raton.Y = (short)c.GetProperty("raton")[1].GetInt32();
				if (clase == "transporte") menu.MenuTransporte(t); else menu.MenuSoloDestruir(t);
				var lugar = $"caso {k}";
				if ((opciones & 4) != 0 && (c.GetProperty("despues").GetInt32() & 4) == 0) visto["cierra"] = visto.GetValueOrDefault("cierra") + 1;
				Assert.True(((c.GetProperty("despues").GetInt32() & 4) != 0) == menu.Opcion4 && ((c.GetProperty("despues").GetInt32() & 2) != 0) == menu.Opcion2, $"{lugar}: DAT_004d6678");
				Assert.True(c.TryGetProperty("menu", out var m) == (menu.Actual != null), $"{lugar}: menú");
				if (menu.Actual == null) { visto["sin menú"] = visto.GetValueOrDefault("sin menú") + 1; k++; continue; }
				var clases = new Dictionary<Type, string> { [typeof(SprButton)] = "Cerrar", [typeof(ToggleButton)] = "Toggle", [typeof(CeldaInfo)] = "Info", [typeof(CeldaPasajero)] = "Pasajero" };
				Assert.Equal(m.GetProperty("hijos").EnumerateArray().Select(h => $"{h.GetProperty("clase").GetString()} {h.GetProperty("estado").GetInt32()} {string.Join(",", h.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()))} {h.GetProperty("ayuda").GetInt32()}"),
					menu.Actual.Hijos.Valores().Select(h => $"{clases[h.GetType()]} {h.Estado} {h.X0},{h.Y0},{h.X1},{h.Y1} {h.Ayuda}"));
				traza.Clear();
				var p = new Grabador();
				menu.Actual.Dibujar(p);
				var esperado = c.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(esperado.SequenceEqual(p.Ops), $"{lugar}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
				Assert.Equal(c.GetProperty("traza").EnumerateArray().Select(x => $"{x[0].GetInt32()}:{x[1].GetInt32()}"), traza);
				visto[clase] = visto.GetValueOrDefault(clase) + 1;
				if (p.Ops.Count(o => o.EndsWith(" 1092")) > 0) visto["barra"] = visto.GetValueOrDefault("barra") + 1;
				if (fuera.Count > 0) visto["fuera"] = visto.GetValueOrDefault("fuera") + 1;
				k++;
			}

			Assert.True(new[] { "transporte", "solo", "barra", "fuera", "sin menú", "cierra" }.All(v => visto.GetValueOrDefault(v) > 5), $"sin ejercer: {string.Join(",", visto)}");
		}
	}
}
