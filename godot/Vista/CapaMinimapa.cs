using System;
using System.Collections.Generic;
using Godot;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Capa PutMiniMap (presentacion/Vista/Minimapa, lista de dibujo 7) en pantalla: un píxel por celda en la imagen del
	/// minimapa, que <see cref="Minimapa.Cuadro"/> refresca de a dos filas por cuadro; encima el marco gris y el rectángulo blanco de la
	/// vista. Colores: tile = .mmp del clima, rampa = gamepal[rampa del color + tono], grises 0x20/0x40, negro.</summary>
	public partial class CapaMinimapa : Node2D, IPintor
	{
		readonly int ancho, alto;
		readonly Func<int, int, int> palabra, territorio, ocupante;
		readonly Func<int, int> colorDe;
		readonly Minimapa.Marco marco;
		readonly Image imagen, tiles, paleta;
		readonly ImageTexture textura;
		readonly List<(bool H, int A, int B, int C, uint Color)> lineas = new();
		int contador;

		public Func<(int X0, int Y0, int X1, int Y1)> Camara;
		/// <summary>DAT_004d35ff: 1 o 4 lo ocultan, 2 = modo radar (bandas en gris).</summary>
		public Func<int> Opciones;
		Sprite2D vista;

		/// <summary>DAT_004ca494 = 0: el siguiente cuadro repinta desde la primera fila.</summary>
		public void DesdeArriba() => contador = 0;

		public CapaMinimapa(int ancho, int alto, int clima, Minimapa.Marco marco, Func<int, int, int> palabra, Func<int, int, int> territorio,
			Func<int, int, int> ocupante, Func<int, int> colorDe)
		{
			(this.ancho, this.alto, this.marco, this.palabra, this.territorio, this.ocupante, this.colorDe) =
				(ancho, alto, marco, palabra, territorio, ocupante, colorDe);
			ZIndex = 7;   // FUN_0041f3c6: el objeto del minimapa entra a la lista de dibujo 7 (FUN_00468e5d)
			// FUN_00443d64: la tabla de colores de los tiles del clima (el .mmp, o la paleta del clima si no está) y FUN_00443c87 con FUN_00443bf7 y FUN_00443c45
			// (de 256 colores a la profundidad de la pantalla): el exportador deja el .mmp en color de 32 bits y Godot no convierte nada
			tiles = Image.LoadFromFile(Datos.Originales($"minimapa-{clima}.png"));
			paleta = Image.LoadFromFile(Datos.Originales("paleta-juego.png"));
			imagen = Image.CreateEmpty(ancho, alto, false, Image.Format.Rgba8);
			for (var f = 0; f < alto; f++)
				Fila(f);
			textura = ImageTexture.CreateFromImage(imagen);
			AddChild(vista = new Sprite2D { Texture = textura, Centered = false, ShowBehindParent = true, Position = new Vector2(marco.X0, marco.Y0), TextureFilter = TextureFilterEnum.Nearest });
		}

		Color ColorDe(PixelMinimapa p) => p.Tipo switch
		{
			ColorMinimapa.Tile => tiles.GetPixel(p.Valor, 0),
			ColorMinimapa.Rampa => Tintes.ColorNivel(colorDe(p.Valor), p.Tono * 2),   // FUN_0046bb72 a 32 bits: campspal[0x20 · modo + 2 · tono]
			ColorMinimapa.Gris20 => Color.Color8(0x20, 0x20, 0x20),
			ColorMinimapa.Gris40 => Color.Color8(0x40, 0x40, 0x40),
			_ => Colors.Black,
		};

		void Fila(int f)
		{
			if (f < 0 || f >= alto)
				return;
			var fila = Minimapa.Fila(f, ancho, alto, palabra, territorio, ocupante, Opciones?.Invoke() ?? 0, marco.DespX, marco.DespY);
			for (var x = 0; x < ancho; x++)
				imagen.SetPixel(x, f, ColorDe(fila[x]));
		}

		public override void _Process(double delta)
		{
			lineas.Clear();
			var (cx0, cy0, cx1, cy1) = Camara?.Invoke() ?? (0, 0, 0, 0);
			var op = Opciones?.Invoke() ?? 0;
			vista.Visible = Minimapa.Visible(op);
			contador = Minimapa.Cuadro(contador, op, ancho, alto, marco, cx0, cy0, cx1, cy1, 0x808080, 0xffffff, Fila,
				(_, _, _, _) => textura.Update(imagen), this);
			QueueRedraw();
		}

		public override void _Draw()
		{
			foreach (var (h, a, b, c, color) in lineas)
			{
				var col = Color.Color8((byte)(color >> 16), (byte)(color >> 8), (byte)color);
				if (h)
					DrawRect(new Rect2(a, b, c - a + 1, 1), col);
				else
					DrawRect(new Rect2(a, b, 1, c - b + 1), col);
			}
		}

		public void Horizontal(int x0, int y, int x1, uint color) => lineas.Add((true, x0, y, x1, color));
		public void Vertical(int x, int y0, int y1, uint color) => lineas.Add((false, x, y0, y1, color));
		/// <summary>El minimapa (Minimapa.Cuadro, FUN_0044448b) solo traza líneas; lo demás del pintor no se usa.</summary>
		public void Rectangulo(int x0, int y0, int x1, int y1, uint color) { }
		public void Restaurar(int x0, int y0, int x1, int y1) { }
		public void Texto(int x, int y, string texto, byte fuente, uint color, byte modo) { }
		public void TextoBoton(int x, int y, string texto, uint color, byte modo, byte fuente) { }
		public void Sprite(int indice, int x, int y, byte modo) { }
		public void TextoContorno(int x, int y, string texto, uint color, byte modo, byte fuente, uint contorno) { }
		public void TextoAlineado(int x, int y, string texto, uint color, byte alineacion, byte fuente) { }
		public void TextoSombra(int x, int y, string texto, uint color, byte modo, byte fuente, uint sombra) { }
		public void TextoMultilinea(int x, int y, int ancho, string texto, byte fuente, uint color, byte alineacion, bool cursor) { }
		public void SpriteRaton(int cuadro, int x, int y, byte modo) { }
	}
}
