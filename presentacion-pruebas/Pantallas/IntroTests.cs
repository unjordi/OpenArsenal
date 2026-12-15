using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sala;

/// <summary>Banco pantalla/intro. Piezas de la intro y del arranque (IntroSprite FUN_00408fe2, FadeJpeg FUN_00409129, InitBar FUN_004010b0,
/// FUN_0040113d, FUN_0040119d) contra el exe: Sala/datos/intro.json lo vuelca herramientas/sala-exe.py intro (90 piezas, cuadros con el pulso y el animar al azar).</summary>
public class IntroTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "intro.json"))).RootElement;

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
		public void SpritePaquete(int banco, int i, int x, int y, byte m) => Ops.Add($"p {banco} {i} {x} {y} {m}");
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) => Ops.Add($"c {x} {y} {t} {c} {m} {f} {k}");
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) => Ops.Add($"a {x} {y} {t} {c} {a} {f}");
		public void TextoMultilinea(int x, int y, int ancho, string t, byte f, uint c, byte a, bool cursor) => Ops.Add($"m {x} {y} {ancho} {t} {f} {c} {a} {cursor}");
		public void SpriteRaton(int i, int x, int y, byte m) => Ops.Add($"sr {i} {x} {y} {m}");
		public void SpriteZoom(int banco, int i, int x, int y, int e) => Ops.Add($"z {i} {x} {y} {e}");   // el arnés anota el cuadro sin banco
		public void Imagen(object img, int x, int y, int an, int al, int n) => Ops.Add(n < 0x100 ? $"fundido IMG {x} {y} {an} {al} {n}" : $"img IMG {x} {y} {an} {al}");
	}

	static string Op(JsonElement o, string imagen) => string.Join(" ", o.EnumerateArray().Select((x, i) =>
		x.ValueKind == JsonValueKind.String ? x.GetString() : imagen != null && i == 1 && (o[0].GetString() is "img" or "fundido") ? "IMG" : x.GetInt64().ToString()));

	/// <summary>La intro del juego: el sprite que se encoge (oculto al ratón y a Restaurar, +0x12 &amp; 0x10, como lo construye el exe) y la
	/// imagen que aparece fundiéndose se dibujan, esperan y se marcan para quitarse como en el exe; la línea de avance del arranque pinta su barra y su texto con los puntos y, al cerrarse, deja el texto del
	/// paso en verde o rojo.</summary>
	[Fact]
	public void LaIntroYLaBarraDeArranqueSonComoEnElExe()
	{
		var vistas = new Dictionary<string, int> { ["p"] = 0, ["z"] = 0, ["img"] = 0, ["fundido"] = 0, ["quitar"] = 0, ["cierre"] = 0 };
		foreach (var c in Datos.EnumerateArray())
		{
			var pa = c.GetProperty("pantalla").EnumerateArray().Select(x => (short)x.GetInt32()).ToArray();
			var ui = new Interfaz { Negro = 1, Gris = 2, Blanco = 3, Verde = 4, Rojo = 7, AnchoPantalla = pa[0], AltoPantalla = pa[1] };
			var g = new Grabador();
			var pulso = false;
			var clase = c.GetProperty("clase").GetString();
			IntroSprite s = null;
			FadeJpeg f = null;
			InitBar b = null;
			var carga = new Carga(ui);
			if (clase == "intro")
			{
				var v = c.GetProperty("valores").EnumerateArray().Select(x => x.GetInt32()).ToArray();
				s = new IntroSprite(ui, (ushort)v[0], v[1], v[2], v[3]) { Pulso = () => pulso };
			}
			else if (clase == "fade")
			{
				var v = c.GetProperty("valores").EnumerateArray().Select(x => x.GetInt64()).ToArray();
				f = new FadeJpeg(ui, null, (short)v[1], (short)v[2], (int)v[4], (int)v[5]) { Pulso = () => pulso, Nivel = (int)v[3] };
				f.Estado = 0;   // el arnés siembra los campos sobre un Win sin la marca 0x10 del constructor
			}
			else
			{
				carga.Puntos = "....";
				b = new InitBar(carga, (short)c.GetProperty("x").GetInt32(), (short)c.GetProperty("y").GetInt32(), c.GetProperty("texto").GetString());
			}

			foreach (var q in c.GetProperty("pasos").EnumerateArray())
			{
				pulso = q.GetProperty("pulso").GetInt32() != 0;
				ui.Animar = q.GetProperty("animar").GetInt32() != 0;
				g.Ops.Clear();
				if (s != null) s.Dibujar(g);
				else if (f != null) f.Dibujar(g);
				else b.Dibujar(g);
				var esperado = q.GetProperty("dibujo").EnumerateArray().Select(o => Op(o, "IMG")).ToList();
				Assert.Equal(esperado, g.Ops);
				foreach (var o in g.Ops)
					vistas[o.Split(' ')[0] is "p" or "z" or "img" or "fundido" ? o.Split(' ')[0] : "p"] += o.StartsWith("p ") || o.StartsWith("z ") || o.StartsWith("img") || o.StartsWith("fundido") ? 1 : 0;
				var k = q.GetProperty("campos").EnumerateArray().Select(x => x.GetInt32()).ToArray();
				if (s != null) Assert.Equal(k, new[] { s.Escala, s.Espera, s.Vida, (int)s.Estado });
				if (f != null) Assert.Equal(k, new[] { f.Nivel, f.Espera, f.Vida, (int)f.Estado });
				if ((s?.Estado ?? f?.Estado ?? 0) == 1) vistas["quitar"]++;
			}

			if (b != null)
			{
				var ci = c.GetProperty("cierre");
				var t = b.Cerrar(ci.GetProperty("ok").GetInt32() != 0);
				var e = ci.GetProperty("textos")[0];
				Assert.Equal(Op(e, null), $"{t.X} {t.Y} {t.Cadena} {t.Color} {t.Alineacion} {t.Fuente} {t.Capa}");
				Assert.Equal(0, b.Banderas & 1);   // salió de su capa
				vistas["cierre"]++;
			}
		}

		Assert.All(vistas, kv => Assert.True(kv.Value > 0, $"sin casos de {kv.Key}"));
	}
}
