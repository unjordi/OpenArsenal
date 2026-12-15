using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Proyectil en la vista (Missile: MissileObj, nombre ~FUN_00445b3d, vtable 0x4abf90; su estado de vuelo es Logica.Unidades.Proyectil).</summary>
	public static class VistaProyectil
	{
		/// <summary>FUN_00444bda: sin sprite de estela (+0x2e = 0) solo el cuerpo, cuadro +0x14 + +0x21 en (x, y) con el color +0x1d. Con
		/// estela, su cuadro +0x2e + el contador +0x22 en color 6 en (x + ex, y + ey + ez·escalón) (+0x24, +0x25, +0x26 · +0x23, con signo):
		/// con rumbo (+0x1e) ≤ 8 primero el cuerpo y luego la estela, si no al revés; y el contador avanza 0 → 3 → 0 en cada dibujo
		/// (estado de la vista, devuelto en <paramref name="contadorSiguiente"/>).</summary>
		public static List<(int Frame, int X, int Y, int Color)> Piezas(int sprite, int cuadro, int x, int y, int color, int rumbo, int estela,
			int contador, int escalon, int ex, int ey, int ez, out int contadorSiguiente)
		{
			var r = new List<(int, int, int, int)>();
			var cuerpo = ((ushort)(sprite + (byte)cuadro), (int)(short)x, (int)(short)y, (int)(byte)color);
			contadorSiguiente = (byte)contador;
			if ((ushort)estela == 0)
			{
				r.Add(cuerpo);
				return r;
			}

			var estelaPieza = ((ushort)(estela + (byte)contador), (int)(short)(x + (sbyte)ex), (int)(short)(y + (short)((sbyte)ez * (sbyte)escalon) + (sbyte)ey), 6);
			if ((byte)rumbo <= 8)
			{
				r.Add(cuerpo);
				r.Add(estelaPieza);
			}
			else
			{
				r.Add(estelaPieza);
				r.Add(cuerpo);
			}

			contadorSiguiente = (byte)(contador + 1) > 3 ? 0 : (byte)(contador + 1);
			return r;
		}

		/// <summary>Vslot 0x14 (FUN_00444f8a, el alta en la vista de cada cuadro): con la bandera 0x10 de su arma (tabla 0x4bc3dc + arma·0x1e)
		/// su SOMBRA en vuelo, cuadro +0x14 + +0x21, en la capa 3, en (x + s, y + z + s) con z = +0x32 + +0x36 (altura del arco más la de
		/// salida) y s = z / 3 (FUN_0046fd26); luego el cuerpo entra a su lista (FUN_0046fb19). (x, y) = +0x10/+0x12 del mundo.
		/// <paramref name="enVista"/>(cuadro, x, y) = FUN_0046f992 con el punto proyectado (nulo = todo se ve): la sombra y el cuerpo (con su
		/// cuadro +0x14 = <paramref name="sprite"/>) entran solo si tocan la vista; <c>Cuerpo</c> dice si el cuerpo entró.</summary>
		public static (SpriteEnCapa? Sombra, bool Cuerpo) Alta(bool conSombra, int sprite, int cuadro, int x, int y, int alt, int altura,
			System.Func<int, int, int, bool> enVista = null)
		{
			SpriteEnCapa? sombra = null;
			if (conSombra)
			{
				var z = (short)alt + (short)altura;
				var d = (short)(z / 3);
				int f = (ushort)((byte)cuadro + (short)sprite), sx = (short)((short)x + d), sy = (short)((short)y + z + d);
				if (enVista?.Invoke(f, sx, sy) ?? true)
					sombra = new SpriteEnCapa(3, f, sx, sy, true);
			}

			return (sombra, enVista?.Invoke((ushort)sprite, (short)x, (short)y) ?? true);
		}
	}
}
