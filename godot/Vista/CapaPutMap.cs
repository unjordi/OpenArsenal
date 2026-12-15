using System;
using System.Collections.Generic;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Capa PutMap (presentacion/Vista/PutMap): el tile de cada celda (byte bajo de la rejilla del mapa) y encima la marca de
	/// territorio 392 + bordes en el color del dueño. Las marcas caben en su celda (±11 px del centro), así que una capa de tiles y una de
	/// marcas encima dan lo mismo que el orden celda a celda del exe. <see cref="Actualizar"/> rehace la marca de una celda (al cambiar
	/// el territorio).</summary>
	public partial class CapaPutMap : Node2D
	{
		readonly int ancho, alto;
		readonly Func<int, int, int> celda, territorio;
		readonly Func<int, int> colorDe;
		readonly Banco sprites;
		readonly Dictionary<int, Sprite2D> marcas = new();
		readonly List<Dibujo> buffer = new();
		readonly TileMapLayer baldosas;

		public CapaPutMap(int ancho, int alto, int clima, Func<int, int, int> celda, Func<int, int, int> territorio, Banco sprites,
			Func<int, int> colorDe)
		{
			(this.ancho, this.alto, this.celda, this.territorio, this.sprites, this.colorDe) = (ancho, alto, celda, territorio, sprites, colorDe);
			// FUN_0043f202 (cargar los «medias» del clima): las 256 celdas de 24 × 24 de la hoja del terreno, cada 25 px (con 1 de separación); FUN_0043f317 lista las hojas
			// de terreno del .adf (los climas 0_irland, 1_winter y 2_sahara: Importador.Climas)
			var atlas = new TileSetAtlasSource
			{
				Texture = Banco.Textura(Datos.Originales($"terreno-{clima}.png")),
				TextureRegionSize = new Vector2I(PutMap.Celda, PutMap.Celda),
				Separation = new Vector2I(1, 1),
			};
			for (var t = 0; t < 16 * 16; t++)
				atlas.CreateTile(new Vector2I(t % 16, t / 16));
			var tiles = new TileSet { TileSize = new Vector2I(PutMap.Celda, PutMap.Celda) };
			tiles.AddSource(atlas, 0);
			// FUN_0043eb84 (vslot 0x28 de PutMap): el exe recorre las celdas de la vista y dibuja cada una con FUN_0043eac8 (PutMap.DibujarCelda);
			// aquí se pone cada celda del mapa en la TileMapLayer y Godot recorta lo que cae fuera de la vista.
			var capa = baldosas = new TileMapLayer { TileSet = tiles };
			for (var y = 0; y < alto; y++)
				for (var x = 0; x < ancho; x++)
				{
					buffer.Clear();
					PutMap.DibujarCelda(buffer, ancho, alto, celda, NingunTerritorio, x, y, x * PutMap.Celda, y * PutMap.Celda);
					capa.SetCell(new Vector2I(x, y), 0, new Vector2I(buffer[0].Indice % 16, buffer[0].Indice / 16));
				}

			AddChild(capa);
			if (territorio == null)
				return;
			for (var y = 0; y < alto; y++)
				for (var x = 0; x < ancho; x++)
					Actualizar(x, y);
		}

		static int NingunTerritorio(int x, int y) => 0;

		/// <summary>Rehace todas las marcas de territorio (al cambiar los colores de los campamentos).</summary>
		public void RefrescarMarcas()
		{
			if (territorio == null)
				return;
			for (var y = 0; y < alto; y++)
				for (var x = 0; x < ancho; x++)
					Actualizar(x, y);
		}

		/// <summary>La baldosa de la celda cambió (el editor, FUN_00430dd9): se vuelve a leer de la rejilla.</summary>
		public void RefrescarCelda(int x, int y)
		{
			buffer.Clear();
			PutMap.DibujarCelda(buffer, ancho, alto, celda, territorio ?? NingunTerritorio, x, y, x * PutMap.Celda, y * PutMap.Celda);
			baldosas.SetCell(new Vector2I(x, y), 0, new Vector2I(buffer[0].Indice % 16, buffer[0].Indice / 16));
			if (territorio != null)
				Actualizar(x, y);
		}

		public void Actualizar(int x, int y)
		{
			buffer.Clear();
			PutMap.DibujarCelda(buffer, ancho, alto, celda, territorio, x, y, x * PutMap.Celda, y * PutMap.Celda);
			var k = x + y * ancho;
			marcas.TryGetValue(k, out var s);
			if (buffer.Count < 2)
			{
				if (s != null)
					s.Visible = false;
				return;
			}

			var m = buffer[1];
			if (s == null)
			{
				marcas[k] = s = sprites.Sprite(m.Indice, m.X, m.Y, Tintes.De(colorDe(m.Dueno)));
				AddChild(s);
			}
			else
			{
				sprites.Poner(s, m.Indice, m.X, m.Y);
				s.Material = Tintes.De(colorDe(m.Dueno));
			}

			s.Visible = true;
		}
	}
}
