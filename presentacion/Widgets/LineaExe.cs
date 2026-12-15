using System;

namespace OpenArsenal.Presentacion.Widgets;

/// <summary>La línea del exe a 32 bits (PTR_FUN_004baad0 = FUN_0042041c): recorte al rectángulo vigente (FUN_0041ffc8) y trazo de Bresenham
/// (FUN_0042047d). Entrega cada píxel escrito, en el orden del exe.</summary>
public static class LineaExe
{
	/// <summary>FUN_0041ffc8: ordena los extremos por x, recorta al rectángulo (x0, y0, x1, y1 del recorte: DAT_004c919c…) y devuelve el sentido de y
	/// (1, −1; 0 si no se dibuja). Las divisiones son enteras con truncado, como el idiv del exe.</summary>
	public static int Recortar(ref int a, ref int b, ref int c, ref int d, int cx0, int cy0, int cx1, int cy1)
	{
		var sentido = 1;
		if (c < a) { (a, c) = (c, a); (b, d) = (d, b); }
		if (cx0 > c || a > cx1)
			return 0;
		if (d < b) { sentido = -1; (b, d) = (d, b); }
		if (cy0 > d || b > cy1)
			return 0;
		if (sentido < 0)
			(b, d) = (d, b);   // el exe intercambia otra vez y al final los deja en el orden inicial
		var tocado = false;
		if (a < cx0)
		{
			if (c == a) return 0;
			tocado = true;
			b = (b - d) * (c - cx0) / (c - a) + d;
			a = cx0;
		}

		if (cx1 < c)
		{
			if (c == a) return 0;
			tocado = true;
			d = (d - b) * (a - cx1) / (a - c) + b;
			c = cx1;
		}

		if (sentido < 0)
		{
			(a, c) = (c, a);
			(b, d) = (d, b);
		}

		if (b < cy0)
		{
			if (d == b) return 0;
			tocado = true;
			a = (a - c) * (d - cy0) / (d - b) + c;
			b = cy0;
		}

		if (cy1 < d)
		{
			if (d == b) return 0;
			tocado = true;
			c = (c - a) * (b - cy1) / (b - d) + a;
			d = cy1;
		}

		if (!tocado || (cx0 <= a && a <= cx1 && cx0 <= c && c <= cx1 && cy0 <= b && b <= cy1 && cy0 <= d && d <= cy1))
		{
			if (sentido < 0)
			{
				(a, c) = (c, a);
				(b, d) = (d, b);
			}

			return sentido;
		}

		return 0;
	}

	/// <summary>FUN_0042041c: la línea de (x0, y0) a (x1, y1) recortada a (cx0, cy0)–(cx1, cy1) (inclusive), un llamado a <paramref name="pixel"/> por píxel.</summary>
	public static void Trazar(int x0, int y0, int x1, int y1, int cx0, int cy0, int cx1, int cy1, Action<int, int> pixel)
	{
		var s = Recortar(ref x0, ref y0, ref x1, ref y1, cx0, cy0, cx1, cy1);
		if (s == 0)
			return;
		int x = x0, y = y0, dx = x1 - x0, dy = Math.Abs(y1 - y0);
		pixel(x, y);
		int err;
		if (dx < dy)
		{
			err = -dy;
			for (var n = dy; n != 0; n--)
			{
				err += dx * 2;
				y += s;
				if (err > -1) { err -= dy * 2; x++; }
				pixel(x, y);
			}
		}
		else
		{
			err = -dx;
			for (var n = dx; n != 0; n--)
			{
				err += dy * 2;
				x++;
				if (err > -1) { err -= dx * 2; y += s; }
				pixel(x, y);
			}
		}
	}
}
