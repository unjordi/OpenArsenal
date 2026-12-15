using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Interfaz;

namespace OpenArsenal.Presentacion.SeleccionDelJugador
{
	/// <summary>Lo que el cursor sobre un objeto lee del mundo: el jugador local, la guerra con un dueño (FUN_00411a22) y las teclas.</summary>
	public interface IContextoCursor
	{
		/// <summary>DAT_004c835c.</summary>
		byte Local { get; }
		/// <summary>FUN_00411a22(dueño, local): hay guerra (bit 1 de la matriz de diplomacia).</summary>
		bool Guerra(int dueno);
		/// <summary>DAT_004c93f8 &amp; 3: Mayúsculas o Control.</summary>
		bool Shift { get; }
	}

	/// <summary>El cursor sobre un objeto (la vslot 0x194 de cada clase del exe): la cadena de piezas de <see cref="Cursores"/> de su clase, con sus conjuntos de tipos.</summary>
	public static class CursorPorClase
	{
		/// <summary>DAT_004c8b90: los tipos de unidad de tierra (0–0x12).</summary>
		public static readonly int[] Tierra = Enumerable.Range(0, 0x13).ToArray();
		/// <summary>DAT_004c8c08: los barcos de guerra (0x13–0x1c) y el 0x2c.</summary>
		public static readonly int[] Mar = Enumerable.Range(0x13, 10).Append(0x2c).ToArray();
		/// <summary>DAT_004c8cb8: los tipos armados.</summary>
		public static readonly int[] Armados = Enumerable.Range(6, 9).Concat(Enumerable.Range(0x15, 0x22)).Where(t => t != 0x28 && t != 0x1d && t != 0x2d).ToArray();

		static HashSet<int> Bits(ulong v)
		{
			var r = new HashSet<int>();
			for (var i = 0; i < 64; i++)
				if ((v >> i & 1) != 0) r.Add(i);
			return r;
		}

		static ulong Mascara(IEnumerable<int> bits)
		{
			ulong r = 0;
			foreach (var b in bits) r |= 1UL << b;
			return r;
		}

		/// <summary>Vslot 0x194 del objeto: ajusta el cursor (de partida 0xb) y las elegidas con las posibles (los tipos de la selección).</summary>
		public static void SobreObjeto(ISeleccionable o, IContextoCursor ctx, ref byte cursor, ulong posibles, ref ulong elegidas)
		{
			var pos = Bits(posibles);
			var ele = Bits(elegidas);
			int c = cursor;
			Cadena(o, ctx, ref c, pos, ele);
			cursor = (byte)c;
			elegidas = Mascara(ele);
		}

		static bool Propio(ISeleccionable o, IContextoCursor ctx) => o.Dueno == ctx.Local;

		/// <summary>FUN_0045576f.</summary>
		static void Base(ISeleccionable o, IContextoCursor ctx, ref int c, ICollection<int> pos, ISet<int> ele) =>
			c = Cursores.Base(Propio(o, ctx), o.EsUnidad, ctx.Shift, o.Marcada, ctx.Guerra(o.Dueno), pos, ele, Armados);

		/// <summary>FUN_0040c344.</summary>
		static void Edificio(ISeleccionable o, IContextoCursor ctx, ref int c, ICollection<int> pos, ISet<int> ele)
		{
			if (!Cursores.Reparar(pos, o.NecesitaReparar, Propio(o, ctx), ele, ref c))
				Base(o, ctx, ref c, pos, ele);
		}

		/// <summary>FUN_0042c55c.</summary>
		static void Unidad(ISeleccionable o, IContextoCursor ctx, ref int c, ICollection<int> pos, ISet<int> ele)
		{
			Base(o, ctx, ref c, pos, ele);
			Cursores.SobrePropia(ref c, o.Marcada, o.EnTierra, pos, ele);
		}

		/// <summary>Una orden especial propia (Fortress 0xf, V1 0x11, tóxico 0x10): sola en las elegidas con la mira 0x27; si no, la base.</summary>
		static void Especial(ISeleccionable o, IContextoCursor ctx, ref int c, ICollection<int> pos, ISet<int> ele, int orden, bool respetaDisparo)
		{
			// Fortress (FUN_00404c9e), V1 Ramp (FUN_00416e5d) y tóxico (FUN_0047156b): la vslot 0x194 propia de cada una
			if (Cursores.OrdenEspecial(Propio(o, ctx), respetaDisparo && o.Disparando, pos.Contains, orden) is { } e)
			{
				ele.Clear();
				ele.Add(e.Orden);
				c = e.Cursor;
			}
			else
				Base(o, ctx, ref c, pos, ele);
		}

		static void Cadena(ISeleccionable o, IContextoCursor ctx, ref int c, ICollection<int> pos, ISet<int> ele)
		{
			if (!EsEdificio(o))
			{
				switch (o.Tipo)
				{
					case 14: Especial(o, ctx, ref c, pos, ele, 0x10, false); return;
					case 36: Especial(o, ctx, ref c, pos, ele, 0xf, true); return;
					case 43: Especial(o, ctx, ref c, pos, ele, 0x11, false); return;
					case 25 or 28:
						Unidad(o, ctx, ref c, pos, ele);
						Cursores.LimitarOrdenes(6, 0xc, ref c, pos, Tierra, ele, !o.Marcada);
						return;
					case 26:
						Unidad(o, ctx, ref c, pos, ele);
						if (c == 6 && !o.Marcada)
						{
							ele.Clear();
							foreach (var t in Cursores.OrdenesPortaaviones) ele.Add(t);
							Cursores.LimitarOrdenes(6, 0xe, ref c, pos, pos.ToArray(), ele);
						}

						return;
					case 39 or 40 or 41 or 42 or >= 45: Base(o, ctx, ref c, pos, ele); return;
					default: Unidad(o, ctx, ref c, pos, ele); return;
				}
			}

			switch (o.Tipo)
			{
				case 1: Edificio(o, ctx, ref c, pos, ele); Cursores.LimitarOrdenes(9, 0x13, ref c, pos, Tierra, ele); return;
				case 2: Edificio(o, ctx, ref c, pos, ele); /* FUN_0040c4de */ Cursores.Fundicion(ref c, pos, ele); return;
				case 3: Edificio(o, ctx, ref c, pos, ele); Cursores.LimitarOrdenes(9, 0x13, ref c, pos, Mar, ele); return;
				case 4: Edificio(o, ctx, ref c, pos, ele); Cursores.Aerodromo(ref c, pos, ele); return;
				case 5: Edificio(o, ctx, ref c, pos, ele); /* FUN_0040cfbe */ Cursores.Refineria(ref c, pos, ele, Tierra, Mar); return;
				case 10:   // FUN_00461cf2 (el HQ)
					if (Cursores.OrdenHQ(ctx.Guerra(o.Dueno), pos.Contains) is { } q)
					{
						ele.Add(q.Orden);
						c = q.Cursor;
					}
					else
						Edificio(o, ctx, ref c, pos, ele);
					return;
				case 11: /* FUN_0040df8f (plataforma) */ Cursores.PlataformaOMina(ref c, pos, ele, Cursores.RepararPlataforma, Cursores.OrdenTanquero, o.NecesitaReparar, Armados); return;
				case 12: /* FUN_0040e27f (mina) */ Cursores.PlataformaOMina(ref c, pos, ele, Cursores.RepararMina, Cursores.OrdenCamion, o.NecesitaReparar, Armados); return;
				default: Edificio(o, ctx, ref c, pos, ele); return;
			}
		}

		/// <summary>Los tipos de edificio comparten numeración con los de unidad: los objetos de la selección distinguen con <see cref="ISeleccionable.EsEdificio"/>.</summary>
		static bool EsEdificio(ISeleccionable o) => o.EsEdificio;
	}
}
