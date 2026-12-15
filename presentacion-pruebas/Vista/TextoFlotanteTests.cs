using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Tests.Widgets;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// Texto flotante de los puntos contra el exe: datos/texto-flotante.json lo genera `herramientas/seleccion-exe.py texto-flotante …
	// --casos 120 --semilla 1` (FUN_00462a22 y cuadros de FUN_00462c63 con la cámara, los bordes de la vista y el pulso al azar, y las
	// fuentes reales de arsfonts.pcx en los dos lados).
	public class TextoFlotanteTests
	{
		sealed record Globales(int mundo_ancho, int mundo_alto, int media_x, int media_y, int izq, int der, int arriba, int abajo, int centro_x,
			int pantalla_centro, int pantalla_abajo, int vista_alto);
		sealed record Estado(int[] p, int[] rect, string cadena, int puntos, int vida, int[] medida, int[] mundo, int estado);
		sealed record Cuadro(int pulso, JsonElement[][] dibujo, int[] p, int[] rect, string cadena, int puntos, int vida, int[] medida, int[] mundo, int estado);
		sealed record Caso(int[] pantalla, int perspectiva, Globales globales, int[] limites, int puntos, int @base, int nivel, int vida, int[] mundo,
			int[] padre, Estado inicial, Cuadro[] cuadros);
		sealed record Colores(int negro, int gris, int blanco, int verde, int rojo, int azul, int[] dificultad);
		sealed record Datos(Colores colores, Caso[] casos);

		sealed class Vista : IVistaFlotante
		{
			public Perspectiva P; public bool Persp; public CamaraVista C;
			public short Izq { get; init; }
			public short Arriba { get; init; }
			public short Der { get; init; }
			public short Abajo { get; init; }
			public int MundoAncho { get; init; }
			public int MundoAlto { get; init; }
			public bool Pulso { get; set; }
			public (short X, short Y) Proyectar(short x, short y)
			{
				var (px, py, _) = Perspectiva.Proyectar(P, Persp, x, y, C);
				return ((short)px, (short)py);
			}
		}

		sealed class Grabador : IPintor
		{
			public readonly List<string> Ops = new();
			public void Horizontal(int x0, int y, int x1, uint c) => Ops.Add("h");
			public void Vertical(int x, int y0, int y1, uint c) => Ops.Add("v");
			public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add("r");
			public void Restaurar(int x0, int y0, int x1, int y1) => Ops.Add("f");
			public void Texto(int x, int y, string t, byte f, uint c, byte m) => Ops.Add("t");
			public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add("b");
			public void Sprite(int i, int x, int y, byte m) => Ops.Add("s");
			public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add("c");
			public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add("a");
			public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) => Ops.Add("m");
			public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add("raton");
			public void TextoFormato(int x, int y, int ancho, int alto, string t, byte f, uint c, byte a) => Ops.Add($"x {x} {y} {ancho} {alto} {t} {f} {c} {a}");
		}

		static string Estado_(TextoFlotante t) =>
			$"p {t.PX},{t.PY} rect {t.X0},{t.Y0},{t.X1},{t.Y1} «{System.Text.Encoding.Latin1.GetString(t.Cadena)}» puntos {t.Puntos} vida {t.Vida} medida {t.AnchoTexto},{t.AltoTexto} mundo {t.MundoX},{t.MundoY} estado {t.Estado}";

		static string EstadoExe(int[] p, int[] rect, string cadena, int puntos, int vida, int[] medida, int[] mundo, int estado) =>
			$"p {p[0]},{p[1]} rect {string.Join(",", rect)} «{cadena}» puntos {puntos} vida {vida} medida {medida[0]},{medida[1]} mundo {mundo[0]},{mundo[1]} estado {estado}";

		/// <summary>Un evento de puntos deja sobre el mapa su texto («base ×factor» con el factor parpadeando, o los puntos de una vez) centrado
		/// en su punto proyectado; a la mitad de la vida pasa a los puntos (arcoíris desde 200), sube 2 px por tick envolviéndose al mundo,
		/// se dibuja solo si toca la vista y, acabada la vida, se marca para quitarse; texto, rectángulo, dibujo y vida iguales al exe.</summary>
		[ConRecursosFact]   // las fuentes de arsfonts.pcx
		public void ElTextoFlotanteDeLosPuntosEsComoElDelExe()
		{
			var d = JsonSerializer.Deserialize<Datos>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "texto-flotante.json")));
			var col = d.colores;
			var fuentes = Fuentes.Cargar(Recursos.ArsFonts());
			var preparadas = d.casos.Select(c => (c.pantalla[0], c.pantalla[1])).Distinct().ToDictionary(p => p, p => Perspectiva.Preparar(p.Item1, p.Item2));
			var visto = new Dictionary<string, int>();
			void Ver(string k) => visto[k] = visto.GetValueOrDefault(k) + 1;
			var k = 0;
			foreach (var c in d.casos)
			{
				var g = c.globales;
				var ui = new Interfaz
				{
					Fuentes = fuentes, Negro = (uint)col.negro, Gris = (uint)col.gris, Blanco = (uint)col.blanco, Verde = (uint)col.verde,
					Rojo = (uint)col.rojo, Azul = (uint)col.azul, ColoresDificultad = col.dificultad.Select(v => (uint)v).ToArray(),
				};
				var vista = new Vista
				{
					P = preparadas[(c.pantalla[0], c.pantalla[1])], Persp = c.perspectiva != 0,
					C = new CamaraVista(g.mundo_ancho, g.mundo_alto, g.media_x, g.media_y, g.izq, g.der, g.arriba, g.abajo, g.centro_x,
						g.pantalla_centro, g.pantalla_abajo, g.vista_alto),
					Izq = (short)c.limites[0], Arriba = (short)c.limites[1], Der = (short)c.limites[2], Abajo = (short)c.limites[3],
					MundoAncho = g.mundo_ancho, MundoAlto = g.mundo_alto,
				};
				var t = new TextoFlotante(ui, vista, c.puntos, c.@base, (byte)c.nivel, c.vida, (short)c.mundo[0], (short)c.mundo[1]);
				var i0 = c.inicial;
				Assert.Equal(EstadoExe(i0.p, i0.rect, i0.cadena, i0.puntos, i0.vida, i0.medida, i0.mundo, i0.estado), Estado_(t));
				Ver(i0.cadena.Contains("blink1") ? "factor" : "puntos de una vez");
				if (c.padre != null)
					t.Padre = new Win(ui, 0, (short)c.padre[0], (short)c.padre[1], 1, 1, 0, 0, 6, 0, 0, 0, 0, 0, 0);
				var f = 0;
				foreach (var q in c.cuadros)
				{
					vista.Pulso = q.pulso != 0;
					var p = new Grabador();
					var antes = t.Cadena;
					t.Dibujar(p);
					var lugar = $"caso {k}, cuadro {f}";
					var esperado = q.dibujo.Select(o => $"x {o[1].GetInt32()} {o[2].GetInt32()} {o[3].GetInt32()} {o[4].GetInt32()} {o[5].GetString()} {o[6].GetInt32()} {o[7].GetInt64()} {o[8].GetInt32()}");
					Assert.True(esperado.SequenceEqual(p.Ops), $"{lugar}:\n exe {string.Join(" | ", esperado)}\n rem {string.Join(" | ", p.Ops)}");
					Assert.True(EstadoExe(q.p, q.rect, q.cadena, q.puntos, q.vida, q.medida, q.mundo, q.estado) == Estado_(t),
						$"{lugar}:\n exe {EstadoExe(q.p, q.rect, q.cadena, q.puntos, q.vida, q.medida, q.mundo, q.estado)}\n rem {Estado_(t)}");
					Ver(p.Ops.Count > 0 ? "dibujado" : "fuera de la vista");
					if (!ReferenceEquals(antes, t.Cadena)) Ver(c.padre != null ? "puntos a la mitad con padre" : "puntos a la mitad");
					if (q.cadena.Contains("rainbow1")) Ver("arcoíris");
					if (q.mundo[1] > c.mundo[1]) Ver("envuelto");
					if (q.pulso == 0) Ver("sin pulso");
					f++;
				}

				Assert.True((t.Estado & 1) != 0, $"caso {k}: no llegó al final de su vida");
				k++;
			}

			Assert.True(new[] { "factor", "puntos de una vez", "dibujado", "fuera de la vista", "puntos a la mitad", "puntos a la mitad con padre",
					"arcoíris", "envuelto", "sin pulso" }.All(v => visto.GetValueOrDefault(v) > 3)
				&& d.casos.Count(c => c.perspectiva == 1) > 10 && d.casos.Count(c => c.puntos < 0) > 10, $"sin ejercer: {string.Join(", ", visto)}");
		}
	}
}
