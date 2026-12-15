using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// DAÑO DE ÁREA de un proyectil al impactar (vslot 0x34 de Missile). Radio R = byte +0xb del arma (píxeles); daño base
	// D = +8 más el bono del atacante (vslot 0x34c, si hay atacante). Sin radio no hace nada. Golpe a d &lt; R: (R − d)·D / R (vslot 0x178).
	// · Bandera +0x1a &amp; 4: recorre el disco de celdas (Terreno.Disco) hasta el anillo R/24 + 1 alrededor de la celda del impacto (px / 24);
	//   en cada celda, el objeto de la rejilla de ocupación (sin vacías ni reservas). Unidad: d = Chebyshev toroidal de su posición al
	//   impacto; edificio: al centro de esa celda (celda · 24 + 12) — un edificio recibe un golpe por cada celda suya en el disco. Con el
	//   arma 0x13 el edificio además recibe la vslot 0x188(atacante) antes de medirse.
	// · Bandera &amp; 2: a cada objeto de la primera lista (DAT_004c7e80); bandera &amp; 8: de la segunda (DAT_004d4af8); distancia a su posición.
	public static class DanioArea
	{
		public const int ArmaMarca188 = 0x13;

		public sealed class Mundo<T>
		{
			public int AnchoCeldas, AltoCeldas, AnchoPx, AltoPx;
			public Func<int, int, T> EnCelda;              // objeto de la celda (ya envuelta) o null (vacía o reserva)
			public Func<T, bool> EsUnidad;                  // vslot 0x24
			public Func<T, (int X, int Y)> Posicion;        // +0x10 / +0x12
			public IEnumerable<T> ListaA = Array.Empty<T>(), ListaB = Array.Empty<T>();
		}

		static int Delta(int a, int b, int t)
		{
			var d = (short)b - (short)a;
			return d > t / 2 ? d - t : d < -(t / 2) ? d + t : d;
		}

		static int Chebyshev(int ax, int ay, int bx, int by, int w, int h) =>
			(short)Math.Max(Math.Abs(Delta(ax, bx, w)), Math.Abs(Delta(ay, by, h)));

		/// <summary>Golpes en el orden del exe: (objeto, daño); <paramref name="marca"/> = la vslot 0x188 del arma 0x13 sobre edificios.</summary>
		// FUN_0044520a
		public static void Aplicar<T>(int px, int py, int arma, int radio, int danio, int banderas, Mundo<T> m, Action<T, int> golpe,
			Action<T> marca = null) where T : class
		{
			if (radio == 0)
				return;
			if ((banderas & 4) != 0)
			{
				int cx = (byte)((short)px / 0x18), cy = (byte)((short)py / 0x18);   // FUN_0047adf4: byte
				var hasta = Terreno.Disco.Hasta[radio / 0x18 + 1];
				for (var i = 0; i <= hasta; i++)
				{
					int x = cx + Terreno.Disco.Celdas[i].X, y = cy + Terreno.Disco.Celdas[i].Y;
					x = x < 0 ? x + m.AnchoCeldas : x >= m.AnchoCeldas ? x - m.AnchoCeldas : x;
					y = y < 0 ? y + m.AltoCeldas : y >= m.AltoCeldas ? y - m.AltoCeldas : y;
					var o = m.EnCelda(x, y);
					if (o == null)
						continue;
					int d;
					if (!m.EsUnidad(o))
					{
						if (arma == ArmaMarca188)
							marca?.Invoke(o);
						d = Chebyshev(x * 0x18 + 0xc, y * 0x18 + 0xc, px, py, m.AnchoPx, m.AltoPx);
					}
					else
					{
						var (ux, uy) = m.Posicion(o);
						d = Chebyshev(ux, uy, px, py, m.AnchoPx, m.AltoPx);
					}

					Golpear(o, d);
				}
			}

			if ((banderas & 2) != 0)
				foreach (var o in m.ListaA)
				{
					var (ux, uy) = m.Posicion(o);
					Golpear(o, Chebyshev(ux, uy, px, py, m.AnchoPx, m.AltoPx));
				}

			if ((banderas & 8) != 0)
				foreach (var o in m.ListaB)
				{
					var (ux, uy) = m.Posicion(o);
					Golpear(o, Chebyshev(ux, uy, px, py, m.AnchoPx, m.AltoPx));
				}

			void Golpear(T o, int d)
			{
				var falta = (short)(radio - d);
				if (falta > 0)
					golpe(o, falta * (short)danio / radio);
			}
		}
	}
}
