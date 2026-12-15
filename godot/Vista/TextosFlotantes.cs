using System;
using System.Collections.Generic;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Los textos flotantes de los puntos en la partida: cada evento del local con posición (Partida.TextosPuntos, ~FUN_004628d2) crea
	/// un <see cref="TextoFlotante"/> que la raíz dibuja cada cuadro y quita al marcarse. Se dibujan en coordenadas del mundo: proyectar = la
	/// copia del toroide más cercana a la cámara; la vista = lo que ve la cámara.</summary>
	public partial class TextosFlotantes : Node2D, IVistaFlotante
	{
		readonly Func<Vector2, Vector2> cerca;
		readonly Func<Rect2> visto;
		readonly List<TextoFlotante> vivos = new();
		readonly Interfaz ui;
		Rect2 rect;
		/// <summary>Los primeros 8 eventos flotantes creados (x, y, puntos, tick), para la línea de la captura.</summary>
		public readonly List<(int X, int Y, int Puntos, int Tick)> Creados = new();
		int ticks;

		public int MundoAncho { get; }
		public int MundoAlto { get; }
		public bool Pulso { get; private set; }
		public short Izq => (short)rect.Position.X;
		public short Arriba => (short)rect.Position.Y;
		public short Der => (short)(rect.End.X - 1);
		public short Abajo => (short)(rect.End.Y - 1);

		public TextosFlotantes(int mundoAncho, int mundoAlto, Func<Vector2, Vector2> cerca, Func<Rect2> visto)
		{
			(MundoAncho, MundoAlto, this.cerca, this.visto) = (mundoAncho, mundoAlto, cerca, visto);
			ZIndex = 50;
			ui = new Interfaz { Fuentes = PintorGodot.Fuentes, Animar = false };
			ui.SembrarColores();   // FUN_0045a7cf: colores de la interfaz y el arcoíris de las fichas
		}

		public (short X, short Y) Proyectar(short x, short y)
		{
			var c = cerca(new Vector2(x, y));
			return ((short)c.X, (short)c.Y);
		}

		/// <summary>Tras cada tick: los eventos flotantes del tick (FUN_00462a22 con vida 0x4b) y el pulso para el siguiente cuadro.</summary>
		public void TrasTick(IEnumerable<Motor.Partida.TextoPuntos> textos)
		{
			foreach (var t in textos)
				if (t.Flotante)
				{
					if (Creados.Count < 8)
						Creados.Add((t.Posicion & 0xffff, t.Posicion >> 16, t.Puntos, ticks));
					vivos.Add(new TextoFlotante(ui, this, t.Puntos, t.Base, (byte)t.Nivel, 0x4b, (short)(t.Posicion & 0xffff), (short)(t.Posicion >> 16)));
				}
			Pulso = true;
			ticks++;
		}

		/// <summary>Los rótulos de los portaaviones del jugador local de este cuadro (x, y en el mundo, texto): <see cref="VistaUnidad.RotuloPortaaviones"/>.</summary>
		public readonly List<(int X, int Y, string Texto)> Rotulos = new();

		/// <summary>Las etiquetas de los grupos de control de este cuadro (x, y en el mundo, texto, color): el número de cada miembro y el nombre de la guía
		/// (<see cref="VistaUnidad.Etiqueta"/>).</summary>
		public readonly List<(int X, int Y, string Texto, uint Color)> Etiquetas = new();

		public override void _Process(double delta) => QueueRedraw();

		/// <summary>Los vivos (rectángulo, vida y texto) y la vista, para la línea de la captura.</summary>
		public string Estado() => $"vista {rect} · " + string.Join(" ", vivos.ConvertAll(t => $"[{t.X0},{t.Y0},{t.X1},{t.Y1} v{t.Vida} {System.Text.Encoding.Latin1.GetString(t.Cadena)}]"));

		public override void _Draw()
		{
			rect = visto();
			ui.Recorte = new Interfaz.Rect { X0 = Izq, Y0 = Arriba, X1 = Der, Y1 = Abajo };   // el pintor recorta a la vista (en el mundo)
			var p = new PintorGodot(this, ui);
			foreach (var t in vivos)
				t.Dibujar(p);
			foreach (var (x, y, texto) in Rotulos)
				new Text(ui, (short)x, (short)y, texto, ui.Blanco, 9, 6, 5).Dibujar(p);   // FUN_00468fb8(x + 12, y − 12, texto, blanco, 9, 6, capa 5)
			foreach (var (x, y, texto, color) in Etiquetas)
				new Text(ui, (short)x, (short)y, texto, color, 0xf, 1, 5).Dibujar(p);   // FUN_00468fb8(x, y, texto, color del dueño, 0xf, 1, capa 5)
			Capas.Vaciar(ui);
			vivos.RemoveAll(t => (t.Estado & 1) != 0);
			Pulso = false;
		}
	}
}
