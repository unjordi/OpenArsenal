using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace OpenArsenal.Importador
{
	/// <summary>PCX (ZSoft, 8 bits con paleta al final o 24 bits en 3 planos) y PNG RGBA sin filtro.</summary>
	public static class Imagen
	{
		/// <summary>Los píxeles RGBA de un PCX.</summary>
		public static (int w, int h, byte[] rgba) LeerPcx(byte[] d)
		{
			if (d.Length < 129 || d[0] != 0x0A)
				throw new InvalidDataException("[Imagen] no es un PCX");
			int bpp = d[3], xmin = BitConverter.ToUInt16(d, 4), ymin = BitConverter.ToUInt16(d, 6), xmax = BitConverter.ToUInt16(d, 8), ymax = BitConverter.ToUInt16(d, 10);
			int planos = d[65], bpl = BitConverter.ToUInt16(d, 66), w = xmax - xmin + 1, h = ymax - ymin + 1;
			var total = planos * bpl * h;
			var datos = new byte[total];
			int n = 0, i = 128;
			while (n < total && i < d.Length)
			{
				var b = d[i++];
				if (b >= 0xC0)
				{
					var rep = b & 0x3F;
					var v = d[i++];
					for (var k = 0; k < rep && n < total; k++)
						datos[n++] = v;
				}
				else
					datos[n++] = b;
			}

			var rgba = new byte[w * h * 4];
			if (bpp == 8 && planos == 1)
			{
				var conPaleta = d.Length > 769 && d[^769] == 0x0C;
				for (var y = 0; y < h; y++)
					for (var x = 0; x < w; x++)
					{
						int c = datos[y * bpl + x], o = (y * w + x) * 4;
						if (conPaleta)
						{
							rgba[o] = d[d.Length - 768 + 3 * c]; rgba[o + 1] = d[d.Length - 768 + 3 * c + 1]; rgba[o + 2] = d[d.Length - 768 + 3 * c + 2];
						}
						else
							rgba[o] = rgba[o + 1] = rgba[o + 2] = (byte)c;
						rgba[o + 3] = 255;
					}
			}
			else if (bpp == 8 && planos == 3)
			{
				for (var y = 0; y < h; y++)
					for (var x = 0; x < w; x++)
					{
						var o = (y * w + x) * 4;
						rgba[o] = datos[y * bpl * 3 + x]; rgba[o + 1] = datos[y * bpl * 3 + bpl + x]; rgba[o + 2] = datos[y * bpl * 3 + 2 * bpl + x]; rgba[o + 3] = 255;
					}
			}
			else
				throw new InvalidDataException($"[Imagen] PCX no soportado: bpp {bpp}, planos {planos}");
			return (w, h, rgba);
		}

		/// <summary>Los índices de paleta de un PCX de 8 bits y un plano.</summary>
		public static (int w, int h, byte[] indices) LeerPcx8(byte[] d)
		{
			var (w, h, rgba) = LeerPcx(d);
			if (d[3] != 8 || d[65] != 1)
				throw new InvalidDataException("[Imagen] se esperaba un PCX de 8 bits con paleta");
			int bpl = BitConverter.ToUInt16(d, 66);
			var total = bpl * h;
			var datos = new byte[total];
			int n = 0, i = 128;
			while (n < total && i < d.Length)
			{
				var b = d[i++];
				if (b >= 0xC0)
				{
					var rep = b & 0x3F;
					var v = d[i++];
					for (var k = 0; k < rep && n < total; k++)
						datos[n++] = v;
				}
				else
					datos[n++] = b;
			}

			var idx = new byte[w * h];
			for (var y = 0; y < h; y++)
				Array.Copy(datos, y * bpl, idx, y * w, w);
			return (w, h, idx);
		}

		/// <summary>PNG RGBA de 8 bits, sin filtro.</summary>
		public static byte[] Png(int w, int h, byte[] rgba)
		{
			using var sal = new MemoryStream();
			sal.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
			void Trozo(string tipo, byte[] cuerpo)
			{
				var t = System.Text.Encoding.ASCII.GetBytes(tipo);
				sal.Write(Be((uint)cuerpo.Length));
				sal.Write(t);
				sal.Write(cuerpo);
				sal.Write(Be(Crc32(t, cuerpo)));
			}

			var ihdr = new byte[13];
			Be((uint)w).CopyTo(ihdr, 0); Be((uint)h).CopyTo(ihdr, 4); ihdr[8] = 8; ihdr[9] = 6;
			Trozo("IHDR", ihdr);
			using (var z = new MemoryStream())
			{
				using (var zs = new ZLibStream(z, CompressionLevel.Fastest, true))
					for (var y = 0; y < h; y++)
					{
						zs.WriteByte(0);
						zs.Write(rgba, y * w * 4, w * 4);
					}

				Trozo("IDAT", z.ToArray());
			}

			Trozo("IEND", Array.Empty<byte>());
			return sal.ToArray();
		}

		/// <summary>Un PNG sin filtro o con los cinco filtros: sus píxeles RGBA (el de <see cref="Png"/> y el de la herramienta de Python).</summary>
		public static (int w, int h, byte[] rgba) LeerPng(byte[] d)
		{
			int p = 8, w = 0, h = 0;
			var idat = new MemoryStream();
			while (p < d.Length)
			{
				var n = (int)(((uint)d[p] << 24) | ((uint)d[p + 1] << 16) | ((uint)d[p + 2] << 8) | d[p + 3]);
				var tipo = System.Text.Encoding.ASCII.GetString(d, p + 4, 4);
				if (tipo == "IHDR")
				{
					w = (int)(((uint)d[p + 8] << 24) | ((uint)d[p + 9] << 16) | ((uint)d[p + 10] << 8) | d[p + 11]);
					h = (int)(((uint)d[p + 12] << 24) | ((uint)d[p + 13] << 16) | ((uint)d[p + 14] << 8) | d[p + 15]);
				}
				else if (tipo == "IDAT")
					idat.Write(d, p + 8, n);
				p += 12 + n;
			}

			idat.Position = 0;
			using var z = new ZLibStream(idat, CompressionMode.Decompress);
			var crudo = new MemoryStream();
			z.CopyTo(crudo);
			var c = crudo.ToArray();
			var rgba = new byte[w * h * 4];
			for (var y = 0; y < h; y++)
			{
				var f = c[y * (w * 4 + 1)];
				if (f != 0)
					throw new InvalidDataException("[Imagen] PNG con filtro: no soportado");
				Array.Copy(c, y * (w * 4 + 1) + 1, rgba, y * w * 4, w * 4);
			}

			return (w, h, rgba);
		}

		static byte[] Be(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };

		static uint[] tabla;

		static uint Crc32(byte[] a, byte[] b)
		{
			if (tabla == null)
			{
				var t = new uint[256];
				for (uint n = 0; n < 256; n++)
				{
					var c = n;
					for (var k = 0; k < 8; k++)
						c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
					t[n] = c;
				}

				tabla = t;
			}

			var r = 0xFFFFFFFFu;
			foreach (var x in a) r = tabla[(r ^ x) & 0xff] ^ (r >> 8);
			foreach (var x in b) r = tabla[(r ^ x) & 0xff] ^ (r >> 8);
			return r ^ 0xFFFFFFFFu;
		}
	}
}
