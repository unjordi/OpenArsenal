using System.Collections.Generic;
using Godot;
using OpenArsenal.Presentacion.Vista;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La lista de dibujo de la vista, como el exe: en cada cuadro cada objeto de las listas del Motor encola sus piezas (FUN_0046fada) y al
	/// terminar se dibujan en el orden de presentacion/Vista/OrdenDeDibujo (capa, y del ancla en pantalla, orden de llegada) y la lista se vacía.
	/// FUN_0041c247 corre FUN_0041c208 sobre cada una de las listas de objetos (vslot 0x14 de los que no están ocultos: +0xc &amp; 0x84) y FUN_00445787 sobre la de proyectiles
	/// (Proyectiles.Encolar). Nada queda registrado de un cuadro al siguiente: lo que nace, muere o cambia se ve en el cuadro siguiente sin avisar a nadie. Los sprites
	/// son un pool que se reasigna cada cuadro; lo que sobra se oculta.</summary>
	public partial class Objetos : Node2D
	{
		struct Pieza
		{
			public Banco Banco;
			public int Frame, X, Y;
			public Material Material;
			public Color Modulado;
		}

		readonly List<Pieza> piezas = new();
		readonly List<(int Capa, int Y)> claves = new();
		readonly List<Sprite2D> pool = new();

		/// <summary>Empieza el cuadro: la lista vacía.</summary>
		public void Empezar()
		{
			piezas.Clear();
			claves.Clear();
		}

		/// <summary>Encola una pieza: el frame de <paramref name="banco"/> con su hotspot en (x, y) de pantalla del mundo (ya en la copia del toroide
		/// que se ve), en su <paramref name="capa"/>, ordenada por la y de su ancla (<paramref name="anclaY"/>, también en la copia que se ve). Con
		/// <paramref name="modulado"/> (negro al 50 %) la pieza es una sombra: el dibujo de PTR_FUN_004c4b74 (FUN_0046d910 a 8 bits, FUN_0046de4e a 32 con sus filas
		/// FUN_0046def4 y FUN_0046df5c; a 24 FUN_0046dcae con FUN_0046dd57 y FUN_0046ddc4) deja cada canal de lo que hay debajo a la mitad donde el sprite es opaco.
		/// Un frame fuera del banco no se encola.</summary>
		public void Agregar(Banco banco, int frame, int x, int y, int capa, int anclaY, Material material = null, Color? modulado = null)
		{
			if (banco == null || frame < 0 || frame >= banco.Cantidad)
				return;
			piezas.Add(new Pieza { Banco = banco, Frame = frame, X = x, Y = y, Material = material, Modulado = modulado ?? Colors.White });
			claves.Add((capa, anclaY));
		}

		/// <summary>Termina el cuadro: asigna el pool en el orden de dibujo del exe y oculta lo que sobra.</summary>
		public void Terminar()
		{
			var orden = OrdenDeDibujo.Ordenar(claves);
			for (var i = 0; i < orden.Count; i++)
			{
				if (i == pool.Count)
				{
					var nuevo = new Sprite2D { RegionEnabled = true, Centered = false };
					AddChild(nuevo);
					pool.Add(nuevo);
				}

				var p = piezas[orden[i]];
				var s = pool[i];
				p.Banco.Asignar(s, p.Frame, p.X, p.Y);
				s.ZIndex = claves[orden[i]].Capa;
				if (s.Material != p.Material)
					s.Material = p.Material;
				s.Modulate = p.Modulado;
				s.Visible = true;
			}

			for (var i = orden.Count; i < pool.Count; i++)
				pool[i].Visible = false;
		}
	}
}
