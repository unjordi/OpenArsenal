using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace OpenArsenal.Importador
{
	/// <summary>Las 14 fuentes originales (arsfonts.pcx: 160 glifos por fuente en celdas de 16×32, 80 por fila) como TTF de píxeles: cada píxel encendido es un
	/// cuadrado de 64 unidades. Mismas reglas que herramientas/fuentes-originales.py (FUN_0041e765, FUN_0041dc77): se miran los 15×31 píxeles interiores de la
	/// celda y se toma la caja de lo no-cero; avance = ancho + ancho del glifo 1; 0x20–0x7f → glifo c − 0x20, 0xbf–0xff → glifo c − 0x60, el resto → glifo 0.</summary>
	public static class Fuentes
	{
		const int Px = 64, Em = Px * 32, Asc = 31 * Px, Desc = Px, Glifos = 160;

		sealed record Glifo(int W, int H, int Xo, int Yo, List<(int X, int Y)> Pix);

		static List<Glifo> LeerGlifos(int w, byte[] idx, int fuente)
		{
			var lista = new List<Glifo>();
			for (var g = 0; g < Glifos; g++)
			{
				int cx = 16 * (g % 80), cy = 32 * (2 * fuente + g / 80);
				var on = new List<(int X, int Y)>();
				for (var y = 0; y < 31; y++)
					for (var x = 0; x < 15; x++)
						if (idx[(cy + y) * w + cx + x] != 0)
							on.Add((x, y));
				if (on.Count == 0)
				{
					lista.Add(new Glifo(1, 1, 0, 0, new List<(int, int)>()));
					continue;
				}

				int x0 = on.Min(p => p.X), x1 = on.Max(p => p.X), y0 = on.Min(p => p.Y), y1 = on.Max(p => p.Y);
				lista.Add(new Glifo(x1 - x0 + 1, y1 - y0 + 1, x0, y0, on.Select(p => (p.X - x0, p.Y - y0)).ToList()));
			}

			return lista;
		}

		/// <summary>Las 14 TTF (arsenal-00.ttf … arsenal-13.ttf) de un arsfonts.pcx.</summary>
		public static IEnumerable<(string nombre, byte[] ttf)> Todas(byte[] arsfontsPcx)
		{
			var (w, _, idx) = Imagen.LeerPcx8(arsfontsPcx);
			for (var k = 0; k < 14; k++)
				yield return ($"arsenal-{k:00}.ttf", Ttf(LeerGlifos(w, idx, k), k));
		}

		static byte[] Ttf(List<Glifo> gl, int k)
		{
			var esp = gl[1].W;
			var nGlifos = Glifos + 1;   // + .notdef
			var datos = new List<byte[]>();
			var avances = new int[nGlifos]; var lsb = new int[nGlifos];
			int gxMin = int.MaxValue, gyMin = int.MaxValue, gxMax = int.MinValue, gyMax = int.MinValue, maxPts = 0, maxCont = 0;
			datos.Add(Array.Empty<byte>());   // .notdef vacío
			for (var i = 0; i < Glifos; i++)
			{
				var pix = i == 0 ? new List<(int X, int Y)>() : gl[i].Pix.OrderBy(p => p.Y).ThenBy(p => p.X).ToList();   // el bloque 0 solo define el espacio
				avances[i + 1] = (gl[i].W + esp) * Px;
				if (pix.Count == 0)
				{
					datos.Add(Array.Empty<byte>());
					continue;
				}

				var xs = new List<int>(); var ys = new List<int>();
				foreach (var (x, y) in pix)
				{
					int X = (gl[i].Xo + x) * Px, Y = Asc - (gl[i].Yo + y + 1) * Px;
					xs.AddRange(new[] { X, X, X + Px, X + Px }); ys.AddRange(new[] { Y, Y + Px, Y + Px, Y });
				}

				int xMin = xs.Min(), xMax = xs.Max(), yMin = ys.Min(), yMax = ys.Max();
				gxMin = Math.Min(gxMin, xMin); gxMax = Math.Max(gxMax, xMax); gyMin = Math.Min(gyMin, yMin); gyMax = Math.Max(gyMax, yMax);
				maxPts = Math.Max(maxPts, xs.Count); maxCont = Math.Max(maxCont, pix.Count);
				var g = new W();
				g.I16(pix.Count); g.I16(xMin); g.I16(yMin); g.I16(xMax); g.I16(yMax);
				for (var c = 0; c < pix.Count; c++)
					g.U16(c * 4 + 3);
				g.U16(0);   // sin instrucciones
				for (var p = 0; p < xs.Count; p++)
					g.U8(1);   // en la curva, coordenadas de 16 bits
				var ant = 0;
				foreach (var x in xs) { g.I16(x - ant); ant = x; }
				ant = 0;
				foreach (var y in ys) { g.I16(y - ant); ant = y; }
				while (g.Largo % 4 != 0) g.U8(0);
				datos.Add(g.ToArray());
			}

			if (gxMin == int.MaxValue) { gxMin = gyMin = gxMax = gyMax = 0; }
			var glyf = new W(); var loca = new W();
			foreach (var d in datos) { loca.U32((uint)glyf.Largo); glyf.Bytes(d); }
			loca.U32((uint)glyf.Largo);
			var hmtx = new W();
			for (var i = 0; i < nGlifos; i++) { hmtx.U16(avances[i]); hmtx.I16(lsb[i]); }
			int avMax = avances.Max();

			var head = new W();
			head.U32(0x00010000); head.U32(0x00010000); head.U32(0); head.U32(0x5F0F3CF5); head.U16(0x000B); head.U16(Em);
			head.U64(3_000_000_000); head.U64(3_000_000_000);
			head.I16(gxMin); head.I16(Math.Min(gyMin, -Desc)); head.I16(gxMax); head.I16(gyMax);
			head.U16(0); head.U16(8); head.I16(2); head.I16(1); head.I16(0);

			var hhea = new W();
			hhea.U32(0x00010000); hhea.I16(Asc); hhea.I16(-Desc); hhea.I16(0); hhea.U16(avMax); hhea.I16(gxMin); hhea.I16(0); hhea.I16(gxMax);
			hhea.I16(1); hhea.I16(0); hhea.I16(0); for (var z = 0; z < 4; z++) hhea.I16(0); hhea.I16(0); hhea.U16(nGlifos);

			var maxp = new W();
			maxp.U32(0x00010000); maxp.U16(nGlifos); maxp.U16(maxPts); maxp.U16(maxCont); maxp.U16(0); maxp.U16(0); maxp.U16(1);
			for (var z = 0; z < 9; z++) maxp.U16(0);

			var os2 = new W();
			os2.U16(3); os2.I16(avMax / 2); os2.U16(400); os2.U16(5); os2.U16(0);
			os2.I16(Em / 4); os2.I16(Em / 4); os2.I16(0); os2.I16(Em / 5); os2.I16(Em / 4); os2.I16(Em / 4); os2.I16(0); os2.I16(Em / 5);
			os2.I16(Px); os2.I16(Em / 3); os2.U16(0);
			os2.U32(1); os2.U32(0); os2.U32(0); os2.U32(0);
			os2.Bytes(Encoding.ASCII.GetBytes("NONE")); os2.U16(0x40); os2.U16(0x20); os2.U16(0xff);
			os2.I16(Asc); os2.I16(-Desc); os2.I16(0); os2.U16(Asc); os2.U16(Desc);
			os2.U32(1); os2.U32(0); os2.I16(Asc / 2); os2.I16(Asc); os2.U16(0); os2.U16(0x20); os2.U16(1);

			var post = new W();
			post.U32(0x00030000); post.U32(0); post.I16(-Px); post.I16(Px / 2); post.U32(1); post.U32(0); post.U32(0); post.U32(0); post.U32(0);

			var nombre = new W();
			var cadenas = new[] { (1, $"Arsenal{k:00}"), (2, "Regular"), (4, $"Arsenal{k:00} Regular"), (6, $"Arsenal{k:00}-Regular") };
			nombre.U16(0); nombre.U16(cadenas.Length); nombre.U16(6 + 12 * cadenas.Length);
			var almacen = new W();
			foreach (var (id, txt) in cadenas)
			{
				var b = Encoding.BigEndianUnicode.GetBytes(txt);
				nombre.U16(3); nombre.U16(1); nombre.U16(0x409); nombre.U16(id); nombre.U16(b.Length); nombre.U16(almacen.Largo);
				almacen.Bytes(b);
			}

			nombre.Bytes(almacen.ToArray());

			// cmap formato 4: 0x20–0x7f → glifo c − 0x1f; 0x80–0xbe → glifo 1 (el 0); 0xbf–0xff → glifo c − 0x5f
			var segs = new List<(int ini, int fin, int delta)> { (0x20, 0x7f, -0x1f) };
			for (var c = 0x80; c <= 0xbe; c++) segs.Add((c, c, 1 - c));
			segs.Add((0xbf, 0xff, -0x5f));
			segs.Add((0xffff, 0xffff, 1));
			var cmap = new W();
			cmap.U16(0); cmap.U16(1); cmap.U16(3); cmap.U16(1); cmap.U32(12);
			var n = segs.Count; var largo4 = 16 + 8 * n;
			cmap.U16(4); cmap.U16(largo4); cmap.U16(0); cmap.U16(n * 2);
			int sr = 1; while (sr * 2 <= n) sr *= 2;
			cmap.U16(sr * 2); cmap.U16((int)Math.Log2(sr)); cmap.U16(n * 2 - sr * 2);
			foreach (var s in segs) cmap.U16(s.fin);
			cmap.U16(0);
			foreach (var s in segs) cmap.U16(s.ini);
			foreach (var s in segs) cmap.I16(s.delta);
			foreach (var s in segs) cmap.U16(0);

			return Contenedor(new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
			{
				["OS/2"] = os2.ToArray(), ["cmap"] = cmap.ToArray(), ["glyf"] = glyf.ToArray(), ["head"] = head.ToArray(), ["hhea"] = hhea.ToArray(),
				["hmtx"] = hmtx.ToArray(), ["loca"] = loca.ToArray(), ["maxp"] = maxp.ToArray(), ["name"] = nombre.ToArray(), ["post"] = post.ToArray(),
			});
		}

		static byte[] Contenedor(SortedDictionary<string, byte[]> tablas)
		{
			var n = tablas.Count;
			var sal = new W();
			sal.U32(0x00010000); sal.U16(n);
			int sr = 1; while (sr * 2 <= n) sr *= 2;
			sal.U16(sr * 16); sal.U16((int)Math.Log2(sr)); sal.U16(n * 16 - sr * 16);
			var offset = 12 + 16 * n;
			var cuerpo = new W();
			foreach (var (tag, d) in tablas)
			{
				var relleno = d.Concat(new byte[(4 - d.Length % 4) % 4]).ToArray();
				sal.Bytes(Encoding.ASCII.GetBytes(tag)); sal.U32(Suma(relleno)); sal.U32((uint)(offset + cuerpo.Largo)); sal.U32((uint)d.Length);
				cuerpo.Bytes(relleno);
			}

			var total = sal.ToArray().Concat(cuerpo.ToArray()).ToArray();
			var ajuste = 0xB1B0AFBAu - Suma(total.Concat(new byte[(4 - total.Length % 4) % 4]).ToArray());
			var posHead = offset;
			foreach (var (tag, d) in tablas) { if (tag == "head") break; posHead += (d.Length + 3) / 4 * 4; }
			total[posHead + 8] = (byte)(ajuste >> 24); total[posHead + 9] = (byte)(ajuste >> 16); total[posHead + 10] = (byte)(ajuste >> 8); total[posHead + 11] = (byte)ajuste;
			return total;
		}

		static uint Suma(byte[] d)
		{
			uint s = 0;
			for (var i = 0; i + 3 < d.Length; i += 4)
				s += (uint)(d[i] << 24 | d[i + 1] << 16 | d[i + 2] << 8 | d[i + 3]);
			return s;
		}

		sealed class W
		{
			readonly List<byte> b = new();
			public int Largo => b.Count;
			public void U8(int v) => b.Add((byte)v);
			public void U16(int v) { b.Add((byte)(v >> 8)); b.Add((byte)v); }
			public void I16(int v) => U16(v & 0xffff);
			public void U32(uint v) { U16((int)(v >> 16)); U16((int)(v & 0xffff)); }
			public void U64(ulong v) { U32((uint)(v >> 32)); U32((uint)v); }
			public void Bytes(byte[] d) => b.AddRange(d);
			public byte[] ToArray() => b.ToArray();
		}
	}
}
