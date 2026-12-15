using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Tests.Sala;
using OpenArsenal.Presentacion.Widgets;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Pantallas;

/// <summary>Banco «Custom Game → Solo Game (sala)»: cada sección es la prueba de una pieza de la pantalla contra el exe (casos volcados de diferencial/ y herramientas/*-exe.py, citados en la sección).</summary>
public static class SoloGameTests
{
	/// <summary>Dibujo del botón de color de la sala (FUN_0044cbd3 con FUN_0044bd34) contra el exe: Sala/datos/colordraw.json lo vuelca
	/// herramientas/sala-exe.py colordraw (80 botones con el monitor local poblado al azar).</summary>
	public class BotonColorTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "colordraw.json"))).RootElement;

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

		/// <summary>El jugador mira la fila de colores de la sala: el color del usuario elegido de su monitor (el de mayor prioridad, que queda
		/// marcado y los demás desmarcados) se ve resaltado; los demás, normales, con la marca encima los ocultos.</summary>
		[Fact]
		public void ElBotonDeColorSeDibujaComoEnElExe()
		{
			int resaltados = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz();
				var m = new Monitor(ui, (byte)c.GetProperty("local").GetInt32(), _ => 0);
				var us = new List<UsuarioSala>();
				foreach (var u in c.GetProperty("usuarios").EnumerateArray())
				{
					var a = u.EnumerateArray().Select(v => (byte)v.GetInt32()).ToArray();
					us.Add(m.Usuarios[a[0]] = new UsuarioSala { Banderas = a[1], Color = a[2], Prioridad = a[3] });
				}

				var b = new BotonColor(ui, (byte)c.GetProperty("color").GetInt32()) { MonitorLocal = () => m };
				if (c.GetProperty("oculto").GetInt32() != 0)
					b.Estado |= 0x10;
				var g = new Grabador();
				b.Dibujar(g);
				Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(v =>
					v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()))), g.Ops);
				resaltados += g.Ops.Count == 1 ? 1 : 0;
			}

			Assert.True(resaltados > 3, $"resaltados {resaltados}");
		}
	}

	/// <summary>Dibujo del botón de IA de la sala (FUN_0044ccfc) contra el exe: Sala/datos/iadraw.json lo vuelca herramientas/sala-exe.py
	/// iadraw (40 botones, estados 0x10/0x20 al azar, colores 1–7).</summary>
	public class BotonIaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "iadraw.json"))).RootElement;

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

		/// <summary>El anfitrión ve los botones de IA: hundidos o no, visibles con su número o tapados con la marca, como en el exe.</summary>
		[Fact]
		public void ElBotonDeIaSeDibujaComoEnElExe()
		{
			var estados = new HashSet<int>();
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6 };
				var b = new BotonIa(ui, (byte)c.GetProperty("n").GetInt32()) { Estado = (ushort)c.GetProperty("estado").GetInt32() };
				var g = new Grabador();
				b.Dibujar(g);
				Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(v =>
					v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()))), g.Ops);
				estados.Add(b.Estado & 0x30);
			}

			Assert.Equal(4, estados.Count);
		}
	}

	/// <summary>Botón de texto de la sala (FUN_0044cdd7 con el corte FUN_0041df01 y su dibujo FUN_0044ce68) contra el exe:
	/// Sala/datos/wrapbtn.json lo vuelca herramientas/sala-exe.py wrapbtn (60 botones con las fuentes de arsfonts.pcx).</summary>
	public class BotonTextoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "wrapbtn.json"))).RootElement;

		static byte[] Pcx()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
			{
				var p = Path.Combine(d.FullName, "recursos", "V2", "graficos", "fuentes", "arsfonts.pcx");
				if (File.Exists(p))
					return File.ReadAllBytes(p);
			}

			throw new FileNotFoundException("[BotonTextoTests] falta recursos/V2/graficos/fuentes/arsfonts.pcx: inicializa el submódulo recursos/");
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
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a} {f}");
			public void TextoMultilinea(int x, int y, int ancho, string t, byte f, uint c, byte a, bool cursor) => Ops.Add($"m {x} {y} {ancho} {t} {f} {c} {a} {cursor}");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"sr {i} {x} {y} {m}");
			public void SpriteEscalado(int banco, int cuadro, int x, int y, byte escala, byte modo) => Ops.Add($"e {banco} {cuadro} {x} {y} {escala} {modo}");
		}

		/// <summary>El anfitrión ve los botones de opciones de la sala: su texto partido en las mismas líneas que el exe según su ancho, alto y
		/// fuente, y dibujado centrado en el mismo lugar.</summary>
		[ConRecursosFact]
		public void ElBotonDeTextoEsComoEnElExe()
		{
			var fuentes = Fuentes.Cargar(Pcx());
			var partidos = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var a = c.GetProperty("args").EnumerateArray().Select(v => v.GetInt32()).ToArray();
				var texto = c.GetProperty("texto").GetString();
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6, Fuentes = fuentes,
					Texto = id => id == a[5] ? texto : "" };
				var b = new BotonTexto(ui, (ushort)a[0], (short)a[1], (short)a[2], (short)a[3], (short)a[4], null, (ushort)a[5], (ushort)a[6],
					(ushort)a[7], (byte)a[8], (ushort)a[9], a[10] != 0, 8);
				var g = new Grabador();
				b.Dibujar(g);
				Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(x =>
					x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetInt64().ToString()))), g.Ops);
				partidos += c.GetProperty("lineas").GetString().Contains('\r') ? 1 : 0;
			}

			Assert.True(partidos > 5, $"partidos en líneas: {partidos}");
		}
	}

	/// <summary>Comandante del monitor de la sala (FUN_0044b48d, FUN_0044b4a0, FUN_0044b476, FUN_0044b45f, FUN_0044bf57, FUN_0044bc5b) contra
	/// el exe: Sala/datos/comandante.json lo vuelca herramientas/sala-exe.py comandante (60 monitores, colores 1–7).</summary>
	public class ComandanteMonitorTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "comandante.json"))).RootElement;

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

		/// <summary>El jugador pasa de comandante con las flechas de su monitor: los topes, la vuelta de un extremo al otro, el comandante que
		/// se aplica a su campamento y el aviso a la red son los del exe, y su nombre se escribe arriba o abajo según su fila.</summary>
		[Fact]
		public void ElComandanteDelMonitorEsComoEnElExe()
		{
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6 };
				var llamadas = new List<string>();
				var m = new Monitor(ui, (byte)c.GetProperty("i").GetInt32(), _ => 0)
				{
					Comandante = () => (byte)c.GetProperty("comandante").GetInt32(), Presente = () => (byte)c.GetProperty("presente").GetInt32(),
					NombreJugador = () => c.GetProperty("nombre").GetString(),
					AplicarComandante = (j, k) => llamadas.Add($"aplicar {j} {k}"), AvisarRed = () => llamadas.Add("red"),
				};
				Assert.Equal((c.GetProperty("min").GetInt32() != 0, c.GetProperty("max").GetInt32() != 0), (m.EnMinimo(), m.EnMaximo()));
				m.Aumentar();
				m.Disminuir();
				Assert.Equal(c.GetProperty("llamadas").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(v =>
					v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()))), llamadas);
				var g = new Grabador();
				m.DibujarNombre(g);
				Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(v =>
					v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()))), g.Ops);
			}
		}
	}

	/// <summary>Minimapa de la sala (MiniMapObj, FUN_0044c475: dibujo FUN_0044c52b, cursor FUN_0044c4c7, acción FUN_0044c4e6) contra el exe:
	/// Sala/datos/minimapa.json lo vuelca herramientas/sala-exe.py minimapa (80 casos; colores de la sala 1–7 y rojo 13, textos «#id»).</summary>
	public class MiniMapaSalaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "minimapa.json"))).RootElement;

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

		/// <summary>En la sala, el minimapa muestra la vista previa del mapa con un marco, el nombre y la bandera de cada campamento presente en
		/// su lugar; sin mapa, al anfitrión que puede elegirlo le pide hacerlo. Solo ese anfitrión ve el cursor de elegir y al pulsar abre la
		/// elección de mapa; los demás no.</summary>
		[Fact]
		public void ElMinimapaSeVeYRespondeComoEnElExe()
		{
			int conMapa = 0, conVista = 0, eligen = 0, noEligen = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6, Rojo = 13, Texto = id => $"#{id}" };
				var d3428 = c.GetProperty("d3428").GetInt32();
				var j = c.GetProperty("jugadores").EnumerateArray().Select(x => x.EnumerateArray().ToArray()).ToArray();
				var elegidos = 0;
				var g = new Grabador();
				var m = new MiniMapaSala(ui)
				{
					HayMapa = () => (d3428 & 8) != 0, Anfitrion = () => c.GetProperty("anfitrion").GetInt32() != 0, Bloqueado = () => (d3428 & 4) != 0,
					B5e = () => c.GetProperty("b5e").GetInt32() != 0, HayVista = c.GetProperty("vista").GetInt32() != 0,
					AnchoVista = (short)c.GetProperty("ancho").GetInt32(), AltoVista = (short)c.GetProperty("alto").GetInt32(),
					Presente = i => j[i][0].GetInt32() != 0, Nombre_ = i => j[i][1].GetString(),
					Elegido = i => j[i][2].GetInt32() < 0 ? null : new UsuarioSala { Color = (byte)j[i][2].GetInt32() },
					Vista = g, ElegirMapa = () => elegidos++,
				};
				var pos = c.GetProperty("pos").EnumerateArray().Select(x => (byte)x.GetInt32()).ToArray();
				pos.CopyTo(m.Posiciones, 0);
				m.Dibujar(g);
				Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(x =>
					x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetInt64().ToString()))), g.Ops);
				m.CursorPorEstilo();
				m.Accion();
				var otros = c.GetProperty("otros").EnumerateArray().Select(o => o.EnumerateArray().ToArray()).ToArray();
				Assert.Equal(otros.First(o => o[0].GetString() == "cursor")[1].GetInt32(), (int)ui.Raton.Cursor);
				var abre = otros.Count(o => o[0].GetString() == "elegir-mapa");
				Assert.Equal(abre, elegidos);
				conMapa += (d3428 & 8) != 0 ? 1 : 0;
				conVista += g.Ops.Any(o => o.StartsWith("img")) ? 1 : 0;
				eligen += abre;
				noEligen += 1 - abre;
			}

			Assert.True(conMapa > 20 && conVista > 10 && eligen > 5 && noEligen > 20, $"mapa {conMapa}, vista {conVista}, eligen {eligen}, no {noEligen}");
		}
	}

	/// <summary>Retrato del monitor de la sala (FUN_0044b4e5, lo que corre sin red) contra el exe: Sala/datos/retrato.json lo vuelca
	/// herramientas/sala-exe.py retrato (150 monitores con 0 o 1 usuario; colores 1–11; textos «#id»).</summary>
	public class RetratoMonitorTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "retrato.json"))).RootElement;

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
			public void SpriteEscalado(int banco, int cuadro, int x, int y, byte escala, byte modo) => Ops.Add($"e {banco} {cuadro} {x} {y} {escala} {modo}");
		}

		/// <summary>Los jugadores ven los monitores de la sala: estática animada sin nadie; con un jugador local o de la CPU, su cara, marco,
		/// avisos, «tú», rango, nombre y nivel o versión, en los lugares y colores del exe.</summary>
		[Fact]
		public void ElRetratoSeDibujaComoEnElExe()
		{
			int conUsuario = 0, cpu = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6, Rojo = 10, Amarillo = 11, Texto = id => $"#{id}" };
				var gl = c.GetProperty("g");
				bool B(string k) => gl.GetProperty(k).GetInt32() != 0;
				var m = new Monitor(ui, (byte)c.GetProperty("i").GetInt32(), _ => c.GetProperty("sorteo").GetInt32())
				{
					Animar = () => B("animar"), B5d = () => B("b5d"), B5e = () => B("b5e"), Rangos = () => B("rangos"),
					IdLocal = () => gl.GetProperty("local").GetUInt32(), Color367c = 8,
				};
				if (c.GetProperty("usuario").ValueKind != JsonValueKind.Null)
				{
					var u = c.GetProperty("usuario");
					byte Y(string k) => (byte)u.GetProperty(k).GetInt32();
					m.Usuarios[0] = new UsuarioSala
					{
						Banderas = Y("banderas"), Color = Y("color"), Cara = Y("cara"), Marco = Y("marco"), Prioridad = Y("prioridad"), Nivel = Y("nivel"),
						Id = u.GetProperty("id").GetUInt32(), U24 = u.GetProperty("u24").GetUInt32(), U30 = u.GetProperty("u30").GetUInt32(),
						Nombre = u.GetProperty("nombre").GetString(), Version = u.GetProperty("version").GetString(),
					};
					conUsuario++;
					cpu += m.Usuarios[0].Id == 0 ? 1 : 0;
				}

				var g = new Grabador();
				m.Dibujar(g);
				Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(x =>
					x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetInt64().ToString()))), g.Ops);
			}

			Assert.True(conUsuario > 60 && cpu > 15, $"con usuario {conUsuario}, CPU {cpu}");
		}
	}

	/// <summary>Lo propio del dibujo de la sala (FUN_0044ceb0 sin FUN_0047c82b) contra el exe: Sala/datos/rackdraw.json lo vuelca
	/// herramientas/sala-exe.py rackdraw (20 salas; anfitrión, nombres y jugadores al azar).</summary>
	public class SalaDibujoTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "rackdraw.json"))).RootElement;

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

		/// <summary>Los jugadores ven la sala: el anfitrión ve su rótulo, y con los nombres activos cada monitor escribe el de su jugador (o la
		/// marca si no hay), como en el exe.</summary>
		[Fact]
		public void LaSalaSeDibujaComoEnElExe()
		{
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6, Texto = id => $"#{id}" };
				var v = new VideoRack(ui, c.GetProperty("anfitrion").GetInt32() != 0, false, 8, _ => 0) { ConNombres = () => c.GetProperty("nombres").GetInt32() != 0 };
				var js = c.GetProperty("jugadores").EnumerateArray().ToArray();
				for (var i = 0; i < 8; i++)
				{
					var j = js[i].EnumerateArray().ToArray();
					v.Monitores[i].Presente = () => (byte)j[0].GetInt32();
					v.Monitores[i].NombreJugador = () => j[1].GetString();
				}

				var g = new Grabador();
				v.DibujarPropio(g);
				Assert.Equal(c.GetProperty("dibujo").EnumerateArray().Select(o => string.Join(" ", o.EnumerateArray().Select(x =>
					x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetInt64().ToString()))), g.Ops);
			}
		}
	}

	/// <summary>Custom Game → Solo Game contra el exe: Sala/datos/solo-game.json lo vuelca herramientas/sala-exe.py solo-game (la sala real del exe como anfitrión,
	/// campamentos presentes al azar y operaciones al azar: altas FUN_0044d414, CPU quitada FUN_0044d65f, botones de IA, mapa elegido FUN_0044bf8d con FUN_0044cf18).</summary>
	public class SoloGameSalaTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "solo-game.json"))).RootElement;

		static UsuarioSala Jugador(JsonElement p)
		{
			var d = p.GetProperty("datos").EnumerateArray().Select(v => (byte)v.GetInt32()).ToArray();
			return new UsuarioSala
			{
				Id = (uint)p.GetProperty("id").GetInt32(), Nombre = p.GetProperty("nombre").GetString(), Color = d[0], Cara = d[1], Marco = d[2], BaseNombres = d[3],
				Altruismo = d[4], Cautela = d[5], Lealtad = d[6], Prioridad = d[7], Nivel = d[8], Umbral = d[9],
			};
		}

		static string Foto(SoloGame s)
		{
			var js = s.Jugadores;
			var ia = s.Rack.Hijos.Valores().OfType<Panel>().First(p => p.Id == 0x9d).Hijos.Valores().Select(b => b.Estado & 0x30);
			var start = s.Rack.Palanca.Hijos.Valores().First(w => w.Id == 0x26);
			return JsonSerializer.Serialize(new
			{
				jugadores = js.Select(u => new[] { (int)u.Id, u.Banderas, u.Monitor, u.Color }),
				monitores = s.Rack.Monitores.Select(m => new object[]
				{
					m.Usuarios.Select(u => u == null ? -1 : js.IndexOf(u)), m.Estado & 0x10, m.Hijos.Valores().Count(h => (h.Estado & 1) == 0),
				}),
				libres = s.ColorLibre.Select(b => b ? 1 : 0), local = s.MonitorLocal, ia, start = start.Estado & 0x10,
			});
		}

		/// <summary>El jugador entra a Solo Game, pone y quita CPUs con los botones de IA y elige el mapa: cada jugador queda en el monitor, con el color y las
		/// marcas que pone el exe, los colores ocupados, los botones de IA y el START visibles cuando el exe los muestra.</summary>
		[Fact]
		public void LaPantallaDeSoloGameSigueAlExe()
		{
			var ops = 0;
			var start = 0;
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz();
				var rack = new VideoRack(ui, true, false, 8, _ => 0);
				var pres = c.GetProperty("presentes").EnumerateArray().Select(v => v.GetInt32() != 0).ToArray();
				UsuarioSala cpu = null;
				var s = new SoloGame(rack) { Presente = i => pres[i], CpuDelCampamento = _ => cpu };
				foreach (var p in c.GetProperty("pasos").EnumerateArray())
				{
					switch (p.GetProperty("op").GetString())
					{
						case "alta":
							s.AltaPorComando(Jugador(p), p.GetProperty("monitor").GetInt32());
							break;
						case "ia":
							var n = p.GetProperty("n").GetInt32();
							var b = rack.Hijos.Valores().OfType<Panel>().First(x => x.Id == 0x9d).Hijos.Valores().OfType<BotonIa>().First(x => x.Texto == n);
							b.Estado ^= 0x20;
							cpu = Jugador(p);
							s.PulsarIa(n);
							break;
						case "quitar":
							s.QuitarCpu(p.GetProperty("n").GetInt32());
							break;
						case "mapa":
							s.MapaElegido();
							break;
					}

					var esperado = p.GetProperty("foto").GetRawText();
					Assert.Equal(JsonSerializer.Serialize(JsonDocument.Parse(esperado).RootElement), Foto(s));
					ops++;
					start += p.GetProperty("foto").GetProperty("start").GetInt32() == 0 ? 1 : 0;
				}
			}

			Assert.True(ops > 500 && start > 10, $"operaciones {ops}, con START visible {start}");
		}
	}

	/// <summary>La sala (FUN_0044c848) contra el exe: Sala/datos/videorack.json lo vuelca herramientas/sala-exe.py videorack para anfitrión y
	/// rangos sí/no (FUN_00471bd9 devuelve 10, 11…; colores globales 1–8).</summary>
	public class VideoRackTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "videorack.json"))).RootElement;

		// las clases propias de la sala (ColorBtn, IaBtn, WrapBtn, LeverBtn, LeverPanel, el minimapa 0x1e) se modelan con su clase base
		static readonly Dictionary<long, System.Type> Clases = new()
		{
			[0x4ad01c] = typeof(VideoRack), [0x4acb14] = typeof(Monitor), [0x4b3ff4] = typeof(SprWin), [0x4aa7d4] = typeof(Panel),
			[0x4ad514] = typeof(LeverPanel), [0x4ad178] = typeof(BotonColor), [0x4ad2ac] = typeof(BotonIa), [0x4ad3e0] = typeof(BotonTexto),
			[0x4ad66c] = typeof(LeverBtn), [0x4acee8] = typeof(MiniMapaSala),
		};

		static void Igual(JsonElement n, Win w, string donde)
		{
			var d = n.GetProperty("w").EnumerateArray().Select(v => v.GetInt64()).ToArray();
			Assert.True(Clases[d[0]] == w.GetType(), $"{donde}: {w.GetType().Name} en vez de 0x{d[0]:x}");
			Assert.Equal(d[1..9], new long[] { w.Id, w.X0, w.Y0, w.X1, w.Y1, w.Estado, w.Estilo, w.Ayuda });
			Assert.Equal(d[11..17], new long[] { w.ColorFondo, w.ColorBordeAlt, w.ColorBorde, w.ColorFondoAlt, w.ColorTexto, w.ColorTextoAlt });
			if (w is Button b)
				Assert.Equal(d[9..11], new long[] { b.Texto, b.Sprite });
			if (w is SprWin s)
				Assert.Equal(d[9], s.Sprite);
			if (n.TryGetProperty("monitor", out var m))
				Assert.Equal(m.EnumerateArray().Select(v => v.GetInt32()), new int[] { ((Monitor)w).Jugador, ((Monitor)w).Sorteo });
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

		/// <summary>El jugador entra a la sala como anfitrión o como invitado, con o sin rangos: los ocho monitores, los botones de color, los
		/// de IA y de opciones (solo el anfitrión) y las palancas quedan donde y como los pone el exe; cada monitor pide un sorteo de 4.</summary>
		[Fact]
		public void LaSalaSeArmaComoEnElExe()
		{
			foreach (var c in Datos.EnumerateArray())
			{
				var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, RojoClaro = 5, RojoOscuro = 6 };
				var topes = new List<int>();
				var v = new VideoRack(ui, c.GetProperty("anfitrion").GetInt32() != 0, c.GetProperty("rangos").GetInt32() != 0, 8,
					t => { topes.Add(t); return 9 + topes.Count; });
				Assert.Equal(c.GetProperty("sorteos").EnumerateArray().Select(x => x.GetInt32()), topes);
				Igual(c.GetProperty("arbol"), v, $"anfitrión {c.GetProperty("anfitrion")} rangos {c.GetProperty("rangos")}");
			}
		}
	}
}
