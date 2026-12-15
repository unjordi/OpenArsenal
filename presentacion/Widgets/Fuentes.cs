using System;
using System.Collections.Generic;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>Destino del texto: cada glifo dibujado (FUN_0041d755 con la fuente, el glifo, la esquina antes del desplazamiento del
/// glifo y el color) y el rectángulo del cursor del texto multilínea (PTR_FUN_004baac0).</summary>
public interface IDestinoTexto
{
	void Glifo(int fuente, int glifo, short x, short y, uint color);
	void Rectangulo(int x0, int y0, int x1, int y1, uint color);
}

/// <summary>Las 14 fuentes de arsfonts.pcx y el texto del exe: carga (FUN_0041e765), fuente vigente (FUN_0041db5a), avance y ancho
/// (FUN_0041dc53, FUN_0041dc77, FUN_0041dc86, FUN_0041dccb), dibujo alineado (FUN_0041ddb8, FUN_0041de99, FUN_0041dd47, FUN_0041dcfb),
/// corte en líneas (FUN_0041dec7, FUN_0041df01) y texto con fichas {nombre número} (FUN_0041e052, FUN_0041e0aa, FUN_0041e271,
/// FUN_0041e2ee, FUN_0041e413, FUN_0041e473, FUN_0041e538, FUN_0041e619). Las coordenadas viajan en 16 bits como en el exe.</summary>
public sealed class Fuentes
{
	public const int Cantidad = 14, GlifosPorFuente = 160;

	/// <summary>Glifo = [ancho, alto, dx, dy] y luego tramos alternos transparente/opaco por fila (FUN_0041e765).</summary>
	public readonly byte[][][] Glifos;

	/// <summary>DAT_004c910a.</summary>
	public byte Actual;
	/// <summary>DAT_004c9109: alto de la fuente (alto del glifo 0).</summary>
	public byte Alto;
	/// <summary>DAT_004ba939: alto / 3 + 1.</summary>
	public byte Interlinea = 1;
	/// <summary>DAT_004ba938: avance extra entre letras (ancho del glifo 1).</summary>
	public byte Extra = 1;
	/// <summary>DAT_004c9108: ancho del espacio.</summary>
	public byte Espacio;
	/// <summary>DAT_004ba93a.</summary>
	public byte Tabulador = 40;
	/// <summary>DAT_004ba93b: bits 0–1 horizontal, 2–3 vertical, 0x10 sombra, 0x20 contorno, 0x40 parpadeo, 0x80 arcoíris.</summary>
	public byte Alineacion = 5;
	/// <summary>DAT_004d4010 (FUN_0045aa06).</summary>
	public uint Color;
	/// <summary>DAT_004d4b5e: fase apagada del parpadeo.</summary>
	public bool Parpadeo;
	/// <summary>DAT_004d4b60: el arcoíris avanza su color inicial.</summary>
	public bool RelojArcoiris;
	/// <summary>DAT_004c910b y DAT_004c910c.</summary>
	public byte ArcoirisInicio, ArcoirisActual;
	/// <summary>DAT_004d3cc0.</summary>
	public uint Negro;
	/// <summary>Colores de las fichas red, blue, green, yellow, brown, orange, blueink, grey, purple (DAT_004d3fc8, 3cb8, 3680, 4008,
	/// 39a8, 367c, 3cb4, 400c, 3994).</summary>
	public uint[] Nombrados = new uint[9];
	/// <summary>DAT_004d3fcc…DAT_004d3fe0.</summary>
	public uint[] Arcoiris = new uint[6];

	static readonly string[] NombresColor = { "red", "blue", "green", "yellow", "brown", "orange", "blueink", "grey", "purple" };

	public Fuentes(byte[][][] glifos) { Glifos = glifos; }

	/// <summary>Índices del PCX como FUN_0045cb14 (bytes &lt; 0xc1 literales, si no repetición de 6 bits) con su ancho y alto.</summary>
	public static (byte[] pixeles, int ancho, int alto) LeerPcx(byte[] pcx)
	{
		int ancho = BitConverter.ToInt16(pcx, 8) - BitConverter.ToInt16(pcx, 4) + 1;
		int alto = BitConverter.ToInt16(pcx, 10) - BitConverter.ToInt16(pcx, 6) + 1;
		var px = new byte[ancho * alto + 64];
		int i = 128, o = 0;
		for (int fila = 0; fila < alto; fila++)
		{
			int n = 0;
			while (n < ancho)
			{
				byte b = pcx[i++];
				if (b < 0xc1) { px[o++] = b; n++; }
				else { int k = b & 0x3f; byte v = pcx[i++]; for (int j = 0; j < k; j++) px[o++] = v; n += k; }
			}
		}
		Array.Resize(ref px, ancho * alto);
		return (px, ancho, alto);
	}

	/// <summary>FUN_0041d726 (iniciar el texto: carga las fuentes con FUN_0041e765 y elige la fuente 0) = <c>PintorGodot.Fuentes</c> la primera vez. FUN_0041e765: 14 fuentes de 160 glifos en celdas de 16×32 (se escanea 15×31), recortadas a lo opaco y codificadas en tramos.</summary>
	public static Fuentes Cargar(byte[] pcx)
	{
		var (px, ancho, _) = LeerPcx(pcx);
		var glifos = new byte[Cantidad][][];
		int cx = 0, cy = 0, salto = 0;
		var celda = new byte[16 * 32];
		for (int f = 0; f < Cantidad; f++)
		{
			glifos[f] = new byte[GlifosPorFuente][];
			if (cx != 0) { cx = 0; cy += salto; }
			for (int g = 0; g < GlifosPorFuente; g++)
			{
				salto = 0x20;
				Copiar(celda, px, ancho, cx, cy, 16, 32);
				int x0 = 16, x1 = 0, y0 = 32, y1 = 0;
				for (int y = 0; y < 31; y++)
					for (int x = 0; x < 15; x++)
						if (celda[y * 16 + x] != 0)
						{
							if (x < x0) x0 = x;
							if (x > x1) x1 = x;
							if (y < y0) y0 = y;
							if (y > y1) y1 = y;
						}
				int w = x1 - x0 + 1, h = y1 - y0 + 1;
				if (w < 1 || h < 1) { x0 = 0; y0 = 0; w = 1; h = 1; }
				var rec = new byte[w * h];
				Copiar(rec, px, ancho, cx + x0, cy + y0, w, h);
				var sal = new List<byte> { (byte)w, (byte)h, (byte)x0, (byte)y0 };
				int pos = 0, col = 0, total = w * h;
				while (true)
				{
					byte t = 0;
					while (pos != total && col < w && rec[pos] == 0) { t++; col++; pos++; }
					sal.Add(t);
					if (pos == total) break;
					if (col == w) { col = 0; continue; }
					byte op = 0;
					while (pos != total && col < w && rec[pos] != 0) { op++; col++; pos++; }
					sal.Add(op);
					if (pos == total) break;
					if (col == w) col = 0;
				}
				glifos[f][g] = sal.ToArray();
				cx += 0x10;
				if (ancho - cx < 0x10) { cx = 0; cy += 0x20; }
			}
		}
		return new Fuentes(glifos);
	}

	static void Copiar(byte[] dst, byte[] src, int ancho, int x, int y, int w, int h)
	{
		for (int f = 0; f < h; f++) Array.Copy(src, (y + f) * ancho + x, dst, f * w, w);
	}

	/// <summary>Largo en bytes de un glifo codificado.</summary>
	public static int Largo(byte[] g)
	{
		int w = g[0], total = g[0] * g[1], pos = 0, col = 0, i = 4;
		while (true)
		{
			int t = g[i++]; pos += t; col += t;
			if (pos == total) return i;
			if (col == w) { col = 0; continue; }
			int o = g[i++]; pos += o; col += o;
			if (pos == total) return i;
			if (col == w) col = 0;
		}
	}

	/// <summary>Tramos opacos del glifo (x, y, largo) relativos a su esquina con el desplazamiento ya sumado.</summary>
	public static IEnumerable<(int x, int y, int largo)> Tramos(byte[] g)
	{
		int w = g[0], total = g[0] * g[1], pos = 0, col = 0, i = 4;
		int dx = (sbyte)g[2], dy = (sbyte)g[3];
		while (true)
		{
			int t = g[i++]; pos += t; col += t;
			if (pos == total) yield break;
			if (col == w) { col = 0; continue; }
			int o = g[i++];
			yield return (dx + pos % w, dy + pos / w, o);
			pos += o; col += o;
			if (pos == total) yield break;
			if (col == w) col = 0;
		}
	}

	/// <summary>FUN_0041db5a.</summary>
	public void Elegir(byte f)
	{
		if (f == Actual) return;
		Actual = f;
		var g0 = Glifos[f][0];
		Alto = g0[1];
		Interlinea = (byte)(Alto / 3 + 1);
		Extra = Glifos[f][1][0];
		Espacio = (byte)(g0[0] + Extra);
	}

	/// <summary>FUN_0041dc34.</summary>
	public void Poner(byte fuente, uint color, byte alineacion) { Elegir(fuente); Color = color; Alineacion = alineacion; }

	/// <summary>FUN_0041dbb8.</summary>
	public void Parpadear(bool si) { if (si) Alineacion |= 0x40; else Alineacion &= 0xbf; }

	/// <summary>FUN_0041dbcf.</summary>
	public void ArcoirisSi(bool si)
	{
		if (!si) { Alineacion &= 0x7f; return; }
		Alineacion |= 0x80;
		if (RelojArcoiris) { bool pasa = ArcoirisInicio > 4; ArcoirisInicio++; if (pasa) ArcoirisInicio = 0; }
		ArcoirisActual = ArcoirisInicio;
	}

	/// <summary>FUN_0041dc0d.</summary>
	public uint SiguienteArcoiris()
	{
		if (ArcoirisActual < 5) ArcoirisActual++; else ArcoirisActual = 0;
		return Arcoiris[ArcoirisActual];
	}

	/// <summary>FUN_0041dc53.</summary>
	public byte AvanceGlifo(byte g) => (byte)(Glifos[Actual][g][0] + Extra);

	/// <summary>Glifo de un carácter mayor que el espacio (resta 0x20; desde 0x80, FUN_0041dc77).</summary>
	public static byte GlifoDe(byte c) => c < 0x80 ? (byte)(c - 0x20) : c < 0xbf ? (byte)0 : (byte)(c + 0xa0);

	/// <summary>FUN_0041dc86.</summary>
	public byte Avance(byte c) => c > 0x20 ? AvanceGlifo(GlifoDe(c)) : c == 0x20 ? Espacio : c == 9 ? Tabulador : (byte)0;

	/// <summary>FUN_0041dccb: ancho hasta \0 o \r.</summary>
	public ushort Ancho(byte[] s, int i = 0)
	{
		ushort w = 0;
		for (; i < s.Length && s[i] != 0 && s[i] != 0xd; i++) w += Avance(s[i]);
		return w;
	}

	/// <summary>FUN_0041ddb8: texto con la alineación vigente; cada línea (\r) se alinea por su ancho.</summary>
	public void Escribir(IDestinoTexto d, short x, short y, byte[] s, int i = 0)
	{
		int v = Alineacion & 0xc;
		if (v != 4) y -= (short)(v == 8 ? Alto : Alto >> 1);
		while (true)
		{
			int h = Alineacion & 3;
			short xx = x;
			if (h != 1) { ushort w = Ancho(s, i); xx = (short)(x - (h == 2 ? w : w >> 1)); }
			while (true)
			{
				byte c = i < s.Length ? s[i] : (byte)0; i++;
				if (c > 0x20) { byte g = GlifoDe(c); d.Glifo(Actual, g, xx, y, Color); xx += AvanceGlifo(g); }
				else if (c == 0) return;
				else if (c == 9) xx += Tabulador;
				else if (c == 0xd) { y += Alto; break; }
				else if (c == 0x20) xx += Espacio;
			}
		}
	}

	/// <summary>FUN_0041de99.</summary>
	public void Escribir(IDestinoTexto d, short x, short y, byte[] s, byte fuente, uint color, byte alineacion)
	{ Poner(fuente, color, alineacion); Escribir(d, x, y, s); }

	/// <summary>FUN_0041dd47: contorno negro a un píxel en las cuatro direcciones y el texto encima.</summary>
	public void EscribirContorno(IDestinoTexto d, short x, short y, byte[] s, uint color, byte alineacion, byte fuente)
	{
		Elegir(fuente); Alineacion = alineacion; Color = Negro;
		Escribir(d, (short)(x - 1), y, s); Escribir(d, (short)(x + 1), y, s);
		Escribir(d, x, (short)(y - 1), s); Escribir(d, x, (short)(y + 1), s);
		Color = color; Escribir(d, x, y, s);
	}

	/// <summary>FUN_0041dcfb: sombra en (+1, +1) con su color y el texto encima.</summary>
	public void EscribirSombra(IDestinoTexto d, short x, short y, byte[] s, uint color, byte alineacion, byte fuente, uint sombra)
	{
		Elegir(fuente); Alineacion = alineacion; Color = sombra;
		Escribir(d, (short)(x + 1), (short)(y + 1), s);
		Color = color; Escribir(d, x, y, s);
	}

	/// <summary>FUN_0041dec7: palabra hasta \0, tab, \r o espacio (sin consumirlo); los demás controles se saltan.</summary>
	static int Palabra(byte[] s, ref int i, byte[] dst)
	{
		int n = 0;
		while (true)
		{
			byte b = i < s.Length ? s[i] : (byte)0;
			if (b < 0x21) { if (b == 0 || b == 9 || b == 0xd || b == 0x20) { dst[n] = 0; return n; } }
			else dst[n++] = b;
			i++;
		}
	}

	/// <summary>FUN_0041df01: parte el texto en líneas que caben en el ancho (\r entre líneas), sin pasar del alto ni de
	/// <paramref name="maximo"/> caracteres; devuelve en <paramref name="ancho"/> la línea más ancha y en <paramref name="alto"/> el alto usado.</summary>
	public void Cortar(byte[] s, byte[] dst, ref short ancho, ref short alto, byte fuente, ushort maximo)
	{
		Elegir(fuente);
		short lineas = Alto, lh = Alto, esp = Espacio, mas = 0;
		int pos = 0, i = 0;
		var pal = new byte[256];
		while (true)
		{
			int largo = Palabra(s, ref i, pal);
			short ww = (short)Ancho(pal);
			while (true)
			{
				if (maximo <= largo + pos) goto fin;
				if (mas < ww) mas = ww;
				for (int k = 0; k < largo; k++) dst[pos++] = pal[k];
				byte c = i < s.Length ? s[i] : (byte)0; i++;
				if (c == 0) goto fin;
				if (c == 0xd) break;
				largo = Palabra(s, ref i, pal);
				short w2 = (short)Ancho(pal);
				if (ancho < w2 + esp + ww)
				{
					if (alto < lineas + lh) goto fin;
					dst[pos++] = 0xd; lineas += lh; ww = w2;
				}
				else { dst[pos++] = 0x20; ww = (short)(ww + w2 + esp); }
			}
			if (alto < lineas + lh) break;
			dst[pos++] = 0xd; lineas += lh;
		}
	fin:
		dst[pos] = 0;
		ancho = mas; alto = lineas;
	}

	/// <summary>FUN_0041e052 + FUN_0041e0aa: ficha {nombre número} tras la llave; color, font, blink, rainbow o un color con nombre.</summary>
	public void Ficha(byte[] s, ref int i)
	{
		int n = 0; var nombre = new System.Text.StringBuilder(); int libre = 100;
		byte b = i < s.Length ? s[i] : (byte)0; i++;
		while (b != 0 && b != 0x7d)
		{
			if (b < 0x30 || b > 0x39) { if (libre > 1) { nombre.Append((char)b); libre--; } }
			else n = (b - 0x30) + n * 10;
			b = i < s.Length ? s[i] : (byte)0; i++;
		}
		if (b == 0) i--;
		string t = nombre.ToString();
		switch (t)
		{
			case "color": Color = (uint)n; return;
			case "font": Elegir((byte)n); return;
			case "blink": Parpadear(n != 0); return;
			case "rainbow": ArcoirisSi(n != 0); return;
			case "black": Color = Negro; return;
		}
		int k = Array.IndexOf(NombresColor, t);
		if (k >= 0) Color = Nombrados[k];
	}

	/// <summary>FUN_0041e271: copia la palabra que empieza en <paramref name="c"/> mientras quepa en <paramref name="limite"/>; devuelve su ancho.</summary>
	short PalabraAcotada(byte c, byte[] s, ref int i, byte[] dst, short max, short limite)
	{
		short ancho = 0; int k = 0;
		byte adv = Avance(c);
		while (--max != 0)
		{
			ancho += adv;
			dst[k++] = c;
			c = i < s.Length ? s[i] : (byte)0;
			adv = Avance(c);
			if (c < 0x21 || c == 0x7b || limite < adv + ancho) break;
			i++;
		}
		dst[k] = 0;
		return ancho;
	}

	/// <summary>FUN_0041e2ee: dibuja una palabra (parpadeo apagado no dibuja; sombra 0x10, contorno 0x20, arcoíris 0x80) y avanza x.</summary>
	void DibujarPalabra(IDestinoTexto d, ref short x, short y, byte[] pal)
	{
		for (int k = 0; pal[k] != 0; k++)
		{
			byte c = pal[k];
			byte g = c < 0x80 ? (byte)(c - 0x20) : GlifoDe(c);
			if ((Alineacion & 0x40) == 0 || !Parpadeo)
			{
				if ((Alineacion & 0x30) != 0)
				{
					if ((Alineacion & 0x20) == 0) d.Glifo(Actual, g, (short)(x + 1), (short)(y + 1), Negro);
					else
					{
						d.Glifo(Actual, g, (short)(x - 1), y, Negro); d.Glifo(Actual, g, (short)(x + 1), y, Negro);
						d.Glifo(Actual, g, x, (short)(y - 1), Negro); d.Glifo(Actual, g, x, (short)(y + 1), Negro);
					}
				}
				uint col = (Alineacion & 0x80) != 0 ? SiguienteArcoiris() : Color;
				d.Glifo(Actual, g, x, y, col);
			}
			x += AvanceGlifo(g);
		}
	}

	/// <summary>FUN_0041e413: ancho y alto (el mayor de las fuentes usadas) de un texto con fichas en una línea.</summary>
	public void MedirFormato(byte[] s, out int ancho, out int alto, byte fuente)
	{
		Elegir(fuente);
		alto = Alto; ancho = 0;
		int i = 0;
		while (true)
		{
			byte c = i < s.Length ? s[i] : (byte)0; i++;
			if (c == 0) return;
			if (c == 0x7b) { Ficha(s, ref i); if (alto < Alto) alto = Alto; }
			else ancho += Avance(c);
		}
	}

	/// <summary>FUN_0041e473: texto con fichas en una línea, alineado en una caja de <paramref name="ancho"/>×<paramref name="alto"/>.</summary>
	public void EscribirFormato(IDestinoTexto d, short x, short y, short ancho, short alto, byte[] s, byte fuente, uint color, byte alineacion)
	{
		Poner(fuente, color, alineacion);
		if ((alineacion & 0xc) == 0xc) y += (short)(alto / -2);
		else if ((alineacion & 0xc) == 8) y -= alto;
		if ((alineacion & 3) == 3) x += (short)(ancho / -2);
		else if ((alineacion & 3) == 2) x -= ancho;
		int i = 0; var pal = new byte[100];
		while (true)
		{
			byte c = i < s.Length ? s[i] : (byte)0; i++;
			if (c == 0) return;
			if (c < 0x21) { if (c == 9) x += Tabulador; else if (c == 0x20) x += Espacio; }
			else if (c == 0x7b) Ficha(s, ref i);
			else { PalabraAcotada(c, s, ref i, pal, 100, ancho); DibujarPalabra(d, ref x, y, pal); }
		}
	}

	/// <summary>FUN_0041e538: alto de un texto con fichas partido en líneas de <paramref name="ancho"/>. Lo llama la sala de charla en línea (FUN_0044163c): sin llamador hasta que entre la red.</summary>
	public ushort AltoFormato(byte[] s, short ancho, byte fuente)
	{
		Elegir(fuente);
		short x = 0, lh = Alto, total = 0;
		int i = 0; var pal = new byte[100];
		byte c = i < s.Length ? s[i] : (byte)0;
		if (c == 0) return 0;
		while (c != 0)
		{
			i++;
			short adv = 0;
			if (c < 0x21) { if (c == 9) adv = Tabulador; else if (c == 0xd) adv = (short)(ancho + 1); else if (c == 0x20 && x != 0) adv = Espacio; }
			else if (c == 0x7b) { Ficha(s, ref i); if ((ushort)lh < Alto) lh = Alto; }
			else adv = PalabraAcotada(c, s, ref i, pal, 100, ancho);
			if (ancho < adv + x) { total += lh; x = 0; lh = Alto; }
			x += adv;
			c = i < s.Length ? s[i] : (byte)0;
		}
		if (x != 0) total += lh;
		return (ushort)total;
	}

	/// <summary>FUN_0041e619: texto con fichas partido en líneas de <paramref name="ancho"/>; con <paramref name="cursor"/> y el parpadeo
	/// en su fase apagada dibuja un bloque del ancho del espacio al final.</summary>
	public void EscribirMultilinea(IDestinoTexto d, short x, short y, short ancho, byte[] s, byte fuente, uint color, byte alineacion, bool cursor)
	{
		Poner(fuente, color, alineacion);
		short lh = Alto, x0 = x;
		int i = 0; var pal = new byte[100];
		byte c = i < s.Length ? s[i] : (byte)0; i++;
		if (c != 0)
		{
			int limite = x + ancho;
			do
			{
				pal[0] = 0; short adv = 0;
				if (c < 0x21) { if (c == 9) adv = Tabulador; else if (c == 0xd) adv = (short)(ancho + 1); else if (c == 0x20 && x0 < x) adv = Espacio; }
				else if (c == 0x7b) { Ficha(s, ref i); if ((ushort)lh < Alto) lh = Alto; }
				else adv = PalabraAcotada(c, s, ref i, pal, 100, ancho);
				if (limite < adv + x) { y += lh; lh = Alto; x = x0; adv = 0; }
				if (pal[0] == 0) x += adv; else DibujarPalabra(d, ref x, y, pal);
				c = i < s.Length ? s[i] : (byte)0; i++;
			} while (c != 0);
		}
		if (cursor && Parpadeo) d.Rectangulo(x, y, Espacio + x, Alto + y, Color);
	}
}
