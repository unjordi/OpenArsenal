using System.Collections.Generic;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Lectura de textos del exe sobre bytes con un 0 final implícito.</summary>
	public static class Texto
	{
		static byte En(byte[] s, int i) => i < s.Length ? s[i] : (byte)0;

		/// <summary>FUN_0041dec7: copia desde <paramref name="i"/> los bytes &gt; 0x20 hasta un 0, tabulador, '\r' o espacio (que no consume);
		/// los demás bytes ≤ 0x20 ('\n' incluido) se saltan sin cortar. Sin texto (puntero nulo), vacío.</summary>
		public static string Token(byte[] s, ref int i)
		{
			var o = new List<byte>();
			if (s == null)
				return "";
			while (true)
			{
				var c = En(s, i);
				if (c < 0x21)
				{
					if (c is 0 or 9 or 0xd or 0x20)
						return System.Text.Encoding.Latin1.GetString(o.ToArray());
				}
				else
					o.Add(c);
				i++;
			}
		}

		/// <summary>FUN_0041e052: lee hasta '}' (que consume) o el 0 (que no): los dígitos forman el número (×10, sin tope), lo demás se copia
		/// al texto mientras quepa en <paramref name="tope"/> − 1 bytes.</summary>
		public static int Numero(byte[] s, ref int i, out string texto, int tope)
		{
			var o = new List<byte>();
			var n = 0;
			var c = En(s, i++);
			while (c != 0 && c != '}')
			{
				if (c < '0' || c > '9')
				{
					if (tope > 1)
					{
						o.Add(c);
						tope--;
					}
				}
				else
					n = c - '0' + n * 10;
				c = En(s, i++);
			}

			if (c == 0)
				i--;
			texto = System.Text.Encoding.Latin1.GetString(o.ToArray());
			return n;
		}

		/// <summary>FUN_00472112: strcmp &lt; 0.</summary>
		public static bool Menor(string a, string b)
		{
			for (var k = 0; ; k++)
			{
				int x = k < a.Length ? (byte)a[k] : 0, y = k < b.Length ? (byte)b[k] : 0;
				if (x != y)
					return x < y;
				if (x == 0)
					return false;
			}
		}
	}

	/// <summary>La lista de textos recientes (DAT_004d5e10): FUN_0047206e agrega uno al frente (el texto ya con formato) y deja a lo más
	/// 100 quitando los del final (Agregar); Vaciar la vacía.</summary>
	public sealed class HistorialTextos
	{
		public List<string> Elementos { get; } = new();

		public string Agregar(string texto)
		{
			Elementos.Insert(0, texto);
			while (Elementos.Count > 100)
				Elementos.RemoveAt(Elementos.Count - 1);
			return texto;
		}

		// FUN_0047212b
		public void Vaciar() => Elementos.Clear();
	}
}
