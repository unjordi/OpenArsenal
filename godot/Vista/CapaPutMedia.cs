using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Capa PutMedia del editor (presentacion/Vista/PutMedia): la baldosa del pincel de terreno bajo el ratón, del atlas de tiles del clima.</summary>
	public partial class CapaPutMedia : Node2D
	{
		readonly Texture2D atlas;
		readonly Sprite2D sprite = new() { Centered = false, Visible = false };

		public CapaPutMedia(int clima)
		{
			atlas = Banco.Textura(Datos.Originales($"terreno-{clima}.png"));
			ZIndex = PutMedia.Capa;
			AddChild(sprite);
		}

		/// <summary>Pone la baldosa <paramref name="baldosa"/> en la celda bajo el ratón (FUN_00474db1); en la vista plana de Godot la proyección es la
		/// identidad en px de mundo.</summary>
		public void Colocar((int X, int Y) celdaDelRaton, byte baldosa)
		{
			var d = PutMedia.Colocar(celdaDelRaton, baldosa, (x, y) => (x, y));
			sprite.Texture = atlas;
			sprite.RegionEnabled = true;
			sprite.RegionRect = new Rect2(d.Indice % 16 * (PutMap.Celda + 1), d.Indice / 16 * (PutMap.Celda + 1), PutMap.Celda, PutMap.Celda);
			sprite.Position = new Vector2(celdaDelRaton.X * PutMap.Celda, celdaDelRaton.Y * PutMap.Celda);
			sprite.Visible = true;
		}
	}
}
