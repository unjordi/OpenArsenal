using System;
using System.Collections.Generic;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Terreno en perspectiva (presentacion/Vista/Perspectiva, vslot 0x2c de PutMap) en pantalla: cada cuadro recorre la lista de
	/// renglones con la cámara y compone la imagen píxel a píxel desde el tile de origen; la marca de territorio de la celda (392 +
	/// bordes, en el color del dueño, anclada en su centro como en la tira de FUN_0043e7e2) va encima del tile; luego la niebla en
	/// perspectiva (Perspectiva.Niebla, FUN_0043ee7f) con sus máscaras escaladas.</summary>
	public partial class CapaPerspectiva : Sprite2D
	{
		readonly Perspectiva perspectiva;
		readonly int ancho, alto, pw, ph;
		readonly Func<int, int, int> celda, territorio;
		readonly Func<int, int> colorDe;
		readonly Image atlas, imagen;
		readonly byte[] tilesRgba;
		readonly int atlasAncho;
		readonly Banco sprites;
		readonly Dictionary<int, byte[]> marcas = new();
		readonly byte[] pixeles;
		readonly ImageTexture textura;

		public Func<Vector2I> Camara;
		byte[][] nieblas;

		public CapaPerspectiva(int pantallaAncho, int pantallaAlto, int ancho, int alto, int clima, Func<int, int, int> celda,
			Func<int, int, int> territorio, Banco sprites, Func<int, int> colorDe)
		{
			(pw, ph, this.ancho, this.alto, this.celda, this.territorio, this.sprites, this.colorDe) =
				(pantallaAncho, pantallaAlto, ancho, alto, celda, territorio, sprites, colorDe);
			perspectiva = Perspectiva.Preparar(pw, ph);
			atlas = Image.LoadFromFile(Datos.Originales($"terreno-{clima}.png"));
			atlas.Convert(Image.Format.Rgba8);
			tilesRgba = atlas.GetData();
			atlasAncho = atlas.GetWidth();
			pixeles = new byte[pw * (ph - 24) * 4];
			imagen = Image.CreateFromData(pw, ph - 24, false, Image.Format.Rgba8, pixeles);
			textura = ImageTexture.CreateFromImage(imagen);
			Texture = textura;
			Centered = false;
			TextureFilter = TextureFilterEnum.Nearest;
		}

		// la marca de la celda en 24×24 RGBA (null sin marca): 392 + bordes anclado en (12, 12), teñido con el color del dueño
		byte[] Marca(int t)
		{
			var bordes = (t >> 8) & 0xff;
			var dueno = t & 0xff;
			if (bordes == 0 || bordes >= 0xf || dueno >= 8)
				return null;
			var clave = bordes | colorDe(dueno) << 8;
			if (marcas.TryGetValue(clave, out var m))
				return m;
			var img = Image.CreateEmpty(24, 24, false, Image.Format.Rgba8);
			sprites.Componer(img, PutMap.MarcaTerritorio + bordes, 12, 12);
			var c = Tintes.ColorDe(colorDe(dueno));
			for (var y = 0; y < 24; y++)
				for (var x = 0; x < 24; x++)
				{
					var p = img.GetPixel(x, y);
					if (p.R < 0.004f && Math.Abs(p.G - p.B) < 0.004f && p.G > 0)
						img.SetPixel(x, y, new Color(c.R * p.G, c.G * p.G, c.B * p.G, p.A));
				}

			return marcas[clave] = img.GetData();
		}

		// las 15 máscaras de lo no explorado (sprites 185–199) compuestas en 24×24 con el ancla en el centro (~FUN_0043eda5)
		byte[][] Mascaras()
		{
			var r = new byte[15][];
			for (var m = 1; m <= 15; m++)
			{
				var img = Image.CreateEmpty(24, 24, false, Image.Format.Rgba8);
				sprites.Componer(img, PutFog.MascaraNiebla + m, 12, 12);
				r[m - 1] = img.GetData();
			}

			return r;
		}

		public override void _Process(double delta)
		{
			var cam = Camara?.Invoke() ?? Vector2I.Zero;
			perspectiva.Recorrer(cam.X, cam.Y, ancho, alto, (px, py, cx, cy, tx, ty) =>
			{
				if (cx < 0 || py >= ph - 24)
					return;
				var o = (px + py * pw) * 4;
				var marca = territorio == null ? null : Marca(territorio(cx, cy));
				if (marca != null && marca[(tx + ty * 24) * 4 + 3] > 0)
				{
					Array.Copy(marca, (tx + ty * 24) * 4, pixeles, o, 4);
					return;
				}

				var t = celda(cx, cy) & 0xff;
				var a = ((t / 16 * 25 + ty) * atlasAncho + t % 16 * 25 + tx) * 4;
				Array.Copy(tilesRgba, a, pixeles, o, 4);
			});
			nieblas ??= Mascaras();
			perspectiva.Niebla(cam.X, cam.Y, ancho, alto, pw, 0, pw - 1, celda, (px, py, m, mx, my) =>
			{
				// el exe lee la máscara de corrido (puede pasar a la fila siguiente)
				var k = my * 24 + mx;
				if (k >= 576 || nieblas[m - 1][k * 4 + 3] == 0)
					return;
				Array.Copy(nieblas[m - 1], k * 4, pixeles, (px + py * pw) * 4, 4);
			});
			imagen.SetData(pw, ph - 24, false, Image.Format.Rgba8, pixeles);
			textura.Update(imagen);
		}
	}
}
