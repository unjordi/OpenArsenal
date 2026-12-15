using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using OpenArsenal.Presentacion.Sonido;
using OpenArsenal.Presentacion.Sala;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Sala;

/// <summary>La intro contra el exe: Sala/datos/intro-armado.json lo vuelca herramientas/widgets-exe.py intro (FUN_00408885 con pantalla, tamaño
/// de los JPG, perfil, pulso y animación al azar; 400 cuadros de DibujarHijos de la raíz y del manejador FUN_00408820, a veces con una
/// tecla; y el texto de la carga FUN_004092b3).</summary>
public class IntroArmadoTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Sala", "datos", "intro-armado.json"))).RootElement;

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
		public void SpritePaquete(int banco, int cuadro, int x, int y, byte modo) => Ops.Add($"p {banco} {cuadro} {x} {y} {modo}");
		public void SpriteZoom(int banco, int cuadro, int x, int y, int zoom) => Ops.Add($"z {banco} {cuadro} {x} {y} {zoom}");
		public void Imagen(object img, int x, int y, int w, int h, int alfa) => Ops.Add(alfa < 0x100 ? $"a {img} {x} {y} {w} {h} {alfa}" : $"i {img} {x} {y} {w} {h}");
	}

	sealed class Fuera : IIntro
	{
		public readonly List<string> Log = new();
		public Dictionary<string, (short, short)> Tam = new();
		public bool HayPerfil { get; set; }
		public System.Action Menu { get; } = () => { };
		public System.Action Perfiles { get; } = () => { };
		public OpenArsenal.Logica.RandCrt Azar { get; } = new(7);
		public (object, short, short) Jpg(string nombre) { var (w, h) = Tam[nombre]; return (nombre, w, h); }
		public void AlSalir() => Log.AddRange(new[] { "soltar", "4027fe 0", "4427d3" });
		public void AyudaUnaVez() => Log.Add("446959");
	}

	/// <summary>La intro crea los mismos 31 objetos que el exe; cada cuadro dibuja lo mismo (sprites con y sin zoom, los JPG con su fundido),
	/// suena lo mismo en el mismo cuadro, quedan los mismos objetos con los mismos contadores, y al vaciarse o con una tecla sale igual al
	/// menú o, sin perfil, a la pantalla de perfiles.</summary>
	[ConRecursosFact]
	public void LaIntroEsComoLaDelExe()
	{
		int salidas = 0, porTecla = 0, mezclados = 0, copiados = 0, zoom = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var g = c.GetProperty("datos");
			var d = new Fuera { HayPerfil = g.GetProperty("perfil").GetInt32() != 0 };
			var jpg = g.GetProperty("jpg");
			d.Tam["intro00.jpg"] = ((short)jpg[0][0].GetInt32(), (short)jpg[0][1].GetInt32());
			d.Tam["intro01.jpg"] = ((short)jpg[1][0].GetInt32(), (short)jpg[1][1].GetInt32());
			var m = new Mezclador();
			m.Sonido = id => { d.Log.Add($"sonido {id}"); return new SonidoSbk { Prioridad = 0x80, Largo = 10, Datos = new byte[20] }; };
			var ui = new Interfaz { Fuentes = Fuentes.Cargar(Recursos.ArsFonts()), Mezclador = m, Negro = 0x111, Gris = 0x222, Blanco = 0x333, Verde = 0x444,
				AnchoPantalla = (short)g.GetProperty("ancho").GetInt32(), AltoPantalla = (short)g.GetProperty("alto").GetInt32(),
				Animar = g.GetProperty("animar").GetInt32() != 0 };
			// el texto 0x297 del arnés: los bytes del puntero 0x30000000 + 4·id hasta el primer 0
			ui.Texto = id => Encoding.Latin1.GetString(System.BitConverter.GetBytes(0x30000000 + 4 * id).TakeWhile(b => b != 0).ToArray());
			ui.Raton.Cursor = 7;
			var raiz = new Panel(ui, 1, 0, 0, ui.AnchoPantalla, ui.AltoPantalla, 0x50, 10, 11, 12, 6);
			ui.Raiz = raiz;
			Intro.Armar(ui, d);
			var creado = c.GetProperty("creado").EnumerateArray().ToList();
			var hijos = raiz.Hijos.Valores().ToList();
			Assert.Equal(creado.Select(x => x[0].GetString()), hijos.Select(h => h.Nombre()));
			for (int i = 0; i < hijos.Count; i++)
			{
				var e = creado[i];
				var (a, b, cc) = hijos[i] switch
				{
					IntroSprite s => (s.Escala, s.Espera, s.Vida),
					FadeJpeg j => (j.Nivel, j.Espera, j.Vida),
					SfxObj f => ((int)(f.Id40 | f.VolI << 16), (int)f.VolD, f.Espera),
					_ => (0, 0, 0),
				};
				var w = hijos[i];
				Assert.Equal((e[1].GetInt32(), e[2].GetInt32(), e[3].GetInt32(), e[4].GetInt32(), e[5].GetInt32(), e[6].GetInt32()),
					((int)w.Id, (int)w.Estado, (int)w.X0, (int)w.Y0, (int)w.X1, (int)w.Y1));
				int f44 = e[8].GetInt32(), f48 = e[9].GetInt32(), f4c = e[10].GetInt32(), f50 = e[11].GetInt32();
				switch (w)
				{
					case IntroSprite s: Assert.Equal((e[7].GetInt32() & 0xffff, f44, f48, f4c), (s.Sprite, s.Escala, s.Espera, s.Vida)); break;
					case FadeJpeg j: Assert.Equal((f44 & 0xffff, f44 >> 16, f48, f4c, f50), (j.AnchoImagen, j.AltoImagen, j.Nivel, j.Espera, j.Vida)); break;
					case SfxObj f: Assert.Equal((e[7].GetInt32() & 0xffff, (e[7].GetInt32() >> 16) & 0xff, f44 & 0xff, f48), (f.Id40, f.VolI, f.VolD, f.Espera)); break;
				}
			}
			var t = c.GetProperty("texto");
			var p = new Grabador();
			var texto = Intro.Texto(ui);
			Assert.Equal((t.GetProperty("nombre").GetString(), t.GetProperty("capa").GetInt32()), (texto.Nombre(), (int)texto.Capa));
			texto.Dibujar(p);
			Assert.Equal(t.GetProperty("dibujo").EnumerateArray().Select(Op), p.Ops);
			int k = 0;
			foreach (var q in c.GetProperty("cuadros").EnumerateArray())
			{
				ui.Fuentes.RelojArcoiris = q.GetProperty("pulso").GetInt32() != 0;
				ui.Tecla = (ushort)(k == g.GetProperty("tecla").GetInt32() ? 0x1b : 0x100);
				d.Log.Clear(); p.Ops.Clear();
				raiz.DibujarHijos(p);
				if (ui.Manejador != d.Menu && ui.Manejador != d.Perfiles) ui.Manejador();
				var exe = q.GetProperty("dibujo").EnumerateArray().Select(Op).ToList();
				Assert.True(exe.SequenceEqual(p.Ops), $"cuadro {k}: exe [{string.Join(", ", exe)}] · remake [{string.Join(", ", p.Ops)}]");
				var esperado = new List<string>();
				foreach (var f in q.GetProperty("fuera").EnumerateArray())
				{
					string op = f[0].GetString();
					switch (op)
					{
						case "sonido": esperado.Add($"sonido {f[1].GetInt32()}"); break;
						case "rango":   // el exe sortea con el rand() de la CRT: la misma semilla da el mismo id del rango (de mayor a menor)
							int n = f[2].GetInt32();
							esperado.Add($"sonido {f[1].GetInt32() + n - 1 - new OpenArsenal.Logica.RandCrt(7).Siguiente(n)}"); break;
						case "soltar": esperado.Add("soltar"); break;
						case "4027fe": esperado.Add($"4027fe {f[1].GetInt32()}"); break;
						case "cursor": Assert.Equal(f[1].GetInt32(), ui.Raton.Cursor); salidas++; if (ui.Tecla != 0x100) porTecla++; break;
						default: esperado.Add(op); break;
					}
				}
				Assert.True(esperado.SequenceEqual(d.Log), $"cuadro {k}: exe [{string.Join(", ", esperado)}] · remake [{string.Join(", ", d.Log)}]");
				uint man = (uint)q.GetProperty("man").GetInt64();
				var manRemake = ui.Manejador == d.Menu ? 0x441e30u : ui.Manejador == d.Perfiles ? 0x4603c2u : 0x408820u;
				Assert.Equal(man, manRemake);
				var estados = q.GetProperty("hijos").EnumerateArray().ToList();
				var vivos = raiz.Hijos.Valores().ToList();
				Assert.Equal(estados.Count, vivos.Count);
				for (int i = 0; i < vivos.Count; i++)
				{
					var e = estados[i];
					Assert.Equal(e[0].GetInt32(), (int)vivos[i].Estado);
					var (x44, x48, x4c, x50) = vivos[i] switch
					{
						IntroSprite s => (s.Escala, s.Espera, s.Vida, -1),
						FadeJpeg j => (-1, j.Nivel, j.Espera, j.Vida),
						SfxObj f => (-1, f.Espera, -1, -1),
						_ => (-1, -1, -1, -1),
					};
					if (x44 != -1) Assert.Equal(e[1].GetInt32(), x44);
					if (x48 != -1) Assert.Equal(e[2].GetInt32(), x48);
					if (x4c != -1) Assert.Equal(e[3].GetInt32(), x4c);
					if (x50 != -1) Assert.Equal(e[4].GetInt32(), x50);
				}
				mezclados += p.Ops.Count(o => o[0] == 'a'); copiados += p.Ops.Count(o => o[0] == 'i'); zoom += p.Ops.Count(o => o[0] == 'z');
				k++;
			}
		}
		Assert.True(salidas >= 6 && porTecla >= 2 && mezclados > 0 && copiados > 0 && zoom > 0,
			$"escenarios: salidas {salidas}, por tecla {porTecla}, mezclados {mezclados}, copiados {copiados}, con zoom {zoom}");
	}
}
