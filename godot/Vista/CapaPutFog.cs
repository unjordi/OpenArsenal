using System;
using System.Collections.Generic;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Capa PutFog (presentacion/Vista/PutFog, lista de dibujo 6: encima de los objetos): la máscara de lo no explorado de cada
	/// celda. Cada máscara 185–199 cabe en su celda (hotspot en el centro), así que se compone una vez en un tile de 24×24 y la capa es
	/// una TileMapLayer. Las máscaras son negras sin píxeles de rampa: el color 6 no cambia el dibujo. <see cref="RefrescarCelda"/> rehace
	/// una celda cuando el Motor le cambia la máscara.</summary>
	public partial class CapaPutFog : Node2D
	{
		readonly int ancho, alto;
		readonly Func<int, int, int> celda;
		readonly TileMapLayer capa;
		readonly int[] ultima;
		readonly List<Dibujo> buffer = new();

		public CapaPutFog(int ancho, int alto, Func<int, int, int> celda, Banco sprites)
		{
			(this.ancho, this.alto, this.celda) = (ancho, alto, celda);
			ZIndex = PutFog.Capa;
			// FUN_0043eda5: el búfer de celdas de la niebla y las 15 máscaras (sprites 185–199 en celdas de 24 × 24, FUN_0046e8fa) que Godot compone una vez en un tile
			const int c = PutMap.Celda;
			var img = Image.CreateEmpty(15 * c, c, false, Image.Format.Rgba8);
			for (var n = 1; n <= 15; n++)
				sprites.Componer(img, PutFog.MascaraNiebla + n, (n - 1) * c + c / 2, c / 2);
			var atlas = new TileSetAtlasSource { Texture = ImageTexture.CreateFromImage(img), TextureRegionSize = new Vector2I(c, c) };
			for (var n = 0; n < 15; n++)
				atlas.CreateTile(new Vector2I(n, 0));
			var tiles = new TileSet { TileSize = new Vector2I(c, c) };
			tiles.AddSource(atlas, 0);
			capa = new TileMapLayer { TileSet = tiles };
			AddChild(capa);
			ultima = new int[ancho * alto];
			Array.Fill(ultima, -1);
			for (var y = 0; y < alto; y++)
				for (var x = 0; x < ancho; x++)
					RefrescarCelda(x, y);
		}

		public void RefrescarCelda(int x, int y)
		{
			var k = x + y * ancho;
			var v = celda(x, y) & 0xf000;
			if (v == ultima[k])
				return;
			ultima[k] = v;
			buffer.Clear();
			PutFog.DibujarCelda(buffer, ancho, alto, celda, x, y, x * PutMap.Celda, y * PutMap.Celda);
			if (buffer.Count == 0)
				capa.EraseCell(new Vector2I(x, y));
			else
				capa.SetCell(new Vector2I(x, y), 0, new Vector2I(buffer[0].Indice - PutFog.MascaraNiebla - 1, 0));
		}
	}
}
