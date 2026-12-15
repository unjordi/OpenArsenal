using System.Collections.Generic;
using System.IO;
using Godot;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Banco de sprites exportado por herramientas/godot-assets.py: atlas + (x, y, w, h, hx, hy) por frame. El color de jugador va
	/// en los píxeles "marca" (0, v, v) y se tiñe con <see cref="Tintes"/>.</summary>
	public sealed class Banco
	{
		readonly Texture2D atlas;
		readonly Image imagen;
		readonly int[][] idx;

		public static Texture2D Textura(string ruta) => ImageTexture.CreateFromImage(Image.LoadFromFile(ruta));

		public Banco(string nombre)
		{
			imagen = Image.LoadFromFile(Datos.Originales($"banco-{nombre}.png"));
			atlas = ImageTexture.CreateFromImage(imagen);
			idx = System.Text.Json.JsonSerializer.Deserialize<int[][]>(File.ReadAllText(Datos.Originales($"banco-{nombre}.json")));
		}

		public int Cantidad => idx.Length;

		/// <summary>Sprite con la esquina en (px + hx, py + hy).</summary>
		public Sprite2D Sprite(int frame, int px, int py, Material material)
		{
			var f = idx[frame];
			return new Sprite2D
			{
				Texture = atlas, RegionEnabled = true, RegionRect = new Rect2(f[0], f[1], f[2], f[3]), Centered = false,
				Position = new Vector2(px + f[4], py + f[5]), Material = material,
			};
		}

		/// <summary>Copia el frame en <paramref name="destino"/> con su hotspot en (px, py) (mezcla alfa).</summary>
		public void Componer(Image destino, int frame, int px, int py)
		{
			var f = idx[frame];
			destino.BlendRect(imagen, new Rect2I(f[0], f[1], f[2], f[3]), new Vector2I(px + f[4], py + f[5]));
		}

		/// <summary>La cabecera del frame como la lee FUN_0046f992 (vslot 0x1c): ancho, alto y desplazamiento desde el punto (el hotspot).</summary>
		public (short Ancho, short Alto, short Dx, short Dy) Cabecera(int frame)
		{
			var f = idx[frame];
			return ((short)f[2], (short)f[3], (short)f[4], (short)f[5]);
		}

		/// <summary>Como <see cref="Poner"/>, también con el atlas de este banco (un sprite del pool de la vista sirve a cualquier banco).</summary>
		public void Asignar(Sprite2D s, int frame, int px, int py)
		{
			if (s.Texture != atlas)
				s.Texture = atlas;
			s.RegionEnabled = true;
			s.Centered = false;
			Poner(s, frame, px, py);
		}

		public void Poner(Sprite2D s, int frame, int px, int py)
		{
			var f = idx[frame];
			s.RegionRect = new Rect2(f[0], f[1], f[2], f[3]);
			s.Position = new Vector2(px + f[4], py + f[5]);
		}
	}

	/// <summary>Color de jugador: los píxeles "marca" (0, v, v) (la intensidad b = 0–90 del .rgb como v = b · 255 / 90) se pintan como el exe a 32 bits
	/// (FUN_0046d575, FUN_0046c5e3 con DAT_004d4658[modo] = 0x60 · modo): campspal[0x20 · modo + b / 3] (modo &gt; 7: whitepal). Los modos de campspal
	/// son los del exe (4 = marrón, 5 = naranja); la tabla gamepal de Minimapa.Rampas es la del dibujo de 8 bits.</summary>
	public static class Tintes
	{
		const string Codigo = @"shader_type canvas_item;
uniform sampler2D rampa : filter_nearest;
void fragment() {
	vec4 c = texture(TEXTURE, UV);
	if (c.r < 0.004 && abs(c.g - c.b) < 0.004 && c.g > 0.0) c.rgb = texture(rampa, vec2((floor(c.g * 30.0 + 0.5) + 0.5) / 32.0, 0.5)).rgb;
	COLOR = c;
}";

		static readonly Dictionary<int, Material> cache = new();
		static readonly Dictionary<int, Color[]> rampas = new();

		/// <summary>Los 31 niveles del color <paramref name="color"/> (campspal[0x20 · color + k]; el 8, whitepal).</summary>
		static Color[] Rampa(int color)
		{
			color = System.Math.Min(color, 8);
			if (rampas.TryGetValue(color, out var r)) return r;
			r = new Color[32];
			var camps = OpenArsenal.Godot.Widgets.PintorGodot.Paleta("campspal");
			var blanca = OpenArsenal.Godot.Widgets.PintorGodot.Paleta("whitepal");
			for (var k = 0; k < 31; k++)
				r[k] = OpenArsenal.Godot.Widgets.PintorGodot.Color(color < 8 ? camps(0x20 * color + k) : blanca(k));
			return rampas[color] = r;
		}

		/// <summary>El color medio de la rampa (nivel 20), para lo que se pinta de un solo color.</summary>
		public static Color ColorDe(int color) => Rampa(color)[20];

		/// <summary>El nivel <paramref name="k"/> (0–30) de la rampa.</summary>
		public static Color ColorNivel(int color, int k) => Rampa(color)[System.Math.Min(k, 30)];

		public static Material De(int color)
		{
			if (!cache.TryGetValue(color, out var m))
			{
				var img = Image.CreateEmpty(32, 1, false, Image.Format.Rgba8);
				var r = Rampa(color);
				for (var k = 0; k < 32; k++) img.SetPixel(k, 0, r[k]);
				var sm = new ShaderMaterial { Shader = new Shader { Code = Codigo } };
				sm.SetShaderParameter("rampa", ImageTexture.CreateFromImage(img));
				cache[color] = m = sm;
			}

			return m;
		}
	}
}
