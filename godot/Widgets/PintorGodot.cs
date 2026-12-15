using Godot;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Widgets;

/// <summary>Dibuja las primitivas de la interfaz del exe en un CanvasItem (llamar dentro de su _Draw). Los colores llegan como 0xRRGGBB
/// (NOTA DEL REMAKE: el exe los convierte al formato de la pantalla con la conversión de color del exe; aquí se quedan en 24 bits). El texto sale
/// de los glifos de arsfonts.pcx con la medida y el dibujo del exe (Fuentes).</summary>
public sealed class PintorGodot : IPintor, IDestinoTexto
{
	readonly CanvasItem lienzo;
	readonly Interfaz ui;
	/// <summary>Ruta de arsfonts.pcx.</summary>
	public static string ArchivoFuentes;
	static Fuentes fuentes;

	/// <summary>Con <paramref name="ui"/>, todo se recorta a su recorte vigente (DAT_004c919c…), como las primitivas del exe.</summary>
	public PintorGodot(CanvasItem lienzo, Interfaz ui = null)
	{
		this.lienzo = lienzo;
		this.ui = ui;
	}

	void Caja(int x0, int y0, int x1, int y1, Color c)
	{
		if (ui != null)
		{
			var r = ui.Recorte;
			x0 = System.Math.Max(x0, r.X0); y0 = System.Math.Max(y0, r.Y0); x1 = System.Math.Min(x1, r.X1); y1 = System.Math.Min(y1, r.Y1);
		}
		if (x0 <= x1 && y0 <= y1)
			lienzo.DrawRect(new Rect2(x0, y0, x1 - x0 + 1, y1 - y0 + 1), c);
	}

	/// <summary>Los 256 colores (0xRRGGBB) de una paleta del juego (los 768 bytes finales de recursos/V2/graficos/paletas/&lt;nombre&gt;.pcx),
	/// para Interfaz.Paleta.</summary>
	public static System.Func<int, uint> Paleta(string nombre)
	{
		return Interfaz.PaletaDePcx(System.IO.File.ReadAllBytes(Datos.V2($"graficos/paletas/{nombre}.pcx")));
	}

	public static Color Color(uint rgb) => new((rgb >> 16 & 0xff) / 255f, (rgb >> 8 & 0xff) / 255f, (rgb & 0xff) / 255f);

	/// <summary>Las fuentes del exe (una sola instancia: su estado es el de las globales del exe).</summary>
	public static Fuentes Fuentes
	{
		get
		{
			if (fuentes == null)
			{
				fuentes = Fuentes.Cargar(System.IO.File.ReadAllBytes(ArchivoFuentes));
				fuentes.Negro = 0x000000;
			}
			return fuentes;
		}
	}

	static byte[] Bytes(string t) => System.Text.Encoding.Latin1.GetBytes(t + "\0");

	/// <summary>Glifo en (x, y) con su desplazamiento, por tramos opacos, recortado al recorte vigente (FUN_0041d755).</summary>
	public void Glifo(int fuente, int glifo, short x, short y, uint color)
	{
		var c = Color(color);
		foreach (var (dx, dy, n) in Fuentes.Tramos(Fuentes.Glifos[fuente][glifo]))
			Caja(x + dx, y + dy, x + dx + n - 1, y + dy, c);
	}

	public void Horizontal(int x0, int y, int x1, uint c) => Caja(x0, y, x1, y, Color(c));
	public void Vertical(int x, int y0, int y1, uint c) => Caja(x, y0, x, y1, Color(c));
	public void Rectangulo(int x0, int y0, int x1, int y1, uint c) => Caja(x0, y0, x1, y1, Color(c));
	public void Restaurar(int x0, int y0, int x1, int y1) => Caja(x0, y0, x1, y1, new Color(0, 0, 0, 0.5f)); // cada canal a la mitad (FUN_0041fcd7)
	/// <summary>La línea del exe a 32 bits (PTR_FUN_004baad0 = FUN_0042041c): Bresenham con el recorte vigente, un píxel por paso (<see cref="LineaExe"/>).</summary>
	public void Linea(int x0, int y0, int x1, int y1, uint c)
	{
		var r = ui?.Recorte ?? new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = short.MaxValue, Y1 = short.MaxValue };
		var color = Color(c);
		LineaExe.Trazar(x0, y0, x1, y1, r.X0, r.Y0, r.X1, r.Y1, (x, y) => Caja(x, y, x, y, color));
	}

	public void TextoBoton(int x, int y, string texto, uint c, byte modo, byte fuente) =>
		Fuentes.EscribirContorno(this, (short)x, (short)y, Bytes(texto), c, modo, fuente);

	public void TextoAlineado(int x, int y, string texto, uint c, byte alineacion, byte fuente)
	{
		Fuentes.Poner(fuente, c, alineacion);
		Fuentes.Escribir(this, (short)x, (short)y, Bytes(texto));
	}

	public void TextoSombra(int x, int y, string texto, uint c, byte modo, byte fuente, uint sombra) =>
		Fuentes.EscribirSombra(this, (short)x, (short)y, Bytes(texto), c, modo, fuente, sombra);

	/// <summary>Un banco de sprites ya unido por el importador (godot-assets.py / importador/Importador.cs: mouse + mouse01 desde el frame 373, menus + menus01 desde el 282, medals y personae);
	/// aquí se lee el atlas resultante.</summary>
	sealed class Banco
	{
		public Texture2D Atlas;
		public int[][] Idx;
		public Banco(string nombre)
		{
			var png = Datos.Originales($"banco-{nombre}.png");
			if (!System.IO.File.Exists(png)) return;
			Atlas = ImageTexture.CreateFromImage(Image.LoadFromFile(png));
			Idx = System.Text.Json.JsonSerializer.Deserialize<int[][]>(System.IO.File.ReadAllText(Datos.Originales($"banco-{nombre}.json")));
		}
	}
	static Banco raton;
	static readonly System.Collections.Generic.Dictionary<string, Banco> bancos = new();
	/// <summary>Lo que el exe tiene cargado en el banco 4 (DAT_004d475c, FUN_0046f2fb por pantalla): «sprites» en partida, «menus» en el menú.</summary>
	public static string Banco4 = "sprites";

	/// <summary>Encabezado de un cuadro del banco del ratón (ancho, alto, dx, dy) para Interfaz.CuadroRaton.</summary>
	public static (short, short, short, short) CuadroRaton(int i)
	{
		raton ??= new Banco("mouse");
		if (raton.Idx == null || i < 0 || i >= raton.Idx.Length) return (0, 0, 0, 0);
		var f = raton.Idx[i];
		return ((short)f[2], (short)f[3], (short)f[4], (short)f[5]);
	}

	/// <summary>Cuadro de un banco (herramientas/godot-assets.py): esquina en (x + hx, y + hy), recortado al recorte vigente (el dibujo de
	/// sprites del exe / FUN_0046bdfc). Es el dibujo de cuadros del puntero PTR_FUN_004c4b6c (FUN_0046bef0 a 16 bits, FUN_0046c1f2 a 24 y FUN_0046c515 a 32, con
	/// sus filas FUN_0046c0b2, FUN_0046c2bf y FUN_0046c5e3 y el salto de tiradas fuera del recorte FUN_0046be9e): las tiradas ya vienen decodificadas en el
	/// atlas y el recorte lo hace este método con el rectángulo. FUN_0046fb32 (el cuadro i de un banco) es <c>b.Idx[indice]</c>.</summary>
	void Cuadro(Banco b, int indice, int x, int y, Texture2D atlas = null, bool propia = false)
	{
		atlas ??= b.Atlas;
		if (b.Atlas == null) { Caja(x - 3, y - 3, x + 3, y + 3, Colors.Magenta); return; }
		if (indice < 0 || indice >= b.Idx.Length) return;
		var f = b.Idx[indice];
		int x0 = x + f[4], y0 = y + f[5], x1 = x0 + f[2] - 1, y1 = y0 + f[3] - 1;
		int sx = propia ? 0 : f[0], sy = propia ? 0 : f[1];   // propia: la textura es solo ese cuadro
		if (ui != null)
		{
			var r = ui.Recorte;
			if (x0 < r.X0) { sx += r.X0 - x0; x0 = r.X0; }
			if (y0 < r.Y0) { sy += r.Y0 - y0; y0 = r.Y0; }
			x1 = System.Math.Min(x1, r.X1); y1 = System.Math.Min(y1, r.Y1);
		}
		if (x0 > x1 || y0 > y1) return;
		lienzo.DrawTextureRectRegion(atlas, new Rect2(x0, y0, x1 - x0 + 1, y1 - y0 + 1), new Rect2(sx, sy, x1 - x0 + 1, y1 - y0 + 1));
	}

	static readonly System.Collections.Generic.Dictionary<int, Texture2D> tintadosMenus = new();

	/// <summary>El atlas de menus.rgb con los píxeles «marca» (0, v, v) en la rampa del color: el exe a 32 bits los dibuja con campspal[0x20 · modo + intensidad / 3]
	/// (31 niveles; modo &gt; 7: whitepal), como <see cref="TintadoPersonae"/>.</summary>
	static Texture2D TintadoMenus(Banco b, int color)
	{
		if (tintadosMenus.TryGetValue(color, out var t)) return t;
		var img = b.Atlas.GetImage();
		img.Convert(Image.Format.Rgba8);
		var d = img.GetData();
		var camps = Paleta("campspal");
		var blanca = Paleta("whitepal");
		var modo = System.Math.Min(color, 8);
		for (var i = 0; i < d.Length; i += 4)
		{
			// intensidad b = 0–90 en pasos de 3, que el exportador deja como (0, v, v) con v = b · 255 / 90; los (0, 0, 0) se dejan (no se distinguen del negro real)
			if (d[i] != 0 || d[i + 1] != d[i + 2] || d[i + 1] < 4 || d[i + 3] == 0)
				continue;
			var k = (d[i + 1] * 30 + 127) / 255;   // b / 3 (0–30)
			var c = modo < 8 ? camps(0x20 * modo + k) : blanca(k);
			(d[i], d[i + 1], d[i + 2]) = ((byte)(c >> 16), (byte)(c >> 8), (byte)c);
		}

		return tintadosMenus[color] = ImageTexture.CreateFromImage(Image.CreateFromData(img.GetWidth(), img.GetHeight(), false, Image.Format.Rgba8, d));
	}

	static System.Func<int, uint> campsPal, blancaPal;

	/// <summary>FUN_0046bb72 a 32 bits (DAT_004c91d8 ≠ 0): <c>&amp;DAT_004d4760 + (tono &amp; 0xff) · 6 + DAT_004d4658[modo]</c>, el color campspal[0x20 · modo + 2 · tono]
	/// (modo &gt; 7 → 8: los 32 primeros colores de whitepal), en 0xRRGGBB.</summary>
	public static uint ColorCamps(int modo, int tono)
	{
		campsPal ??= Paleta("campspal");
		blancaPal ??= Paleta("whitepal");
		modo = System.Math.Min(modo, 8);
		tono = System.Math.Min(tono & 0xff, 15);
		return modo < 8 ? campsPal(0x20 * modo + 2 * tono) : blancaPal(2 * tono);
	}

	static readonly System.Collections.Generic.Dictionary<int, Texture2D> tintadosPersonae = new();

	/// <summary>Los cuadros 0–5 de personae son imágenes enteras de «tiradas de color de jugador» (tipo 2): el exportador las deja como (0, v, v) con v = intensidad · 255 / 90
	/// y el exe (FUN_0046c5e3 y FUN_0046d575 a 32 bits) las dibuja con campspal[0x20 · modo + intensidad / 3] (modo &gt; 7: los 32 primeros colores de whitepal); aquí
	/// el atlas se tiñe así, una vez por modo, solo dentro de esos seis cuadros (los demás son fotos a color).</summary>
	static Texture2D TintadoPersonae(Banco b, int modo)
	{
		modo = System.Math.Min(modo, 8);
		if (tintadosPersonae.TryGetValue(modo, out var t)) return t;
		var img = b.Atlas.GetImage();
		img.Convert(Image.Format.Rgba8);
		var d = img.GetData();
		var camps = Paleta("campspal");
		var blanca = Paleta("whitepal");
		var ancho = img.GetWidth();
		for (var f = 0; f < 6 && f < b.Idx.Length; f++)
		{
			var r = b.Idx[f];   // x, y, w, h, hx, hy
			for (var y = r[1]; y < r[1] + r[3]; y++)
				for (var x = r[0]; x < r[0] + r[2]; x++)
				{
					var i = (y * ancho + x) * 4;
					if (d[i] != 0 || d[i + 1] != d[i + 2] || d[i + 3] == 0)
						continue;
					var k = (d[i + 1] * 30 + 127) / 255;   // intensidad / 3 (0–30)
					var c = modo < 8 ? camps(0x20 * modo + k) : blanca(k);
					(d[i], d[i + 1], d[i + 2]) = ((byte)(c >> 16), (byte)(c >> 8), (byte)c);
				}
		}

		return tintadosPersonae[modo] = ImageTexture.CreateFromImage(Image.CreateFromData(img.GetWidth(), img.GetHeight(), false, Image.Format.Rgba8, d));
	}

	/// <summary>Sprite del banco 4 (banco-sprites).</summary>
	public void Sprite(int indice, int x, int y, byte modo)
	{
		if (Banco4 == "menus" && indice is >= 0x11e and <= 0x120)   // la imagen de la tarjeta de campaña (graficos/campanias): el banco menus.rgb no la trae
		{
			var t = Campania(indice - 0x11e);
			if (t != null) Imagen(t, x - t.GetWidth() / 2, y - t.GetHeight() / 2, t.GetWidth(), t.GetHeight(), 0x100);
			return;
		}

		if (!bancos.TryGetValue(Banco4, out var b)) bancos[Banco4] = b = new Banco(Banco4);
		// tiradas «tipo 2»: la rampa de ese color (FUN_0046c5e3 / FUN_0046d575 a 32 bits; FUN_0046bc98 es la de 8 bits)
		if (Banco4 == "menus" && b.Atlas != null)
		{
			Cuadro(b, indice, x, y, TintadoMenus(b, System.Math.Min((int)modo, 8)));
			return;
		}

		if (b.Atlas != null && TintadoCuadro(b, Banco4, indice, System.Math.Min((int)modo, 8)) is { } tc)
		{
			Cuadro(b, indice, x, y, tc, true);
			return;
		}

		Cuadro(b, indice, x, y);
	}

	static readonly System.Collections.Generic.Dictionary<(string, int, int), Texture2D> tintadosCuadro = new();
	static readonly System.Collections.Generic.Dictionary<string, Image> imagenes = new();

	/// <summary>El cuadro <paramref name="indice"/> de un banco con sus tiradas de color de jugador (marcas (0, v, v), al menos 8) en la rampa del modo
	/// (campspal[0x20 · modo + intensidad / 3]; whitepal con 8), una textura solo de ese cuadro; null si no tiene marcas.</summary>
	static Texture2D TintadoCuadro(Banco b, string banco, int indice, int modo)
	{
		if (indice < 0 || indice >= b.Idx.Length) return null;
		if (tintadosCuadro.TryGetValue((banco, indice, modo), out var t)) return t;
		if (!imagenes.TryGetValue(banco, out var img))
		{
			img = b.Atlas.GetImage();
			img.Convert(Image.Format.Rgba8);
			imagenes[banco] = img;
		}

		var f = b.Idx[indice];
		var d = img.GetRegion(new Rect2I(f[0], f[1], f[2], f[3])).GetData();
		var camps = Paleta("campspal");
		var blanca = Paleta("whitepal");
		var marcas = 0;
		for (var i = 0; i < d.Length; i += 4)
		{
			if (d[i] != 0 || d[i + 1] != d[i + 2] || d[i + 1] < 4 || d[i + 3] == 0)
				continue;
			marcas++;
			var k = (d[i + 1] * 30 + 127) / 255;
			var c = modo < 8 ? camps(0x20 * modo + k) : blanca(k);
			(d[i], d[i + 1], d[i + 2]) = ((byte)(c >> 16), (byte)(c >> 8), (byte)c);
		}

		return tintadosCuadro[(banco, indice, modo)] = marcas < 8 ? null : ImageTexture.CreateFromImage(Image.CreateFromData(f[2], f[3], false, Image.Format.Rgba8, d));
	}

	static readonly System.Collections.Generic.Dictionary<int, Texture2D> campanias = new();
	static Texture2D Campania(int n)
	{
		if (campanias.TryGetValue(n, out var t)) return t;
		var ruta = Datos.Originales($"campania-{n}.png");
		return campanias[n] = System.IO.File.Exists(ruta) ? ImageTexture.CreateFromImage(Image.LoadFromFile(ruta)) : null;
	}

	/// <summary>Cuadro de medals (0) o personae (1) escalado al <paramref name="escala"/> %, con su punto caliente escalado (PTR_FUN_004c4b70).
	/// NOTA DEL REMAKE: el exe toma los retratos de bancos pre-escalados (personae25/34/50) y escala lo demás al dibujar; aquí se escala
	/// la textura (vecino más cercano) recortada al recorte vigente. Es el dibujo con escala de PTR_FUN_004c4b70: FUN_0046cbf2 (ancho y alto por la escala,
	/// recorte y salto de filas) y sus variantes FUN_0046ccfd (16 bits), FUN_0046d126 (24) y FUN_0046d575 (32).</summary>
	public void SpriteEscalado(int banco, int cuadro, int x, int y, byte escala, byte modo)
	{
		string nombre = banco == 0 ? "medals" : "personae";
		if (!bancos.TryGetValue(nombre, out var b)) bancos[nombre] = b = new Banco(nombre);
		if (b.Atlas == null || cuadro < 0 || cuadro >= b.Idx.Length) return;
		var atlas = banco == 1 && cuadro < 6 ? TintadoPersonae(b, modo) : b.Atlas;
		var f = b.Idx[cuadro];
		float k = escala / 100f;
		int x0 = x + (int)(f[4] * k), y0 = y + (int)(f[5] * k), x1 = x0 + (int)(f[2] * k), y1 = y0 + (int)(f[3] * k);
		float sx = f[0], sy = f[1], sw = f[2], sh = f[3];
		if (ui != null)
		{
			var r = ui.Recorte;
			if (x0 < r.X0) { sx += (r.X0 - x0) / k; sw -= (r.X0 - x0) / k; x0 = r.X0; }
			if (y0 < r.Y0) { sy += (r.Y0 - y0) / k; sh -= (r.Y0 - y0) / k; y0 = r.Y0; }
			if (x1 > r.X1 + 1) { sw -= (x1 - r.X1 - 1) / k; x1 = r.X1 + 1; }
			if (y1 > r.Y1 + 1) { sh -= (y1 - r.Y1 - 1) / k; y1 = r.Y1 + 1; }
		}
		if (x0 >= x1 || y0 >= y1) return;
		lienzo.DrawTextureRectRegion(atlas, new Rect2(x0, y0, x1 - x0, y1 - y0), new Rect2(sx, sy, sw, sh));
	}

	public (int X, int Y) PuntoCaliente(int banco, int cuadro)
	{
		string nombre = banco == 0 ? "medals" : banco == 2 ? "intro" : "personae";
		if (!bancos.TryGetValue(nombre, out var b)) bancos[nombre] = b = new Banco(nombre);
		return b.Atlas == null || cuadro < 0 || cuadro >= b.Idx.Length ? (0, 0) : (b.Idx[cuadro][4], b.Idx[cuadro][5]);
	}

	/// <summary>Cuadro de medals (0) o personae (1) sin escalar, con su punto caliente (PTR_FUN_004c4b6c con el puntero de ese paquete).</summary>
	public void SpritePaquete(int banco, int cuadro, int x, int y, byte modo)
	{
		string nombre = banco == 0 ? "medals" : banco == 2 ? "intro" : "personae";
		if (!bancos.TryGetValue(nombre, out var b)) bancos[nombre] = b = new Banco(nombre);
		Cuadro(b, cuadro, x, y, banco == 1 && cuadro < 6 && b.Atlas != null ? TintadoPersonae(b, modo) : null);
	}

	/// <summary>Cuadro del banco de la intro (banco 2) con zoom (PTR_FUN_004c4b78; 0x20 = tamaño natural) centrado en (x, y): FUN_0046dfe2 (16 bits), FUN_0046e3df
	/// (24) y FUN_0046e68b (32) con sus decodificadores de fila FUN_0046e58d, FUN_0046e7ff y FUN_0046e9c9.</summary>
	public void SpriteZoom(int banco, int cuadro, int x, int y, int zoom)
	{
		if (!bancos.TryGetValue("intro", out var b)) bancos["intro"] = b = new Banco("intro");
		if (b.Atlas == null || cuadro < 0 || cuadro >= b.Idx.Length) return;
		var f = b.Idx[cuadro];
		float k = zoom / 32f;
		lienzo.DrawTextureRectRegion(b.Atlas, new Rect2(x + f[4] * k, y + f[5] * k, f[2] * k, f[3] * k), new Rect2(f[0], f[1], f[2], f[3]));
	}

	/// <summary>Una imagen (un Texture2D cargado) con su esquina en (x, y); con <paramref name="alfa"/> &lt; 0x100 mezclada con lo de abajo
	/// (PTR_FUN_004baad8).</summary>
	public void Imagen(object imagen, int x, int y, int ancho, int alto, int alfa)
	{
		if (imagen is not Texture2D t) return;
		var color = new Color(1, 1, 1, System.Math.Min(alfa, 256) / 256f);
		int x0 = x, y0 = y, x1 = x + ancho - 1, y1 = y + alto - 1;
		if (ui != null)
		{
			var r = ui.Recorte;   // recortada a la ventana vigente, como los sprites
			x0 = System.Math.Max(x0, r.X0); y0 = System.Math.Max(y0, r.Y0);
			x1 = System.Math.Min(x1, r.X1); y1 = System.Math.Min(y1, r.Y1);
		}
		if (x0 > x1 || y0 > y1) return;
		float ex = (float)t.GetWidth() / ancho, ey = (float)t.GetHeight() / alto;
		lienzo.DrawTextureRectRegion(t, new Rect2(x0, y0, x1 - x0 + 1, y1 - y0 + 1), new Rect2((x0 - x) * ex, (y0 - y) * ey, (x1 - x0 + 1) * ex, (y1 - y0 + 1) * ey), color);
	}

	/// <summary>Medida (ancho, alto) de un sprite del banco 4 cargado (Interfaz.Tam4: FUN_0047bc31).</summary>
	public static (short Ancho, short Alto) Tam4(int i)
	{
		if (!bancos.TryGetValue(Banco4, out var b)) bancos[Banco4] = b = new Banco(Banco4);
		if (b.Idx == null || i < 0 || i >= b.Idx.Length) return (0, 0);
		return ((short)b.Idx[i][2], (short)b.Idx[i][3]);
	}

	/// <summary>Cuadro del banco del ratón (banco-mouse).</summary>
	public void SpriteRaton(int cuadro, int x, int y, byte modo) => Cuadro(raton ??= new Banco("mouse"), cuadro, x, y);

	public void TextoMultilinea(int x, int y, int ancho, string texto, byte fuente, uint c, byte alineacion, bool cursor) =>
		Fuentes.EscribirMultilinea(this, (short)x, (short)y, (short)ancho, Bytes(texto), fuente, c, alineacion, cursor);

	public void TextoFormato(int x, int y, int ancho, int alto, string texto, byte fuente, uint c, byte alineacion) =>
		Fuentes.EscribirFormato(this, (short)x, (short)y, (short)ancho, (short)alto, Bytes(texto), fuente, c, alineacion);

	public void Texto(int x, int y, string texto, byte fuente, uint c, byte modo) =>
		Fuentes.Escribir(this, (short)x, (short)y, Bytes(texto), fuente, c, modo);
}
