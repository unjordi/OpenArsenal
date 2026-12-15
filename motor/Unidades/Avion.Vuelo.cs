using System.Linq;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Vuelo: avance por rumbo, giro, punto de destino y tangentes.
	public sealed partial class Avion
	{
		// FUN_00405b26(rumbo, &px, d, 1): avance por rumbo, envuelto (FUN_0047ae16 / FUN_0047ae37)
		void Avanzar(int rumbo, int d)
		{
			var (dx, dy) = CombateAereo.Avance(rumbo, d, 1);
			Px = Efectos.Efecto.Envolver((short)(Px + dx), AnchoPx);
			Py = Efectos.Efecto.Envolver((short)(Py + dy), AltoPx);
		}

		// 0x3e0 = FUN_00405d3e(c): giro y velocidad de la tabla, +0x30 = (+0x30 &amp; 0x85feffff) | 0x20000 (| 0x2000000 con c)
		void Restaurar(bool c)
		{
			Giro = (byte)GiroTabla;
			Velocidad = (byte)VelocidadTabla;
			Banderas = (Banderas & 0x85feffff) | 0x20000 | (c ? 0x2000000u : 0);
		}

		// 0x3d8 = FUN_004059e1: sprite base; n = mín(velocidad, restante) pasos de Bresenham (|dx| +0x5c, |dy| +0x5e, error +0x58, pasos
		// +0x4a/+0x4b) y se mueve la suma (FUN_0046fb8b, envuelta); restante −= n; en 0: rumbo = rumbo meta → +0x32 |= 0x20, si no +0x33 |= 1;
		// luego 0x3e0 con el bit 0x4000000.
		void Recto()
		{
			Sprite = SpriteBase;
			var n = (ushort)System.Math.Min((int)Velocidad, (int)Restante);
			short mx = 0, my = 0, e = (short)U58, ax = (short)Dx, ay = (short)Dy;
			if (ay < ax)
			{
				for (var i = 0; i < (short)n; i++)
					if (e < 0)
						e += (short)(ay * 2);
					else
					{
						e += (short)((ay - ax) * 2);
						my += PasoY;
					}

				mx = (short)(PasoX * n);
			}
			else
			{
				for (var i = 0; i < (short)n; i++)
					if (e < 0)
						e += (short)(ax * 2);
					else
					{
						e += (short)((ax - ay) * 2);
						mx += PasoX;
					}

				my = (short)(PasoY * n);
			}

			U58 = (ushort)e;
			Px = Efectos.Efecto.Envolver((short)(Px + mx), AnchoPx);
			Py = Efectos.Efecto.Envolver((short)(Py + my), AltoPx);
			Restante = (ushort)(Restante - n);
			if (Restante != 0)
				return;
			if (Rumbo == RumboMeta)
				Banderas |= 0x200000;
			else
				Banderas |= 0x1000000;
			Restaurar((Banderas >> 0x1a & 1) != 0);
		}

		// 0x3dc = FUN_00405c62: sin +0x30 &amp; 0x2000000 gira a la izquierda (sprite base − 0x10), con él a la derecha (+ 0x10); avanza; con el
		// giro (+0x4e) en 0 lo recarga y el rumbo da un paso. Sin 0x1800000, al llegar al rumbo meta invierte 0x2000000. Con 0x800000 y el
		// rumbo = +0x6c, 0x3d4 (FUN_00405afa: velocidad de la tabla, +0x30 &amp; 0xfe5dffff | 0x10000, recto). Con 0x1000000 y el rumbo meta:
		// +0x30 &amp; 0xfeffffff | 0x200000.
		void Girar()
		{
			var paso = (Banderas & 0x2000000) == 0 ? -1 : 1;
			Sprite = SpriteBase + 0x10 * paso;
			Avanzar(Rumbo, Velocidad);
			if (Giro != 0)
				return;
			var b = Banderas;
			Giro = (byte)GiroTabla;
			Rumbo = (byte)((Rumbo + paso) & 0xf);
			if ((b & 0x1800000) == 0)
			{
				if (Rumbo != RumboMeta)
					return;
				b ^= 0x2000000;
			}
			else
			{
				if ((b & 0x800000) != 0 && Rumbo == Etapa)
				{
					Enderezar();
					return;
				}

				if ((b & 0x1000000) == 0 || Rumbo != RumboMeta)
					return;
				b = b & 0xfeffffff | 0x200000;
			}

			Banderas = b;
		}

		// 0x3ec = FUN_00405fc4: d = rumbo hacia el punto +0x68 (FUN_0041a9f8) − rumbo, en −8…8; +0x32 &amp;= 0xfdfd; d &gt; 0: +0x30 |= 0x2020000 y
		// sprite + 0x10; d &lt; 0: |= 0x20000 y sprite − 0x10; d = 0: sprite base; avanza; con el giro en 0 lo recarga y el rumbo da un paso hacia d.
		void HaciaPunto()
		{
			var d = (short)(p.RumboPx(Px, Py, Punto68, Punto6a) - Rumbo);
			if (d >= 9)
				d -= 0x10;
			else if (d < -8)
				d += 0x10;
			Banderas &= ~0x02020000u;
			if (d > 0)
			{
				Banderas |= 0x2020000;
				Sprite = SpriteBase + 0x10;
			}
			else if (d < 0)
			{
				Banderas |= 0x20000;
				Sprite = SpriteBase - 0x10;
			}
			else
				Sprite = SpriteBase;

			Avanzar(Rumbo, Velocidad);
			if (Giro != 0)
				return;
			Giro = (byte)GiroTabla;
			if (d > 0)
				Rumbo++;
			else if (d < 0)
				Rumbo--;
			Rumbo &= 0xf;
		}

		// 0x3f4 = FUN_004060b7: la base del enlace 4 — un edificio, o una unidad (0x24: el portaaviones) salvo con +0x30 &amp; 0x22, que se
		// suelta y se busca otra; sin ella, con +0x30 &amp; 0x400000 lo quita y se detiene (0x1ac); el aeródromo propio más cercano por Chebyshev a
		// su centro (FUN_0040e6e0) si la distancia en px cabe en su combustible (0x404 = FUN_0040617d: 0 &lt; velocidad·(combustible − 0x32) − d),
		// que pasa al enlace 4
		object Base()
		{
			var e = Trabajos.Enlace<object>(4);
			if (e is Edificio)
				return e;
			if (e != null)
			{
				if ((p.BanderasBase(e) & 0x22) == 0)
					return e;
				Trabajos.Desenlazar(4);
			}

			if ((Banderas & 0x400000) != 0)
			{
				Banderas &= ~0x400000u;
				Detener();
			}

			var a = p.AerodromoMasCercano(Celda, Dueno);
			if (a == null)
				return null;
			var dist = p.DistanciaPxVuelo(Px, Py, a.Objeto?.Px ?? 0, a.Objeto?.Py ?? 0) & 0xffff;
			var alcance = VelocidadTabla * (Combustible - 0x32);
			if (!(alcance - dist != 0 && dist <= alcance))
				return null;
			Trabajos.Enlazar(4, a);
			return a;
		}

		// 0x1ac = FUN_00407931 (el kamikaze 53, FUN_00407f4c, apaga antes +0x32 &amp; 0x40): no puede con +0x32 &amp; 0x60 o +0x33 &amp; 0x40 (0x6040);
		// si puede: velocidad de la tabla, +0x32 &amp;= 0xfa6e (+0x30 &amp; 0xfa6effff), sin modo +0x30 |= 0x220000; luego FUN_00455d68.
		bool Detener()
		{
			if (Tipo == 53)
				Banderas &= ~0x400000u;
			if ((Banderas >> 16 & 0x6040) != 0)
				return false;
			Velocidad = (byte)VelocidadTabla;
			Banderas &= 0xfa6effff;
			if ((Banderas & 0x78000000) == 0)
				Banderas |= 0x220000;
			Trabajos.Reiniciar((Banderas & 0x800) != 0);
			return true;
		}

		// 0x3d0 = FUN_00405950(a, b): recta de Bresenham de a a b — |dx| +0x5c, |dy| +0x5e (deltas toroidales FUN_0043130f/0043133b), pasos
		// +0x4a/+0x4b (−1 si el delta &lt; 1), error +0x58 = 2·menor − mayor, restante +0x74 = Chebyshev (FUN_004313d7)
		void PrepararRecto(short ax, short ay, short bx, short by)
		{
			var (dx, dy) = p.DeltaVuelo(ax, ay, bx, by);
			var mx = (short)System.Math.Abs((short)dx);
			var my = (short)System.Math.Abs((short)dy);
			(Dx, PasoX) = ((ushort)mx, (sbyte)((short)dx < 1 ? -1 : 1));
			(Dy, PasoY) = ((ushort)my, (sbyte)((short)dy < 1 ? -1 : 1));
			U58 = (ushort)(my < mx ? my * 2 - mx : mx * 2 - my);
			Restante = (ushort)p.DistanciaPxVuelo(ax, ay, bx, by);
		}

		// 0x3c4 = FUN_0040667c(x, y, r): punto +0x60/+0x62 (envuelto); rumbo de llegada +0x6d = r, o con r &gt; 0xf el rumbo hacia el punto
		// (el propio si da 0xff); empuja la espera (1)
		void FijarPunto(short x, short y, int r)
		{
			P60 = Efectos.Efecto.Envolver(x, AnchoPx);
			P62 = Efectos.Efecto.Envolver(y, AltoPx);
			if (r > 0xf)
			{
				r = p.RumboPx(Px, Py, P60, P62);
				if (r > 0xf)
					r = Rumbo;
			}

			RumboMeta = (byte)r;
			Trabajos.Empujar(1);
		}
	}
}
