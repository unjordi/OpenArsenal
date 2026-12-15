using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Widgets;

/// <summary>La vista previa en 3D del terreno del generador contra el exe: Widgets/datos/terreno3d.json lo vuelca herramientas/widgets-exe.py terreno3d (constructor
/// FUN_00435490 con los colores por región, dibujo FUN_004356c6 con FUN_004354fc y FUN_004355cf, dos cuadros por caso).</summary>
public class VistaTerrenoTests
{
	static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "terreno3d.json"))).RootElement;

	static string Texto(JsonElement bytes) => Encoding.Latin1.GetString(bytes.EnumerateArray().Select(v => (byte)v.GetInt32()).ToArray());
	static string Op(JsonElement e) => string.Join(" ", e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetInt64().ToString()));

	sealed class Datos3d : IDatosVistaTerreno
	{
		readonly JsonElement c;
		readonly int[] alturas, seno;
		readonly List<(int, int)> camps;
		readonly List<string> nombres;
		public Datos3d(JsonElement caso, int[] seno)
		{
			c = caso;
			this.seno = seno;
			alturas = c.GetProperty("alturas").EnumerateArray().Select(v => v.GetInt32()).ToArray();
			camps = c.GetProperty("camps").EnumerateArray().Select(p => (p[0].GetInt32(), p[1].GetInt32())).ToList();
			nombres = c.GetProperty("nombres").EnumerateArray().Select(Texto).ToList();
		}

		public int Ancho => c.GetProperty("ancho").GetInt32();
		public int Alto => c.GetProperty("alto").GetInt32();
		public int Altura(int columna, int fila) => alturas[fila * Ancho + columna];
		public int Divisor => c.GetProperty("div").GetInt32();
		public int CentroX => c.GetProperty("centro")[0].GetInt32();
		public int CentroY => c.GetProperty("centro")[1].GetInt32();
		public int Campamentos => camps.Count;
		public (int X, int Y) PuntoDe(int j) => camps[j];
		public string NombreDe(int j) => nombres[j];
		public bool Gira => c.GetProperty("gira").GetInt32() != 0;
		public int Region => c.GetProperty("region").GetInt32();
		public short Seno(int i) => (short)seno[i];
	}

	sealed class Grabador : IPintor
	{
		public readonly List<string> Ops = new();
		public void Horizontal(int x0, int y, int x1, uint c) { }
		public void Vertical(int x, int y0, int y1, uint c) { }
		public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Ops.Add($"r {x0} {y0} {x1} {y1} {c}");
		public void Restaurar(int x0, int y0, int x1, int y1) { }
		public void Texto(int x, int y, string t, byte f, uint c, byte m) { }
		public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) => Ops.Add($"b {x} {y} {t} {c} {m} {f}");
		public void Sprite(int i, int x, int y, byte m) { }
		public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) { }
		public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
		public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
		public void SpriteRaton(int i, int x, int y, byte m) { }
	}

	/// <summary>Los colores de cada región, el rectángulo, y los dos cuadros de cada caso (rectángulos de las celdas en el orden del giro, mástiles y nombres de los
	/// campamentos, y el giro, la inclinación, el zoom y los senos que quedan) son los del exe.</summary>
	[Fact]
	public void LaVistaPreviaDelTerrenoEsComoLaDelExe()
	{
		var tono = Datos.GetProperty("tono").EnumerateArray().Select(v => v.GetInt32()).ToArray();
		var seno = Datos.GetProperty("seno").EnumerateArray().Select(v => v.GetInt32()).ToArray();
		var col = Datos.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt64()).ToArray();
		var ramas = new HashSet<int>();
		int ops = 0, campamentos = 0;
		foreach (var c in Datos.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Animar = false };
			ui.ColorJugador = (j, t) => (uint)(tono[System.Math.Min((int)j, 8)] + (t & 0xff));
			var w = new VistaTerreno(ui, new Datos3d(c, seno));
			Assert.Equal(c.GetProperty("nombre").GetString(), w.Nombre());
			Assert.Equal(c.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt64()), w.Colores);
			Assert.Equal(c.GetProperty("rect").EnumerateArray().Select(v => v.GetInt32()), new[] { (int)w.X0, w.Y0, w.X1, w.Y1 });
			Assert.Equal(c.GetProperty("inicial").EnumerateArray().Select(v => v.GetInt32()), new[] { w.Giro, w.Inclinacion, w.Zoom });
			w.Giro = c.GetProperty("giro0").GetInt32();
			w.Inclinacion = c.GetProperty("incl0").GetInt32();
			w.Zoom = c.GetProperty("zoom0").GetInt32();
			int i = 0;
			foreach (var q in c.GetProperty("cuadros").EnumerateArray())
			{
				var g = new Grabador();
				w.Dibujar(g);
				var ed = q.GetProperty("ops").EnumerateArray().Select(Op).ToList();
				Assert.True(ed.SequenceEqual(g.Ops), $"cuadro {i}:\n exe {string.Join(" | ", ed.Take(6))}\n rem {string.Join(" | ", g.Ops.Take(6))}");
				var est = q.GetProperty("estado").EnumerateArray().Select(v => v.GetInt32()).ToArray();
				Assert.Equal(est.Take(3), new[] { w.Giro, w.Inclinacion, w.Zoom });
				ramas.Add(est[0] < 0x2d ? 0 : est[0] < 0x87 ? 1 : est[0] < 0xe1 ? 2 : est[0] < 0x13b ? 3 : 0);
				ops += ed.Count;
				i++;
			}

			campamentos += c.GetProperty("camps").GetArrayLength();
		}

		Assert.True(ramas.Count == 4 && ops > 1000 && campamentos > 30, $"sin ejercer: {ramas.Count} órdenes de dibujo, {ops} operaciones, {campamentos} campamentos");
	}

	static readonly JsonElement Teclas = JsonDocument.Parse(File.ReadAllText(Path.Combine("Widgets", "datos", "terreno3d-teclas.json"))).RootElement;

	/// <summary>Las teclas de la vista (zoom, giro, inclinación con su paso acelerado y el reinicio con cualquier otra) dejan en cada paso los mismos valores que el exe.</summary>
	[Fact]
	public void LasTeclasDeLaVistaSonComoLasDelExe()
	{
		var seno = Datos.GetProperty("seno").EnumerateArray().Select(v => v.GetInt32()).ToArray();
		var col = Datos.GetProperty("colores").EnumerateArray().Select(v => (uint)v.GetInt64()).ToArray();
		var vistas = new HashSet<ushort>();
		int pasos = 0;
		foreach (var c in Teclas.GetProperty("casos").EnumerateArray())
		{
			var ui = new Interfaz { Negro = col[0], Gris = col[1], Blanco = col[2], Verde = col[3], GrisClaro = col[4], Animar = false };
			var w = new VistaTerreno(ui, new Datos3d(Datos.GetProperty("casos")[0], seno))
			{
				Giro = c.GetProperty("giro").GetInt32(), Inclinacion = c.GetProperty("incl").GetInt32(),
				Zoom = c.GetProperty("zoom").GetInt32(), Bandera5c = c.GetProperty("paso").GetInt32(),
			};
			var ts = c.GetProperty("teclas").EnumerateArray().ToList();
			var es = c.GetProperty("estados").EnumerateArray().ToList();
			for (int i = 0; i < ts.Count; i++)
			{
				ui.Tecla = (ushort)ts[i].GetInt32();
				w.Teclado();
				Assert.Equal(es[i].EnumerateArray().Select(v => v.GetInt32()), new[] { w.Giro, w.Inclinacion, w.Zoom, w.Bandera5c });
				vistas.Add(ui.Tecla);
				pasos++;
			}
		}

		Assert.True(vistas.Count >= 8 && pasos > 300, $"sin ejercer: {vistas.Count} teclas, {pasos} pasos");
	}
}
