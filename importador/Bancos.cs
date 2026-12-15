using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OpenArsenal.Importador
{
	/// <summary>Los bancos de sprites .rgb (u32 N · N × [u32 tamaño · u16 w · u16 h · i16 hotspot x · i16 hotspot y · datos RLE]) como un atlas
	/// de 4096 px de ancho con su índice [x, y, w, h, hx, hy] por frame. El color de jugador (opcode 10) sale como cian (0, v, v), que el juego
	/// tiñe al dibujar.</summary>
	public static class Bancos
	{
		public sealed record Frame(int W, int H, int Hx, int Hy, int Inicio, int Fin);

		public static List<(Frame f, byte[] datos)> Frames(byte[] d)
		{
			var n = BitConverter.ToInt32(d, 0);
			var p = 4;
			var lista = new List<(Frame, byte[])>(n);
			for (var i = 0; i < n; i++)
			{
				var tam = BitConverter.ToInt32(d, p);
				int w = BitConverter.ToUInt16(d, p + 4), h = BitConverter.ToUInt16(d, p + 6), hx = BitConverter.ToInt16(d, p + 8), hy = BitConverter.ToInt16(d, p + 10);
				var cuerpo = new byte[tam - 8];
				Array.Copy(d, p + 12, cuerpo, 0, cuerpo.Length);
				lista.Add((new Frame(w, h, hx, hy, 0, cuerpo.Length), cuerpo));
				p += 4 + tam;
			}

			return lista;
		}

		/// <summary>RGBA de un frame con el color de jugador como «marca» (0, v, v). Es la conversión de FUN_0046edd4 (el banco de tiradas RGB a las del formato de la
		/// pantalla; FUN_0046ec14 y FUN_0046dd57/FUN_0046ddc4 convierten sus colores): aquí siempre a 32 bits.</summary>
		public static byte[] DecodificarRgb(int w, int h, byte[] d, (int r, int g, int b)? jugador = null)
		{
			var px = new byte[w * h * 4];
			var i = 0;
			for (var y = 0; y < h; y++)
			{
				var x = 0;
				while (x < w)
				{
					var b = d[i++];
					int t = b >> 6, n = (b & 63) + 1, o = (y * w + x) * 4;
					if (t == 1)
					{
						for (var k = 0; k < n; k++)
						{
							px[o + 4 * k] = d[i]; px[o + 4 * k + 1] = d[i + 1]; px[o + 4 * k + 2] = d[i + 2]; px[o + 4 * k + 3] = 255;
						}

						i += 3;
					}
					else if (t == 3)
					{
						for (var k = 0; k < n; k++)
						{
							px[o + 4 * k] = d[i + 3 * k]; px[o + 4 * k + 1] = d[i + 3 * k + 1]; px[o + 4 * k + 2] = d[i + 3 * k + 2]; px[o + 4 * k + 3] = 255;
						}

						i += 3 * n;
					}
					else if (t == 2)
					{
						for (var k = 0; k < n; k++)
						{
							var v = Math.Min(255, d[i + k] * 255 / 90);
							if (jugador is { } c)   // el color del jugador escalado por su intensidad
							{
								px[o + 4 * k] = (byte)(c.r * v / 255); px[o + 4 * k + 1] = (byte)(c.g * v / 255); px[o + 4 * k + 2] = (byte)(c.b * v / 255);
							}
							else
							{
								px[o + 4 * k] = 0; px[o + 4 * k + 1] = (byte)v; px[o + 4 * k + 2] = (byte)v;
							}

							px[o + 4 * k + 3] = 255;
						}

						i += n;
					}

					x += n;
				}
			}

			return px;
		}

		/// <summary>El atlas (PNG) y su índice JSON de uno o más bancos seguidos.</summary>
		public static (byte[] png, string json) Atlas(IEnumerable<byte[]> bancos)
		{
			var fr = bancos.SelectMany(Frames).ToList();
			const int ancho = 4096;
			int x = 0, y = 0, altoFila = 0;
			var idx = new List<int[]>();
			foreach (var (f, _) in fr)
			{
				if (x + f.W > ancho)
				{
					x = 0; y += altoFila + 1; altoFila = 0;
				}

				idx.Add(new[] { x, y, f.W, f.H, f.Hx, f.Hy });
				x += f.W + 1;
				altoFila = Math.Max(altoFila, f.H);
			}

			var alto = y + altoFila;
			var img = new byte[ancho * alto * 4];
			for (var k = 0; k < fr.Count; k++)
			{
				var (f, d) = fr[k];
				var px = DecodificarRgb(f.W, f.H, d);
				for (var fila = 0; fila < f.H; fila++)
					Array.Copy(px, fila * f.W * 4, img, ((idx[k][1] + fila) * ancho + idx[k][0]) * 4, f.W * 4);
			}

			var json = "[" + string.Join(", ", idx.Select(a => "[" + string.Join(", ", a) + "]")) + "]";
			return (Imagen.Png(ancho, alto, img), json);
		}
	}
}
