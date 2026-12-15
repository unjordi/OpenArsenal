using System.Collections.Generic;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>Las imágenes PCX de 8 bits del editor: el escritor FUN_0045c8ed («mapsave.pcx») y el lector FUN_0045cb14 («mapload.pcx»).</summary>
	public static class Pcx
	{
		/// <summary>Los tiles que el cargador del editor pone por banda (FUN_0043bf8a: byte de DAT_004bb9c0 + valor % 8): 0x0f, 0x1f, 0x2f, 0x3f, 0x8f, 0xaf, 0xcf, 0xff.</summary>
		public static readonly byte[] TileDeBanda = { 0x0f, 0x1f, 0x2f, 0x3f, 0x8f, 0xaf, 0xcf, 0xff };

		/// <summary>La paleta de las ocho bandas (FUN_0043be6a; valores de 6 bits) y el resto de los 256 colores en rojo (0xff, 0, 0).</summary>
		public static byte[] PaletaDeBandas()
		{
			(int R, int G, int B)[] p = { (0xd, 0x11, 0x1a), (0x13, 0x19, 0x26), (0x19, 0x22, 0x32), (0x20, 0x2a, 0x3f), (0x33, 0x29, 0x14), (0x2a, 0x21, 0x10), (0x20, 0x19, 0xd), (0x16, 0x12, 9) };
			var b = new byte[768];
			for (var i = 0; i < 256; i++)
				(b[i * 3], b[i * 3 + 1], b[i * 3 + 2]) = i < 8 ? ((byte)p[i].R, (byte)p[i].G, (byte)p[i].B) : ((byte)0xff, (byte)0, (byte)0);
			return b;
		}

		/// <summary>FUN_0045c8ed: cabecera de 128 bytes (versión 5, RLE, 8 bits, un plano, ancho y alto), cada fila en RLE (cada valor lleva su cuenta: 0xc1 + repeticiones, a lo
		/// más 63, y solo se repiten los menores de 0xc0) y la paleta de 768 bytes tras un 0x0c.</summary>
		public static byte[] Escribir(byte[] pixeles, int ancho, int alto, byte[] paleta)
		{
			var o = new List<byte>(new byte[128]);
			o[0] = 0x0a; o[1] = 5; o[2] = 1; o[3] = 8;
			(o[8], o[9]) = ((byte)(ancho - 1), (byte)(ancho - 1 >> 8));
			(o[10], o[11]) = ((byte)(alto - 1), (byte)(alto - 1 >> 8));
			(o[12], o[13]) = ((byte)ancho, (byte)(ancho >> 8));
			(o[14], o[15]) = ((byte)alto, (byte)(alto >> 8));
			o[0x41] = 1;
			(o[0x42], o[0x43]) = ((byte)ancho, (byte)(ancho >> 8));
			for (var y = 0; y < alto; y++)
			{
				var fila = y * ancho;
				var anterior = pixeles[fila];
				var cuenta = 0xc1;
				for (var x = 1; x < ancho; x++)
				{
					var b = pixeles[fila + x];
					if (b == anterior && b < 0xc0 && cuenta != 0xff)
						cuenta++;
					else
					{
						o.Add((byte)cuenta);
						o.Add(anterior);
						anterior = b;
						cuenta = 0xc1;
					}
				}

				o.Add((byte)cuenta);
				o.Add(anterior);
			}

			o.Add(0x0c);
			o.AddRange(paleta);
			return o.ToArray();
		}

		/// <summary>FUN_0045cb14: el ancho y el alto de la cabecera (+1 de los máximos) y los píxeles; cada fila hasta llenar el ancho: un byte menor que 0xc1 es el valor, y si no
		/// sus seis bits bajos son la cuenta del valor que sigue.</summary>
		public static (int Ancho, int Alto, byte[] Pixeles) Leer(byte[] d)
		{
			int ancho = (d[8] | d[9] << 8) + 1, alto = (d[10] | d[11] << 8) + 1;
			var px = new byte[ancho * alto];
			var pos = 0x80;
			for (var y = 0; y < alto; y++)
			{
				var x = 0;
				while (x < ancho)
				{
					var b = d[pos++];
					if (b < 0xc1)
					{
						px[y * ancho + x++] = b;
						continue;
					}

					var n = b & 0x3f;
					var v = d[pos++];
					for (var i = 0; i < n && x + i < ancho; i++)
						px[y * ancho + x + i] = v;
					x += n;
				}
			}

			return (ancho, alto, px);
		}
	}
}
