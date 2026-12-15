using System.Collections.Generic;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Indicadores de selección (presentacion/Vista/Seleccion, DeviceFocus) en coordenadas de mundo, capa 5: el marco 2379/2380 en
	/// el color del dueño y las barras/rayas como rectángulos rellenos.</summary>
	public partial class CapaSeleccion : Node2D
	{
		static readonly Dictionary<ColorSeleccion, Color> Colores = new()
		{
			[ColorSeleccion.Verde] = Color.Color8(0, 0xff, 0), [ColorSeleccion.Rojo] = Color.Color8(0xff, 0, 0),
			[ColorSeleccion.Azul] = Color.Color8(0x40, 0x98, 0xff), [ColorSeleccion.Amarillo] = Color.Color8(0xff, 0xff, 0x40),
			[ColorSeleccion.Blanco] = Color.Color8(0xff, 0xff, 0xff),
		};

		readonly Banco sprites;
		readonly List<(Rect2 R, Color C)> rects = new();

		public CapaSeleccion(Banco sprites)
		{
			this.sprites = sprites;
			ZIndex = Seleccion.Capa;
		}

		/// <summary>Un indicador (principal o secundario) con su umbral de reparación y la opción DAT_004d4b5e.</summary>
		public void Agregar(Enfoque e, bool principal, bool siempre, int umbral, System.Func<int, int> colorDe)
		{
			Seleccion.Dibujar(e, principal, siempre, umbral,
				(f, x, y, color) =>
				{
					// el marco primero y las barras encima, como el exe (el _Draw del nodo va antes que sus hijos)
					var marco = sprites.Sprite(f, x, y, Tintes.De(colorDe(color)));
					marco.ShowBehindParent = true;
					AddChild(marco);
				},
				(x0, y0, x1, y1, c) => rects.Add((new Rect2(x0, y0, x1 - x0 + 1, y1 - y0 + 1), Colores[c])));
			QueueRedraw();
		}

		/// <summary>La selección del edificio enfocado (BuildingFocus): esquinas, corazón y barra de vida en su color.</summary>
		public void AgregarEdificio(int x, int y, int tipo, int vida, int dueno, System.Func<int, int> colorDe)
		{
			Seleccion.Edificio(x, y, Motor.Datos.Edificios.Huella[tipo], 1f, vida, Motor.Datos.Edificios.VidaMax[tipo], dueno,
				(f, px, py, color) =>
				{
					var s = sprites.Sprite(f, px, py, Tintes.De(colorDe(color)));
					s.ShowBehindParent = true;
					AddChild(s);
				},
				(x0, y0, x1, y1, c) => rects.Add((new Rect2(x0, y0, x1 - x0 + 1, y1 - y0 + 1), Colores[c])));
			QueueRedraw();
		}

		/// <summary>Quita los indicadores del cuadro anterior (el exe los crea en cada dibujo de la unidad y los suelta al vaciar la capa).</summary>
		public void Limpiar()
		{
			foreach (var h in GetChildren())
				h.QueueFree();
			rects.Clear();
			QueueRedraw();
		}

		public override void _Draw()
		{
			foreach (var (r, c) in rects)
				DrawRect(r, c);
		}
	}
}
