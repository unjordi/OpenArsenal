using System;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Capa PutBuildShape (presentacion/Vista/PutBuildShape, lista de dibujo 6): la huella del edificio a colocar en verde o rojo, y el
	/// sprite 362 sin finanzas. A 256 colores (configuración +0x94 = 1) cada celda es una trama de tablero (un píxel sí y uno no, alternando por
	/// fila: la máscara DAT_004c91e4, FUN_0045826d); a 16, 24 y 32 bits cada píxel es el promedio del fondo y el color (FUN_004586f7,
	/// FUN_00458aa9: (fondo + color) &gt;&gt; 1).</summary>
	public partial class CapaHuella : Node2D
	{
		// la trama va por píxel del juego (coordenadas locales del rectángulo, que empieza en múltiplo de 24), no de pantalla
		const string Tablero = @"shader_type canvas_item;
varying vec2 local;
void vertex() { local = VERTEX; }
void fragment() {
	ivec2 p = ivec2(floor(local));
	if (((p.x + p.y) & 1) != 0) discard;
}";
		readonly Banco sprites;
		readonly ShaderMaterial trama = new() { Shader = new Shader { Code = Tablero } };

		public CapaHuella(Banco sprites)
		{
			this.sprites = sprites;
			ZIndex = PutBuildShape.Capa;   // FUN_00458d4a
		}

		/// <summary>FUN_00458d4a (el objeto PutBuildShape entra a la lista de dibujo 6: el <c>ZIndex</c>). Cada trama es el rectángulo de la celda que el exe rellena con la
		/// máscara de tablero y el color (FUN_0045826d a 8 bits, FUN_00458551 a 16, FUN_00458751 a 24 y FUN_00458924 a 32): las coordenadas son las del mundo (la
		/// conversión de FUN_00458406 a pantalla y su envoltura la hacen la copia del mundo en que se pone la capa y Godot) y el recorte lo hace Godot.</summary>
		public void Mostrar(int n, int x, int y, uint finanzas, uint costo, Func<int, int, bool> valida)
		{
			foreach (var h in GetChildren())
				h.QueueFree();
			var (tramas, sprs) = PutBuildShape.Dibujar(n, x, y, finanzas, costo, false, true, valida);
			var tablero = Juego.ConfiguracionJuego.Actual.Bytes[0x94] == 1;   // FUN_00458af2 elige el relleno por la profundidad de color
			foreach (var t in tramas)
			{
				var color = Color.FromHtml($"{t.Color:x6}");
				AddChild(new ColorRect
				{
					Position = new Vector2(t.X, t.Y), Size = new Vector2(t.Ancho, t.Alto), Material = tablero ? trama : null,
					Color = tablero ? color : color with { A = 0.5f }, MouseFilter = Control.MouseFilterEnum.Ignore,
				});
			}
			foreach (var s in sprs)
				AddChild(sprites.Sprite(s.Indice, s.X, s.Y, Tintes.De(s.Dueno)));
		}
	}
}
