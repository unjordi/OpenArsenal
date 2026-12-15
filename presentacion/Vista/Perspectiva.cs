using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Un nodo de la lista de renglones de PutMap en perspectiva (FUN_0043e8f7, 12 bytes: +0 A, +2 B, +4 N, +8 siguiente).
	/// Cabecera de renglón: A = desplazamiento en y del renglón de origen (≠ 0), B = 0, N = tiles de la tira. Tramo: A = 0, B = salto
	/// en el origen (bytes), N = píxeles que se copian seguidos.</summary>
	public readonly record struct NodoRenglon(short A, short B, int N);

	/// <summary>Vista en perspectiva del terreno (DAT_004d673c = 1 con DAT_004d35ff &amp; 0x10 y la opción DAT_004d342a; FUN_0047a842 →
	/// FUN_0047a98d): cada renglón de pantalla toma un renglón del mundo más arriba cuanto más arriba está y lo encoge en x, con una
	/// lista de tramos que copia píxeles de una tira de tiles (solo 8 bits: un byte por píxel).</summary>
	/// <summary>Lo que la proyección lee de la cámara: mundo en px (DAT_004c9838/50), lo que sobra a cada lado (DAT_004d66c0/bc), bordes de la
	/// vista en el mundo (izquierdo DAT_004d66f4, derecho DAT_004d66e4, arriba DAT_004d66f0, abajo DAT_004d66e8), centro en x DAT_004d6720,
	/// centro de la pantalla DAT_004d6738, último renglón de la vista DAT_004d66c4 y su alto DAT_004d66d4.</summary>
	public readonly record struct CamaraVista(int MundoAncho, int MundoAlto, int MediaX, int MediaY, int Izq, int Der, int Arriba, int Abajo,
		int CentroX, int PantallaCentro, int PantallaAbajo, int VistaAlto);

	public sealed class Perspectiva
	{
		/// <summary>DAT_004d66cc (60°), DAT_004d670c = cos(π/3), DAT_004d6730 = sen(60°), DAT_004d66ec = 2·alto de pantalla,
		/// DAT_004d672c = DAT_004d66ec · DAT_004d6730 (en float, como el exe).</summary>
		public readonly float Angulo, K, T, E, A;

		public readonly List<NodoRenglon> Lista = new();

		Perspectiva(float angulo, float k, float t, float e, float a) => (Angulo, K, T, E, A) = (angulo, k, t, e, a);

		/// <summary>__ftol (FUN_00488750): trunca hacia cero.</summary>
		static int Ftol(double v) => (int)(long)Math.Truncate(v);

		/// <summary>FUN_0047a98d + FUN_0043e8f7 para una pantalla de <paramref name="pantallaAncho"/> × <paramref name="pantallaAlto"/>
		/// (la vista mide alto − 24, DAT_004d66d4): por cada renglón r de −(alto − 24) a −1, con t = r·K y d = A + t (1 si da 0), la
		/// cabecera (A = ftol(r·E/d), N = ((ancho/2 − ftol(ancho/2·t/d)) / 24)·2 + 4) y, para x de −ancho/2 a ancho/2 − 1, el origen
		/// v = x − ftol(x·t/d): los v consecutivos alargan el tramo; si no, tramo nuevo con salto v − (anterior + 1) (el primero, v).</summary>
		public static Perspectiva Preparar(int pantallaAncho, int pantallaAlto)
		{
			var k = (float)Math.Cos(1.0471975511965976);
			var t = (float)Math.Sin(60f * Math.PI / 180.0);
			var e = (float)(pantallaAlto * 2);
			var p = new Perspectiva(60f, k, t, e, (float)((double)e * t));
			var mitad = pantallaAncho / 2;
			var mitadF = (float)mitad;
			for (var r = -(pantallaAlto - 24); r < 0; r++)
			{
				var fr = (float)r;
				var tr = (float)((double)fr * p.K);
				var d = (float)((double)p.A + tr);
				if (d == 0)
					d = 1;
				var cuenta = (mitad - Ftol((double)mitadF * tr / d)) / 24 * 2 + 4;
				p.Lista.Add(new NodoRenglon((short)Ftol((double)fr * p.E / d), 0, cuenta));
				var hay = false;
				var ultimo = 0;
				var anterior = 0;
				for (var x = -mitad; x < mitad; x++)
				{
					var v = x - Ftol((double)(float)x * tr / d);
					if (hay && v == ++anterior)
						p.Lista[ultimo] = p.Lista[ultimo] with { N = p.Lista[ultimo].N + 1 };
					else
					{
						p.Lista.Add(new NodoRenglon(0, (short)(v - anterior), 1));
						ultimo = p.Lista.Count - 1;
						hay = true;
					}

					anterior = v;
				}
			}

			return p;
		}

		/// <summary>Vslot 0x2c de PutMap (FUN_0043ec29) con la cámara en (<paramref name="camX"/>, <paramref name="camY"/>) (+10/+0xc,
		/// 16 bits): recorre la lista; cada cabecera elige el renglón de tiles (camY + A)/24 (piso) y su fila de 24, arma la tira de N tiles
		/// desde la columna camX/24 − N/2 (FUN_0043e7e2, envuelta) si cambió de renglón, y apunta al centro de la tira + camX % 24; cada
		/// tramo salta B y copia N píxeles al renglón de pantalla en curso (desde x = 0). <paramref name="pixel"/>(px, py, celdaX, celdaY,
		/// tx, ty) recibe el origen de cada píxel; uno fuera de la tira (el exe lee memoria ajena) sale con celda −1.</summary>
		public void Recorrer(int camX, int camY, int ancho, int alto, Action<int, int, int, int, int, int> pixel)
		{
			var x = (short)camX;
			var y = (short)camY;
			var sub = x % 24;
			var renglon = y / 24;
			int ancho24 = 0, desde = 0, tira = -1, fuente = 0, py = -1, px = 0;
			foreach (var n in Lista)
			{
				if (n.A == 0)
				{
					fuente += n.B;
					for (var k = 0; k < n.N; k++, fuente++, px++)
					{
						if (tira < 0 || fuente < 0 || fuente >= ancho24 * 24)
						{
							pixel(px, py, -1, -1, 0, 0);
							continue;
						}

						var fila = fuente / ancho24;
						var col = fuente % ancho24;
						var cx = desde + col / 24;
						cx = cx < 0 ? cx + ancho : cx >= ancho ? cx - ancho : cx;
						pixel(px, py, cx, tira, col % 24, fila);
					}

					continue;
				}

				var r = (y + n.A) / 24;
				var enTile = n.A + r * -24 + y;
				if (enTile < 0)
				{
					r--;
					enTile += 24;
				}

				if (renglon != r)
				{
					ancho24 = n.N * 24;
					desde = x / 24 + n.N / -2;
					tira = r < 0 ? r + alto : r >= alto ? r - alto : r;
					renglon = r;
				}

				fuente = sub + ancho24 * enTile + ancho24 / 2;
				py++;
				px = 0;
			}
		}

		/// <summary>Vslot 0x2c de PutFog (FUN_0043ee7f) con la cámara en (<paramref name="camX"/>, <paramref name="camY"/>) y la pantalla de
		/// <paramref name="pantallaAncho"/> de ancho (recorte en [<paramref name="recorteIzq"/>, <paramref name="recorteDer"/>]): por cada
		/// renglón r, el de origen ofs = ftol(r·E/d) y su renglón de tiles; al cambiar de renglón de tiles, la lista de celdas con niebla
		/// (FUN_0043ee18: máscara = palabra &gt;&gt; 12 ≠ 0, con su x en px respecto de la cámara) de las columnas que cubre ±(ancho/2 −
		/// ftol(ancho/2·t/d) + 1) px (FUN_0041ec05). Cada celda se escala con s = E/(E − ofs·K): su fila de 24 px de la máscara va de
		/// ftol(x·s) a ftol((x + 23)·s) + ancho/2 (FUN_0043f0dc, Bresenham; <paramref name="pixel"/>(px, py, máscara 1–15, mx, my) por cada
		/// píxel que el exe copia si el byte de la máscara no es 0).</summary>
		public void Niebla(int camX, int camY, int ancho, int alto, int pantallaAncho, int recorteIzq, int recorteDer,
			Func<int, int, int> palabra, Action<int, int, int, int, int> pixel)
		{
			var x0 = (short)camX;
			var y0 = (short)camY;
			var mitad = pantallaAncho / 2;
			var renglon = y0 / 24;
			var celdas = new List<(int Px, int Mascara)>();
			var vistaAlto = Lista.Count(n => n.A != 0);
			for (int r = -vistaAlto, py = 0; r < 0; r++, py++)
			{
				var fr = (float)r;
				var tr = (float)((double)fr * K);
				var d = (float)((double)A + tr);
				if (d == 0)
					d = 1;
				var ofs = Ftol((double)fr * E / d);
				var fila = (ofs + y0) / 24;
				var enTile = y0 - fila * 24 + ofs;
				if (enTile < 0)
				{
					fila--;
					enTile += 24;
				}

				if (fila != renglon)
				{
					celdas.Clear();
					renglon = fila;
					var n = mitad - Ftol((double)(float)mitad * tr / d) + 1;
					var (c0, c1, _) = PutMap.Partir(x0 - n, n * 2);
					for (int c = c0, px = c0 * 24 - x0; c < c1; c++, px += 24)
					{
						int cx = c < 0 ? c + ancho : c >= ancho ? c - ancho : c, cy = fila < 0 ? fila + alto : fila >= alto ? fila - alto : fila;
						var m = (palabra(cx, cy) & 0xf000) >> 12;
						if (m != 0)
							celdas.Add((px, m));
					}
				}

				if (celdas.Count == 0)
					continue;
				var dd = (float)((double)E - (double)(float)ofs * K);
				if (dd == 0)
					dd = 1;
				var s = (float)((double)E / dd);
				foreach (var (px, m) in celdas)
				{
					var x = (short)px;
					var xs = Ftol((double)(float)x * s) + mitad;
					if (xs > recorteDer)
						continue;
					var xe = Ftol((double)(float)(x + 23) * s) + mitad;
					if (xe < recorteIzq)
						continue;
					Escalar(xs, xe, recorteIzq, recorteDer, (mx, dx) => pixel(dx, py, m, mx, enTile));
				}
			}
		}

		/// <summary>FUN_0043f0dc: 24 píxeles de origen sobre [xs, xe] con Bresenham (error −24, paso 2·(xe − xs) + 2, avanza el destino al
		/// pasar de −1 y resta 48); primero se saltan los destinos antes de <paramref name="izq"/>, y si xe pasa de <paramref name="der"/>
		/// se corta al llegar. <paramref name="copiar"/>(origen, destino) por cada destino escrito.</summary>
		static void Escalar(int xs, int xe, int izq, int der, Action<int, int> copiar)
		{
			const int n = 24;
			var paso = (xe - xs) * 2 + 2;
			var err = -n;
			var src = 0;
			var dst = xs;
			var quedan = n;
			while (dst < izq)
			{
				err += paso;
				if (err > -1)
				{
					err -= n * 2;
					dst++;
				}

				src++;
				quedan--;
			}

			if (der < xe)
			{
				while (true)
				{
					err += paso;
					if (err > -1)
					{
						copiar(src, dst);
						err -= n * 2;
						dst++;
						if (der < dst)
							return;
					}

					src++;
				}
			}

			do
			{
				err += paso;
				if (err > -1)
				{
					copiar(src, dst);
					err -= n * 2;
					dst++;
				}

				src++;
				quedan--;
			}
			while (quedan > 0);
		}

		/// <summary>FUN_0047acb2: el punto del mundo pasa a la copia del toroide más cercana (una vuelta si se sale de la cámara más que lo
		/// que sobra a ese lado), se mide desde (centro x, borde de abajo) y va a la pantalla en (centro + dx, último renglón + dy). En
		/// perspectiva (<paramref name="perspectiva"/> = DAT_004d673c) con s = E/(E − dy·K): (ftol(dx·s), ftol(dy·T·s)); la escala es s
		/// (1 en plano). En 16 bits como el exe.</summary>
		public static (int X, int Y, float Escala) Proyectar(Perspectiva p, bool perspectiva, int x, int y, CamaraVista c)
		{
			x = (short)x;
			y = (short)y;
			if (x - c.Der > c.MediaX)
				x -= c.MundoAncho;
			else if (c.Izq - x > c.MediaX)
				x += c.MundoAncho;
			if (y - c.Abajo > c.MediaY)
				y -= c.MundoAlto;
			else if (c.Arriba - y > c.MediaY)
				y += c.MundoAlto;
			var dx = (short)(x - c.CentroX);
			var dy = (short)(y - c.Abajo);
			var escala = 1f;
			if (perspectiva)
			{
				var fy = (float)dy;
				var d = (float)((double)p.E - (double)fy * p.K);
				if (d == 0)
					d = 1;
				escala = (float)((double)p.E / d);
				dx = (short)Ftol((double)(float)dx * escala);
				dy = (short)Ftol((double)fy * p.T * escala);
			}

			return ((short)(c.PantallaCentro + dx), (short)(c.PantallaAbajo + dy), escala);
		}

		/// <summary>FUN_0047aa24 (columna) y FUN_0047aa5f (renglón): la celda pasa a la copia del toroide más cercana a la vista: una vuelta
		/// atrás si queda más allá del borde derecho (abajo) que lo que sobra a ese lado, o adelante si queda así de antes del izquierdo
		/// (arriba); en celdas (cámara / 24). FUN_0047aa9a hace las dos.</summary>
		public static (int X, int Y) CeldaCercana(int cx, int cy, CamaraVista c)
		{
			int ancho = c.MundoAncho / 24, alto = c.MundoAlto / 24;
			if (cx - c.Der / 24 > c.MediaX / 24)
				cx -= ancho;
			else if (c.Izq / 24 - cx > c.MediaX / 24)
				cx += ancho;
			if (cy - c.Abajo / 24 > c.MediaY / 24)
				cy -= alto;
			else if (c.Arriba / 24 - cy > c.MediaY / 24)
				cy += alto;
			return (cx, cy);
		}

		/// <summary>FUN_0047ab15: el punto de pantalla a la celda: medido desde (centro de la pantalla, último renglón) y vuelto al mundo con
		/// (centro x, borde de abajo) / 24, en la copia más cercana (FUN_0047aa9a). En perspectiva deshace FUN_0047acb2: con t = dy·K y
		/// d = A + t (1 si da 0), dx −= ftol(dx·t/d) y dy = ftol(dy·E/d). En 16 bits como el exe.</summary>
		public static (int X, int Y) ACelda(Perspectiva p, bool perspectiva, int px, int py, CamaraVista c)
		{
			var (x, y) = CeldaSinEnvolver(p, perspectiva, px, py, c);
			return CeldaCercana(x, y, c);
		}

		/// <summary>FUN_0047abd4: la celda bajo el ratón (DAT_004cae60/62): la misma cuenta que <see cref="ACelda"/>, pero envuelta una vez
		/// dentro del mundo (FUN_00431164: negativa + ancho, ≥ ancho − ancho; igual en y), en 16 bits.</summary>
		public static (int X, int Y) CeldaDelRaton(Perspectiva p, bool perspectiva, int px, int py, CamaraVista c)
		{
			var (x, y) = CeldaSinEnvolver(p, perspectiva, px, py, c);
			short ancho = (short)(c.MundoAncho / 24), alto = (short)(c.MundoAlto / 24);
			if (x < 0 || x >= ancho)
				x = (short)(x + (x < 0 ? ancho : -ancho));
			if (y < 0 || y >= alto)
				y = (short)(y + (y < 0 ? alto : -alto));
			return (x, y);
		}

		static (short X, short Y) CeldaSinEnvolver(Perspectiva p, bool perspectiva, int px, int py, CamaraVista c)
		{
			var dx = (short)(px - c.PantallaCentro);
			var dy = (short)(py - c.PantallaAbajo);
			if (perspectiva)
			{
				var fy = (float)dy;
				var t = (float)((double)fy * p.K);
				var d = (float)((double)p.A + t);
				if (d == 0)
					d = 1;
				dx = (short)(dx - Ftol((double)(float)dx * t / d));
				dy = (short)Ftol((double)fy * p.E / d);
			}

			return ((short)((dx + c.CentroX) / 24), (short)((dy + c.Abajo) / 24));
		}

		/// <summary>FUN_0046f935/FUN_0046f9f4: el banco de sprites del objeto (+0x16): con escala ≤ 0.95 uno de los preescalados por su
		/// renglón, ((y − último renglón + alto de la vista)·5)/alto (0 arriba … 3; negativo si queda por encima de la vista); si no, el 4
		/// (el normal, DAT_004d4738). En el V2.0D los bancos 0–3 (DAT_004d4670 + n·0x28) nunca se cargan.</summary>
		public static int Nivel(int y, float escala, CamaraVista c) =>
			escala <= 0.95f ? (short)((y - c.PantallaAbajo + c.VistaAlto) * 5 / c.VistaAlto) : 4;
	}
}
