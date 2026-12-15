using System;
using System.Collections.Generic;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Los proyectiles en vuelo (Motor: Partida.Proyectiles) en la lista de dibujo de cada cuadro: cuerpo y estela de presentacion/Vista/VistaProyectil
	/// en la capa del proyectil y la sombra en vuelo (capa 3); el contador de la estela (+0x22, lo avanza el dibujo) vive aquí por disparo.</summary>
	public sealed class Proyectiles
	{
		readonly IReadOnlyList<Motor.Partida.Disparo> lista;
		readonly Banco sprites;
		readonly Objetos objetos;
		readonly Dictionary<Motor.Partida.Disparo, int> contadores = new();
		static readonly Color Sombra = new(0, 0, 0, 0.5f);

		public Proyectiles(IReadOnlyList<Motor.Partida.Disparo> lista, Banco sprites, Objetos objetos) =>
			(this.lista, this.sprites, this.objetos) = (lista, sprites, objetos);

		static (int, int) SombraEn(Logica.Unidades.Proyectil p)
		{
			var z = (short)p.Alt + (short)p.Altura;
			return (p.X + z / 3, p.Y + z + z / 3);
		}

		/// <summary>FUN_00445787: cada cuadro cada proyectil de la lista entra a su capa de dibujo (vslot 0x14).</summary>
		public void Encolar(Func<Vector2, Vector2> cerca)
		{
			var vivos = new HashSet<Motor.Partida.Disparo>(lista);
			foreach (var d in new List<Motor.Partida.Disparo>(contadores.Keys))
				if (!vivos.Contains(d))
					contadores.Remove(d);
			foreach (var d in lista)
			{
				var p = d.P;
				var c = cerca(new Vector2(p.X, p.Y));
				contadores.TryGetValue(d, out var cont);
				// NOTA DEL REMAKE: el color +0x1d del proyectil no lo escribe nadie en el exe (memoria de operator_new): 0
				var piezas = VistaProyectil.Piezas(p.Sprite, p.Cuadro, (int)c.X, (int)c.Y, 0, p.Rumbo, p.Sprite2, cont, p.Escalon,
					p.EstelaX, p.EstelaY, p.EstelaZ, out var sig);
				contadores[d] = sig;
				var (sombra, _) = VistaProyectil.Alta((p.A.Banderas & 0x10) != 0, p.Sprite, p.Cuadro, (int)c.X, (int)c.Y, p.Alt, p.Altura);
				if (sombra is { } so)   // la sombra en vuelo (VistaProyectil.Alta): capa 3, negro al 50 %
				{
					var (sx, sy) = SombraEn(p);
					objetos.Agregar(sprites, so.Frame, so.X, so.Y, 3, (int)cerca(new Vector2(sx, sy)).Y, null, Sombra);
				}

				foreach (var q in piezas)
					objetos.Agregar(sprites, q.Frame, q.X, q.Y, p.Capa, (int)c.Y, Tintes.De(q.Color));
			}
		}
	}
}
