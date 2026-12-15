using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Una primitiva de dibujo en px de mundo: Horizontal (x1, y, x2), Vertical (x, y1, y2), Linea (x1, y1, x2, y2), Relleno
	/// (x1, y1, x2, y2: rectángulo lleno) o Texto (x, y: centro) en el color <see cref="Color"/> (de jugador; −1 blanco DAT_004d3988, −2
	/// rojo DAT_004d3fc8) y tono <see cref="Tono"/> de su rampa. Recorte (x1, y1, x2, y2) fija el rectángulo de recorte y FinRecorte lo
	/// devuelve a la pantalla entera; Alineacion (A) y Fuente (A) son FUN_0041dbae y FUN_0041db5a.</summary>
	public enum Trazo { Horizontal, Vertical, Linea, Relleno, Texto, Recorte, FinRecorte, Alineacion, Fuente }

	public readonly record struct Primitiva(Trazo Trazo, int A, int B, int C, int D, int Color, int Tono, string Texto = null);

	/// <summary>Capa DrawPath (lista de dibujo 5): la ruta del grupo del objeto seleccionado del jugador local (~FUN_0040f367 la crea con la
	/// ruta +0x88 y la celda +0x82 del grupo y el color del dueño).</summary>
	public static class DrawPath
	{
		public const int Capa = 5;
		public const int Tono = 10;   // FUN_0046bb72(color, 10)

		/// <summary>Vslot 0x18 (FUN_0040f63e): recuadro de 14×14 en el centro de la celda destino (FUN_0041fae1: líneas de arriba, abajo,
		/// izquierda y derecha) y la ruta (<see cref="Ruta"/>). Celdas x | y &lt;&lt; 8. Cada centro pasa por <paramref name="proyectar"/>
		/// (FUN_0047adbf → FUN_0047acb2: la envoltura hacia la cámara y la vista; nulo = px de mundo).</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_0040f5f5 (lo que guarda el constructor: ruta, destino y color)
		public static List<Primitiva> Dibujar(int destino, IReadOnlyList<int> ruta, int color, int anchoMundo, int altoMundo,
			System.Func<int, int, (int X, int Y)> proyectar = null)
		{
			var salida = new List<Primitiva>();
			Recuadro(salida, Centro(destino, proyectar), color);
			if (ruta.Count > 0)
				salida.AddRange(Ruta(ruta, color, anchoMundo, altoMundo, proyectar));
			return salida;
		}

		/// <summary>FUN_0045adb5 (la usan DrawPath y la unidad seleccionada, FUN_0042ca27): recuadro en el primer punto y, por cada
		/// punto siguiente, la línea desde el anterior (solo si |dx| &lt; la mitad del ancho del mundo y |dy| &lt; la mitad del alto,
		/// DAT_004c983c/DAT_004c9830, medidas ya proyectadas), un relleno de 10×10 y su número (1, 2…, "%i") en la fuente 1 blanca
		/// centrado.</summary>
		public static List<Primitiva> Ruta(IReadOnlyList<int> ruta, int color, int anchoMundo, int altoMundo,
			System.Func<int, int, (int X, int Y)> proyectar = null)
		{
			var salida = new List<Primitiva>();
			const int c = PutMap.Celda;
			var ant = Centro(ruta[0], proyectar);
			Recuadro(salida, ant, color);
			for (var i = 1; i < ruta.Count; i++)
			{
				var p = Centro(ruta[i], proyectar);
				if (System.Math.Abs(p.X - ant.X) < anchoMundo * c / 2 && System.Math.Abs(p.Y - ant.Y) < altoMundo * c / 2)
					salida.Add(new Primitiva(Trazo.Linea, ant.X, ant.Y, p.X, p.Y, color, Tono));
				salida.Add(new Primitiva(Trazo.Relleno, p.X - 5, p.Y - 5, p.X + 4, p.Y + 4, color, Tono));
				salida.Add(new Primitiva(Trazo.Texto, p.X, p.Y, 0, 0, -1, 0, i.ToString()));
				ant = p;
			}

			return salida;
		}

		static (int X, int Y) Centro(int celda, System.Func<int, int, (int X, int Y)> proyectar)
		{
			const int c = PutMap.Celda;
			int x = (celda & 0xff) * c + c / 2, y = (celda >> 8 & 0xff) * c + c / 2;
			if (proyectar == null)
				return (x, y);
			var p = proyectar(x, y);
			return ((short)p.X, (short)p.Y);
		}

		static void Recuadro(List<Primitiva> salida, (int X, int Y) p, int color)
		{
			salida.Add(new Primitiva(Trazo.Horizontal, p.X - 7, p.Y - 7, p.X + 6, 0, color, Tono));
			salida.Add(new Primitiva(Trazo.Horizontal, p.X - 7, p.Y + 6, p.X + 6, 0, color, Tono));
			salida.Add(new Primitiva(Trazo.Vertical, p.X - 7, p.Y - 6, p.Y + 5, 0, color, Tono));
			salida.Add(new Primitiva(Trazo.Vertical, p.X + 6, p.Y - 6, p.Y + 5, 0, color, Tono));
		}
	}
}
