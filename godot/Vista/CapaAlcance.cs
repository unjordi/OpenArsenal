using System.Collections.Generic;
using System.IO;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Cuadro del alcance del arma de una unidad (presentacion/Vista/Alcance, FUN_0041844f) en coordenadas de mundo: líneas rojas
	/// de 3 px y el nombre del arma (messages.eng, un renglón por id) en la esquina de arriba a la derecha.</summary>
	public partial class CapaAlcance : Node2D
	{
		static readonly Color Rojo = Color.Color8(0xff, 0, 0);
		readonly List<(Vector2 A, Vector2 B)> lineas = new();

		public CapaAlcance() => ZIndex = 5;

		/// <summary>El id del nombre que lee el exe (u16 en 0x4bc3c0 + arma·0x1e) es el +0x1c del registro ANTERIOR de la tabla de armas
		/// (Datos.Armas.Registro[arma − 1], bytes 28–29), usado como renglón base 0 de messages.eng.</summary>
		public static int TextoDeArma(int arma) =>
			arma == 0 ? 0 : Motor.Datos.Armas.Registro[arma - 1][28] | Motor.Datos.Armas.Registro[arma - 1][29] << 8;

		public void Limpiar()
		{
			lineas.Clear();
			foreach (var hijo in GetChildren())
				hijo.QueueFree();
			QueueRedraw();
		}

		public void Mostrar(int x, int y, int arma, string[] textos)
		{
			lineas.Clear();
			foreach (var hijo in GetChildren())
				hijo.QueueFree();
			Alcance.Dibujar(x, y, arma, Motor.Datos.Armas.Alcance[arma], TextoDeArma(arma), (px, py) => (px, py),
				(x0, y0, x1, y1) => lineas.Add((new Vector2(x0, y0), new Vector2(x1, y1))),
				(tx, ty, id) =>
				{
					var t = new TextoVista(Alcance.Fuente, Alcance.Alineacion) { Position = new Vector2(tx, ty) };
					t.Poner(id < textos.Length ? textos[id] : "", Rojo);
					AddChild(t);
				});
			QueueRedraw();
		}

		public override void _Draw()
		{
			foreach (var (a, b) in lineas)
				DrawLine(a, b, Rojo, Alcance.Ancho);
		}
	}
}
