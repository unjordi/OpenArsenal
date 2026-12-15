using System;
using System.Collections.Generic;
using Godot;
using OpenArsenal.Motor.Unidades;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Las plantas de la partida (presentacion/Vista/Arbol) en la lista de dibujo de cada cuadro: sombra (capa 1, negro al 50 % = cada canal a la
	/// mitad), tronco (capa 2) y copa (capa 3). Sus cuadros son los frames 0–89 del banco del clima (frame − 5852).</summary>
	public sealed class Arboles
	{
		const int PrimerFrameClima = 5852;
		static readonly Color Sombra = new(0, 0, 0, 0.5f);
		readonly Banco clima;
		readonly Objetos objetos;

		public Arboles(Banco clima, Objetos objetos) => (this.clima, this.objetos) = (clima, objetos);

		/// <summary><paramref name="vista"/>: lo que ve la cámara (en el mundo); con ella cada pieza se recorta como FUN_004724e0 (sin la
		/// sombra en la vista no se dibuja nada; sin la copa, tampoco el tronco).</summary>
		public void Encolar(IReadOnlyList<Planta> lista, Func<Vector2, Vector2> cerca, Rect2? vista = null)
		{
			var anclas = new List<Vector2>(lista.Count);
			foreach (var p in lista)
				anclas.Add(cerca(new Vector2(p.Px, p.Py)));
			var plantas = new List<(int X, int Y, int Base, int Cuadro)>(lista.Count);
			for (var i = 0; i < lista.Count; i++)
				plantas.Add(((int)anclas[i].X, (int)anclas[i].Y, lista[i].Base14, lista[i].Cuadro));
			var piezas = vista is { } v
				? Arbol.PiezasDeTodas(plantas, (f, x, y) => EnVista(f, x, y, v))   // FUN_00472832: la lista de plantas de la primera a la última
				: Arbol.PiezasDeTodas(plantas);
			foreach (var (i, q) in piezas)
				objetos.Agregar(clima, q.Frame - PrimerFrameClima, q.X, q.Y, q.Capa, (int)anclas[i].Y, null, q.Sombra ? Sombra : null);
		}

		bool EnVista(int frame, int x, int y, Rect2 v)
		{
			var f = frame - PrimerFrameClima;
			if (f < 0 || f >= clima.Cantidad)
				return false;
			var (w, h, dx, dy) = clima.Cabecera(f);
			return VistaEdificio.EnVista(w, h, dx, dy, (short)x, (short)y, (short)v.Position.X, (short)v.Position.Y, (short)(v.End.X - 1), (short)(v.End.Y - 1));
		}
	}
}
