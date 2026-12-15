using System.Collections.Generic;
using Godot;
using OpenArsenal.Godot.Widgets;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La profundidad de color del modo de video (DAT_004d3654, bytes por pixel; la configuración +0x94) sobre la pantalla entera: con 1
	/// (256 colores) cada pixel toma el color más cercano de la paleta vigente (FUN_0045a65f: distancia euclidiana al cuadrado, el primer mínimo de
	/// los 256), con 2 (65 536 colores) cada canal se recorta a 5-6-5 bits y con 3 o 4 queda igual. NOTA DEL REMAKE: el exe pinta
	/// en esa profundidad; aquí se pinta a color y el filtro la reproduce. La tabla del color más cercano va en 64 niveles por canal.</summary>
	public partial class FiltroProfundidad : CanvasLayer
	{
		// el modo 2 (65 536 colores) recorta cada canal a 5-6-5 bits: FUN_0046eb76
		// por filtrar toda la pantalla cubre también las conversiones de las imágenes (FUN_0046eb1e) y del minimapa (FUN_00443b64 en 256 colores, FUN_00443bb5 en 65 536)
		const string Codigo = @"shader_type canvas_item;
uniform sampler2D pantalla : hint_screen_texture, filter_nearest;
uniform sampler2D tabla : filter_nearest;
uniform int modo = 0;
void fragment() {
	vec3 c = texture(pantalla, SCREEN_UV).rgb;
	if (modo == 1) {
		ivec3 q = ivec3(clamp(floor(c * 64.0), 0.0, 63.0));
		c = texelFetch(tabla, ivec2(q.b * 64 + q.r, q.g), 0).rgb;
	} else if (modo == 2) {
		vec3 v = floor(c * 255.0 + 0.5);
		c = vec3(floor(v.r / 8.0) * 8.0, floor(v.g / 4.0) * 4.0, floor(v.b / 8.0) * 8.0) / 255.0;
	}
	COLOR = vec4(c, 1.0);
}";

		static readonly Dictionary<string, ImageTexture> tablas = new();
		readonly ColorRect rect;
		readonly ShaderMaterial material;
		string paleta;

		public FiltroProfundidad(int capa)
		{
			Layer = capa;
			material = new ShaderMaterial { Shader = new Shader { Code = Codigo } };
			AddChild(rect = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false });
		}

		/// <summary>Cada cuadro: la profundidad de la configuración y la paleta vigente (su .pcx en graficos/paletas).</summary>
		public void Actualizar(string nombrePaleta)
		{
			var bpp = Juego.ConfiguracionJuego.Actual.Bytes[0x94];
			var modo = bpp == 1 ? 1 : bpp == 2 ? 2 : 0;
			rect.Visible = modo != 0;
			if (modo == 0 || !IsInsideTree())   // el primer cuadro tras añadirlo aún no tiene viewport
				return;
			rect.Size = GetViewport().GetVisibleRect().Size;
			material.SetShaderParameter("modo", modo);
			if (modo == 1 && paleta != nombrePaleta)
			{
				paleta = nombrePaleta;
				material.SetShaderParameter("tabla", Tabla(nombrePaleta));
			}
		}

		/// <summary>La tabla del color más cercano (FUN_0045a65f) para cada celda de 64 × 64 × 64 (su centro), en una imagen de 4096 × 64.</summary>
		static ImageTexture Tabla(string nombre)
		{
			if (tablas.TryGetValue(nombre, out var t))
				return t;
			var pal = PintorGodot.Paleta(nombre);
			var p = new (int R, int G, int B)[256];
			for (var i = 0; i < 256; i++)
			{
				var c = pal(i);
				p[i] = ((int)(c >> 16 & 0xff), (int)(c >> 8 & 0xff), (int)(c & 0xff));
			}

			var datos = new byte[4096 * 64 * 3];
			for (var g = 0; g < 64; g++)
			for (var b = 0; b < 64; b++)
			for (var r = 0; r < 64; r++)
			{
				int cr = r * 4 + 2, cg = g * 4 + 2, cb = b * 4 + 2, mejor = 0, min = int.MaxValue;
				for (var i = 0; i < 256; i++)
				{
					int dr = p[i].R - cr, dg = p[i].G - cg, db = p[i].B - cb, d = dr * dr + dg * dg + db * db;
					if (d < min) { min = d; mejor = i; if (d == 0) break; }
				}

				var o = ((g * 4096) + b * 64 + r) * 3;
				(datos[o], datos[o + 1], datos[o + 2]) = ((byte)p[mejor].R, (byte)p[mejor].G, (byte)p[mejor].B);
			}

			t = ImageTexture.CreateFromImage(Image.CreateFromData(4096, 64, false, Image.Format.Rgb8, datos));
			tablas[nombre] = t;
			return t;
		}
	}
}
