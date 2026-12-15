using System.Collections.Generic;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Capa DrawPath (presentacion/Vista/DrawPath, lista de dibujo 5): recuadros, líneas, rellenos y números de la ruta del grupo. Se dibuja con el
	/// <see cref="PintorGodot"/> (líneas de Bresenham, fuentes y alineación del exe) sobre un recorte propio que fijan y quitan las primitivas Recorte y FinRecorte;
	/// el color de jugador es FUN_0046bb72(color, tono) = campspal[0x20 · color + 2 · tono].</summary>
	public partial class CapaRuta : Node2D
	{
		List<Primitiva> primitivas = new();
		readonly Interfaz recorte = new();

		public CapaRuta() => ZIndex = DrawPath.Capa;

		public void Mostrar(List<Primitiva> p)
		{
			primitivas = p;
			QueueRedraw();
		}

		static Interfaz.Rect Pantalla => new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = short.MaxValue, Y1 = short.MaxValue };

		public override void _Draw()
		{
			var pintor = new PintorGodot(this, recorte);
			recorte.Recorte = Pantalla;
			byte fuente = 1, alineacion = 0xf;   // FUN_0041dc34(1, blanco, 0xf) de FUN_0045adb5; PutDebug fija los suyos con Alineacion y Fuente
			foreach (var p in primitivas)
			{
				var c = p.Color == -2 ? 0xff0000u : p.Color < 0 ? 0xffffffu : PintorGodot.ColorCamps(p.Color, p.Tono);
				switch (p.Trazo)
				{
					case Trazo.Horizontal: pintor.Horizontal(p.A, p.B, p.C, c); break;
					case Trazo.Vertical: pintor.Vertical(p.A, p.B, p.C, c); break;
					case Trazo.Linea: pintor.Linea(p.A, p.B, p.C, p.D, c); break;
					case Trazo.Relleno: pintor.Rectangulo(p.A, p.B, p.C, p.D, c); break;
					case Trazo.Texto: pintor.TextoAlineado(p.A, p.B, p.Texto, c, alineacion, fuente); break;
					case Trazo.Recorte: recorte.Recorte = new Interfaz.Rect { X0 = p.A, Y0 = p.B, X1 = p.C, Y1 = p.D }; break;
					case Trazo.FinRecorte: recorte.Recorte = Pantalla; break;
					case Trazo.Alineacion: alineacion = (byte)p.A; break;
					case Trazo.Fuente: fuente = (byte)p.A; break;
				}
			}
		}
	}
}
