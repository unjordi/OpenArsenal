using System;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Vista
{
	/// <summary>Color de una celda del minimapa: negro (DAT_004d3cc0), el color del tile (.mmp, tabla DAT_004ca498), la rampa de un
	/// jugador con un tono (FUN_0046bb72) o los grises 0x20 (DAT_004ca480) / 0x40 (DAT_004ca490).</summary>
	public enum ColorMinimapa { Negro, Tile, Rampa, Gris20, Gris40 }

	public readonly record struct PixelMinimapa(ColorMinimapa Tipo, int Valor, int Tono = 0);

	/// <summary>Capa PutMiniMap (clase PutMiniMapObj, nombre ~FUN_0041f3e7; lista 7): el minimapa de la partida, 1 píxel por celda.</summary>
	public static class Minimapa
	{
		/// <summary>FUN_0047aeaf: centra la vista en la celda (x, y): la cámara (FUN_0047a74f) en (x·24, y·24), en 16 bits.</summary>
		public static void CentrarEnCelda(Camara c, short x, short y) => c.Centrar((short)(x * 0x18), (short)(y * 0x18));

		/// <summary>FUN_0047ae8c: el centro en píxeles de la celda (x, y): ·24 + 12 en cada eje, en 16 bits.</summary>
		public static (short X, short Y) CentroDeCelda(short x, short y) => ((short)(x * 0x18 + 0xc), (short)(y * 0x18 + 0xc));

		/// <summary>Una celda del pintor de fila (32 bits: FUN_00444373): sin explorar (palabra &amp; 0xf000) negro; con un objeto en la
		/// ocupación (DAT_004d3578, FUN_00455e57; <paramref name="ocupante"/> = su dueño +0x1c, −1 sin objeto) la rampa (dueño, 10), negro
		/// con dueño ≥ 8; si no, con territorio de un jugador (dueño &lt; 8) la rampa (dueño, 7 si la banda del tile &lt; 4, si no 8); si no,
		/// el color del tile (byte bajo) o, en el modo DAT_004d35ff &amp; 2, gris 0x40 con banda &gt; 3 y 0x20 si no.</summary>
		public static PixelMinimapa Celda(int palabra, int territorio, int ocupante, int modo)
		{
			if ((palabra & 0xf000) != 0)
				return new PixelMinimapa(ColorMinimapa.Negro, 0);
			if (ocupante >= 0)
				return ocupante < 8 ? new PixelMinimapa(ColorMinimapa.Rampa, ocupante, 10) : new PixelMinimapa(ColorMinimapa.Negro, 0);
			var banda = Logica.Terreno.TerrenoMutable.Banda(palabra & 0xff);
			var dueno = territorio & 0xff;
			if (dueno < 8)
				return new PixelMinimapa(ColorMinimapa.Rampa, dueno, banda < 4 ? 7 : 8);
			if ((modo & 2) == 0)
				return new PixelMinimapa(ColorMinimapa.Tile, palabra & 0xff);
			return new PixelMinimapa(banda > 3 ? ColorMinimapa.Gris40 : ColorMinimapa.Gris20, 0);
		}

		/// <summary>La fila <paramref name="fila"/> del minimapa (FUN_00444373): el píxel x es la celda (x − despX, fila − despY) del
		/// mundo envuelta (DAT_004ca48e/DAT_004ca48c). <paramref name="ocupante"/> da el dueño del objeto de la celda o −1.</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_00443fdb, FUN_004440e7, FUN_00444203 (fila del minimapa en 8, 16 y 24 bits)
		public static PixelMinimapa[] Fila(int fila, int ancho, int alto, Func<int, int, int> palabra, Func<int, int, int> territorio,
			Func<int, int, int> ocupante, int modo, int despX, int despY)
		{
			var salida = new PixelMinimapa[ancho];
			var y = ((fila - despY) % alto + alto) % alto;
			for (var x = 0; x < ancho; x++)
			{
				var cx = ((x - despX) % ancho + ancho) % ancho;
				salida[x] = Celda(palabra(cx, y), territorio(cx, y), ocupante(cx, y), modo);
			}

			return salida;
		}

		/// <summary>FUN_00443aa7: la vista previa del mapa a media resolución que guarda la ficha del selector (FUN_0043f661, con la tabla del
		/// clima) y arma la sala (~FUN_0044c6d5): (ancho / 2) × (alto / 2) píxeles de <paramref name="bpp"/> bytes (DAT_004c91ac), del renglón
		/// 2·r y la columna 2·c de la rejilla: en niebla (palabra &amp; 0xf000) negro (ceros), si no la entrada del tile (palabra &amp; 0xff) de
		/// <paramref name="tabla"/>. Un pintor por formato: FUN_00443982 (1), FUN_004439c3 (2), FUN_00443a08 (3), FUN_00443a64 (4).</summary>
		public static byte[] Vista(ushort[] rejilla, int ancho, int alto, byte[] tabla, int bpp)
		{
			int w = (short)ancho / 2, h = (short)alto / 2;
			var img = new byte[w * h * bpp];
			for (var r = 0; r < h; r++)
				for (var c = 0; c < w; c++)
				{
					var p = rejilla[2 * r * ancho + 2 * c];
					if ((p & 0xf000) == 0)
						System.Array.Copy(tabla, (p & 0xff) * bpp, img, (r * w + c) * bpp, bpp);
				}

			return img;
		}

		/// <summary>Índice de paleta (gamepal, 8 bits) donde empieza la rampa de 16 tonos de cada color 0–7 y del neutral 8 (DAT_004c4b60,
		/// leída en FUN_0046bb72: color &gt; 7 → 8; el píxel es la entrada base + tono).</summary>
		public static readonly int[] Rampas = { 48, 96, 64, 32, 112, 80, 160, 16, 0 };

		/// <summary>FUN_0047a842 + FUN_00443e95: el minimapa va abajo a la derecha (esquina en pantalla ancho − mundo − 3, alto − mundo −
		/// 26, sobre la barra de 24 px) y el desplazamiento centra la celda del HQ del jugador local (u16 x | y &lt;&lt; 8; 0xffff = sin
		/// HQ → 0): mundo/2 − celda, en 16 bits.</summary>
		public static Marco Colocar(int pantallaAncho, int pantallaAlto, int ancho, int alto, int hq)
		{
			var derecha = pantallaAncho - 1;
			var abajo = pantallaAlto - 24 - 1;
			var x0 = (short)(derecha - ancho - 2);
			var y0 = (short)(abajo - alto - 1);
			int dx = 0, dy = 0;
			if (hq != 0xffff)
			{
				dx = (short)((short)ancho / 2 - (hq & 0xff));
				dy = (short)((short)alto / 2 - ((hq >> 8) & 0xff));
			}

			return new Marco(x0, y0, (short)(ancho + x0 - 1), (short)(alto + y0 - 1), dx, dy);
		}

		/// <summary>Colocación del minimapa en pantalla: esquina (DAT_004ca484/486), esquina final (DAT_004ca48a/488) y desplazamiento
		/// del mundo (DAT_004ca48e/48c).</summary>
		public readonly record struct Marco(int X0, int Y0, int X1, int Y1, int DespX, int DespY);

		/// <summary>El ratón (DAT_004cae60/62) sobre el minimapa visible (la primera prueba de FUN_004739d8): dentro del marco, bordes
		/// incluidos.</summary>
		public static bool RatonEncima(int opciones, Marco m, int x, int y) =>
			Visible(opciones) && m.X0 <= x && m.Y0 <= y && x <= m.X1 && y <= m.Y1;

		/// <summary>FUN_00443fce: el minimapa se ve si DAT_004d35ff no trae 1 ni 4.</summary>
		public static bool Visible(int opciones) => (opciones & 5) == 0;

		/// <summary>FUN_00443f96: oculta el minimapa (DAT_004d35ff |= 4; lo hace el modo de colocar un edificio, FUN_00458c93).</summary>
		public static int Ocultar(int opciones) => (byte)(opciones | 4);

		/// <summary>FUN_00443f9e: lo vuelve a mostrar (DAT_004d35ff &amp;= 0xfb).</summary>
		public static int Mostrar(int opciones) => (byte)(opciones & 0xfb);

		/// <summary>Un cuadro de PutMiniMap (FUN_0044448b), salvo con DAT_004d35ff &amp; 5: pinta las filas <paramref name="contador"/> y
		/// alto − contador − 1 (el puntero 0x4bc3b0), copia el búfer en la esquina (~FUN_0042096a), el marco de 1 px alrededor en
		/// <paramref name="colorMarco"/> (FUN_0041fae1, DAT_004d400c) y el rectángulo de la vista en <paramref name="colorVista"/>
		/// (DAT_004d3988) desde las celdas de cámara (primera <paramref name="camX0"/>/<paramref name="camY0"/> = DAT_004d66f8/fc, última
		/// = DAT_004d6710/14) más el desplazamiento; si la última sale del mundo, las dos se corren un mundo y, si la primera queda
		/// negativa, el rectángulo se parte en los trozos de cada lado. Devuelve el contador siguiente (DAT_004ca494, vuelve a 0 en alto).</summary>
		public static int Cuadro(int contador, int puerta, int ancho, int alto, Marco m, int camX0, int camY0, int camX1, int camY1,
			uint colorMarco, uint colorVista, Action<int> fila, Action<int, int, int, int> copiar, IPintor p)
		{
			if (!Visible(puerta))
				return contador;
			fila(contador & 0xffff);
			fila(alto - contador - 1);
			if (++contador == alto)
				contador = 0;
			copiar(m.X0, m.Y0, ancho & 0xffff, alto);
			Win.Recuadro(p, m.X0 - 1, m.Y0 - 1, m.X1 + 1, m.Y1 + 1, colorMarco);
			var px0 = camX0 + m.DespX;
			var py0 = camY0 + m.DespY;
			var px1 = m.DespX + camX1;
			var py1 = m.DespY + camY1;
			if (px1 < 0) { px0 += ancho; px1 += ancho; }
			else if (ancho <= px1) { px0 -= ancho; px1 -= ancho; }
			if (py1 < 0) { py0 += alto; py1 += alto; }
			else if (alto <= py1) { py0 -= alto; py1 -= alto; }
			int x1 = m.X0 + px1, x0 = m.X0 + px0, y0 = py0 + m.Y0, y1 = m.Y0 + py1;
			var c = colorVista;
			if (px0 < 0)
			{
				if (py0 < 0)
				{
					x0 += ancho;
					y0 += alto;
					p.Horizontal(m.X0, y1, x1, c);
					p.Vertical(x1, m.Y0, y1, c);
					p.Horizontal(x0, y1, m.X1, c);
					p.Vertical(x0, m.Y0, y1, c);
					p.Horizontal(m.X0, y0, x1, c);
					p.Vertical(x1, y0, m.Y1, c);
					p.Horizontal(x0, y0, m.X1, c);
					p.Vertical(x0, y0, m.Y1, c);
					return contador;
				}
			}
			else if (py0 < 0)
			{
				y0 += alto;
				p.Horizontal(x0, y1, x1, c);
				p.Vertical(x1, m.Y0, y1, c);
				p.Vertical(x0, m.Y0, y1, c);
				p.Horizontal(x0, y0, x1, c);
				p.Vertical(x0, y0, m.Y1, c);
				p.Vertical(x1, y0, m.Y1, c);
				return contador;
			}

			if (px0 < 0)
			{
				x0 += ancho;
				p.Vertical(x1, y0, y1, c);
				p.Horizontal(m.X0, y0, x1, c);
				p.Horizontal(m.X0, y1, x1, c);
				p.Vertical(x0, y0, y1, c);
				p.Horizontal(x0, y0, m.X1, c);
				p.Horizontal(x0, y1, m.X1, c);
			}
			else
				Win.Recuadro(p, x0, y0, x1, y1, c);
			return contador;
		}
	}
}
