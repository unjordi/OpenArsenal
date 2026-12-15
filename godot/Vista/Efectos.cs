using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Los efectos (Motor: Partida.EfectosGlobales, DAT_004cadc0; o los de la vista) en la lista de dibujo de cada cuadro: cada uno una pieza de
	/// presentacion/Vista/VistaEfecto en su capa, ordenada por su punto.</summary>
	public sealed class Efectos
	{
		readonly IReadOnlyList<Motor.Efectos.Efecto> lista;
		readonly Banco sprites;
		readonly Objetos objetos;
		readonly Func<int, int> colorDe;
		int encolados;

		public Efectos(IReadOnlyList<Motor.Efectos.Efecto> lista, Banco sprites, Objetos objetos, Func<int, int> colorDe) =>
			(this.lista, this.sprites, this.objetos, this.colorDe) = (lista, sprites, objetos, colorDe);

		/// <summary>Efectos de la lista y cuántos se encolaron en el último cuadro (para el renglón de la captura).</summary>
		public string Cuenta()
		{
			var celdas = string.Join(" ", lista.Take(4).Select(e => $"{e.X / 24},{e.Y / 24}:{e.Tipo}"));
			return $"{lista.Count} ({encolados} visibles; {celdas})";
		}

		public void Encolar(Func<Vector2, Vector2> cerca)
		{
			encolados = 0;
			foreach (var e in lista)
			{
				if (e.Sprite >= sprites.Cantidad)
					continue;
				var p = cerca(new Vector2(e.X, e.Y));
				var pieza = VistaEfecto.Pieza(e.Capa, e.Sprite, (int)p.X, (int)p.Y, e.Dueno);
				objetos.Agregar(sprites, pieza.Frame, pieza.X, pieza.Y, e.Capa, (int)p.Y, Tintes.De(colorDe(pieza.Color)));
				encolados++;
			}
		}
	}
}
