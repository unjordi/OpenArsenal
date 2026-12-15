using System.Linq;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Plan de vuelo: modos del tick y trayectoria entre puntos.
	public sealed partial class Avion
	{
		// 0x3f8 = FUN_004063e1: plan de aproximación al punto +0x60 llegando con el rumbo +0x6d. Si ya mira al punto, recta y 0x3d4. Si no,
		// cuatro círculos de 16 pasos (FUN_00405b26 con velocidad × giro de la tabla): desde la posición girando a la derecha (A) y a la
		// izquierda (B), y desde el punto con el rumbo de llegada a la derecha (C) y a la izquierda (D); cuatro planes (FUN_004062e8) con
		// banderas 3 (A, C), 0 (B, D), 1 (A, D), 2 (B, C); se elige el de menor costo (estricto, el primero en empate). +0x30 &amp;= 0xfa5fffff,
		// con la bandera 2 |= 0x4000000; +0x6c = el rumbo de la tangente; recta de su punto en el círculo de salida al de llegada; si el rumbo
		// no es ése, 0x3e0(bandera &amp; 1) y +0x32 |= 0x80 (gira hasta la tangente); si lo es, 0x3d4.
		void Plan()
		{
			if (Rumbo == p.RumboPx(Px, Py, P60, P62))
			{
				PrepararRecto(Px, Py, P60, P62);
				Enderezar();
				return;
			}

			int d = VelocidadTabla, k = GiroTabla;
			var cA = new (short X, short Y)[16];
			var cB = new (short X, short Y)[16];
			var cC = new (short X, short Y)[16];
			var cD = new (short X, short Y)[16];
			(short X, short Y) a = (Px, Py), b = a, c = (P60, P62), e = c;
			int ra = Rumbo, rb = Rumbo, rc = RumboMeta, rd = RumboMeta;
			(short X, short Y) Paso(int r, (short X, short Y) q)
			{
				var (dx, dy) = CombateAereo.Avance(r, d, k);
				return (Efectos.Efecto.Envolver((short)(q.X + dx), AnchoPx), Efectos.Efecto.Envolver((short)(q.Y + dy), AltoPx));
			}

			for (var i = 0; i < 16; i++)
			{
				cA[ra] = a;
				a = Paso(ra, a);
				ra = (ra + 1) & 0xf;
				cB[rb] = b;
				b = Paso(rb, b);
				rb = (rb - 1) & 0xf;
				cC[rc] = c;
				c = Paso(rc, c);
				rc = (rc + 1) & 0xf;
				cD[rd] = e;
				e = Paso(rd, e);
				rd = (rd - 1) & 0xf;
			}

			var planes = new[] { Tangente(3, cA, cC), Tangente(0, cB, cD), Tangente(1, cA, cD), Tangente(2, cB, cC) };
			var mejor = -1;
			var tope = 0xffff;
			for (var i = 0; i < 4; i++)
				if (planes[i].Costo < tope)
				{
					mejor = i;
					tope = planes[i].Costo;
				}

			if (mejor < 0)
			{
				p.FronteraCombate++;   // los cuatro sin tangente: el exe indexa con un byte que no es un plan
				return;
			}

			var pl = planes[mejor];
			Banderas &= 0xfa5fffff;
			if ((pl.Banderas & 2) != 0)
				Banderas |= 0x4000000;
			Etapa = (byte)pl.Rumbo;
			PrepararRecto(pl.P.X, pl.P.Y, pl.Q.X, pl.Q.Y);
			if (Rumbo != Etapa)
			{
				Restaurar((pl.Banderas & 1) != 0);
				Banderas |= 0x800000;
			}
			else
				Enderezar();
		}

		// FUN_004062e8(banderas, r, P, rm, Q): desde el rumbo actual r, girando hacia la bandera 1 (+1 / −1), busca el rumbo cuya recta P[r] →
		// Q[r] tenga ese mismo rumbo (16 intentos; si el último rumbo dio 0xff los puntos coinciden y vale con costo 0; si no, costo 0xffff);
		// costo = Chebyshev P → Q + el arco de Q girando hacia la bandera 2 hasta el rumbo de llegada rm (16 pasos como mucho).
		(int Banderas, int Rumbo, (short X, short Y) P, (short X, short Y) Q, int Costo) Tangente(int f, (short X, short Y)[] pc,
			(short X, short Y)[] qc)
		{
			int s1 = (f & 1) != 0 ? 1 : -1, s2 = (f & 2) != 0 ? 1 : -1, r = Rumbo, rm = RumboMeta, costo = 0, h = 0;
			(short X, short Y) pp = default, qq = default;
			var hallado = false;
			for (var i = 0; i < 16; i++)
			{
				pp = pc[r];
				qq = qc[r];
				h = p.RumboPx(pp.X, pp.Y, qq.X, qq.Y);
				if (h == r)
				{
					hallado = true;
					break;
				}

				costo = (ushort)(costo + p.DistanciaPxVuelo(pp.X, pp.Y, pc[r].X, pc[r].Y));
				r = (r + s1) & 0xf;
			}

			if (!hallado)
			{
				if (h != 0xff)
					return (f, h, pp, qq, 0xffff);
				costo = 0;
				h = r;
				pp = pc[r];
				qq = qc[r];
			}

			costo = (ushort)(costo + p.DistanciaPxVuelo(pp.X, pp.Y, qq.X, qq.Y));
			for (var i = 0; i < 16 && r != rm; i++)
			{
				var r2 = (r + s2) & 0xf;
				costo = (ushort)(costo + p.DistanciaPxVuelo(qc[r].X, qc[r].Y, qc[r2].X, qc[r2].Y));
				r = r2;
			}

			return (f, h, pp, qq, costo);
		}

		/// <summary>0x3e8 = FUN_00405f06(modo): +0x71 = modo, +0x32 &amp;= 0x865c, +0x30 |= la bandera del modo (Datos.Vuelo), giro 6, etapa 0,
		/// +0x54 = 6; con la bandera 0x8000000 el sonido 0x2a y con 0x10000000 el de su vslot 0x3b0 (la marca del minimapa, en su celda); si no y
		/// con 0x40000000, +0x72 = +0x73. El
		/// centro (+0x64/+0x66) = su posición menos la de la etapa 0 girada por su rumbo (FUN_0040519a), envuelto.</summary>
		public void CambiarModo(int modo)
		{
			Modo = (byte)modo;
			Banderas = (Banderas & 0x865cffff) | Datos.VueloModos.Bandera[modo];
			Giro = 6;
			Etapa = 0;
			Espera54 = 6;
			if ((Banderas & 0x8000000) != 0)
				p.SonarEn(0x2a, Celda, 0);
			else if ((Banderas & 0x10000000) != 0)
				p.SonarEn(Datos.Vslots.UnidadMarcaMinimapa[Tipo], Celda, 0);
			else if ((Banderas & 0x40000000) != 0)
				Altura72 = Altura73;
			var (rx, ry) = Trig.RotarPorRumbo(Rumbo, Datos.VueloModos.PosX[modo][0], Datos.VueloModos.PosY[modo][0]);
			Centro64 = Efectos.Efecto.Envolver((short)(Px - rx), AnchoPx);
			Centro66 = Efectos.Efecto.Envolver((short)(Py - ry), AltoPx);
		}

		// 0x3e4 = FUN_00405d94: cayendo (+0x33 &amp; 0x40) sin vida y en tick par de +0x6e, humo 0x71 (Partida.HumoCaida);
		// sprite = base + el de la etapa; punto = posición de la etapa + su paso × (5 − giro); altura +0x73 = +0x72 − la y del punto girado por
		// el rumbo 0; posición = centro + el punto girado por su rumbo, envuelta. Con altura negativa choca (0x39c); si no, con el giro en 0: giro 6 y la etapa avanza, o en la última +0x32 |= 0x20 y 0x3e0 con azar(2) ≠ 0 (FUN_00471b0f).
		void ModoTick()
		{
			int m = Modo, e = Etapa;
			if ((B33 & 0x40) != 0 && Vida == 0 && B6e % 2 == 0)
				p.HumoCaida(this);
			Sprite = SpriteBase + Datos.VueloModos.Sprite[m][e];
			var k = (short)(5 - Giro);
			var lx = (short)(Datos.VueloModos.PosX[m][e] + Datos.VueloModos.PasoX[m][e] * k);
			var ly = (short)(Datos.VueloModos.PosY[m][e] + Datos.VueloModos.PasoY[m][e] * k);
			var (_, cy) = Trig.RotarPorRumbo(0, lx, ly);
			Altura73 = (byte)(Altura72 - (byte)cy);
			var (rx, ry) = Trig.RotarPorRumbo(Rumbo, lx, ly);
			Px = Efectos.Efecto.Envolver((short)(Centro64 + rx), AnchoPx);
			Py = Efectos.Efecto.Envolver((short)(Centro66 + ry), AltoPx);
			if ((sbyte)Altura73 < 0)
			{
				Estrellarse();
				return;
			}

			if (Giro != 0)
				return;
			Giro = 6;
			if (Etapa < Datos.VueloModos.Ultima[m])
				Etapa++;
			else
			{
				Banderas |= 0x200000;
				Restaurar(p.Azar.Siguiente(2) != 0);
			}
		}
	}
}
