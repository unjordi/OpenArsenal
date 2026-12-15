using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Widgets;

/// <summary>Un pintor que no dibuja: corre el dibujo de los widgets (que avanza su estado, como en el exe) sin pintar nada.</summary>
internal sealed class PintorNulo : IPintor
{
	public void Horizontal(int x0, int y, int x1, uint c) { }   // pintor nulo: ningún método dibuja (ver el resumen de la clase)
	public void Vertical(int x, int y0, int y1, uint c) { }
	public void Rectangulo(int x0, int y0, int x1, int y1, uint c) { }
	public void Restaurar(int x0, int y0, int x1, int y1) { }
	public void Texto(int x, int y, string t, byte f, uint c, byte m) { }
	public void TextoBoton(int x, int y, string t, uint c, byte m, byte f) { }
	public void Sprite(int i, int x, int y, byte m) { }
	public void TextoSombra(int x, int y, string t, uint c, byte m, byte f, uint k) { }
	public void TextoAlineado(int x, int y, string t, uint c, byte a, byte f) { }
	public void TextoMultilinea(int x, int y, int w, string t, byte f, uint c, byte a, bool k) { }
	public void SpriteRaton(int i, int x, int y, byte m) { }
}
