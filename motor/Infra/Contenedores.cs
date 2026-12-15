using System.Collections.Generic;
using System;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>El conjunto de bits del exe («Set32»): +8 número de palabras (byte), +0xc las palabras de 32 bits.</summary>
	public sealed class Conjunto32
	{
		/// <summary>vslot 8 (FUN_00454657): el nombre de la clase.</summary>
		public const string Clase = "Set32";

		public uint[] Palabras { get; private set; }

		/// <summary>FUN_00454369 (constructor) / FUN_004543c3 (reiniciar con n palabras, todas en 0).</summary>
		public Conjunto32(int palabras) => Palabras = new uint[palabras & 0xff];

		/// <summary>FUN_004543c3: reinicia con <paramref name="palabras"/> palabras en 0.</summary>
		public void Reiniciar(int palabras) => Palabras = new uint[palabras & 0xff];

		/// <summary>FUN_004543ed: todas las palabras en 0.</summary>
		public void Vaciar() => Array.Clear(Palabras);

		/// <summary>FUN_004543a2 / FUN_0045438c (destructor): sin palabras.</summary>
		public void Soltar() => Palabras = Array.Empty<uint>();

		/// <summary>FUN_00454408: escribe las palabras (4 × n bytes, AdfObj 0x68).</summary>
		public void Guardar(EscritorAdf e)
		{
			var b = new byte[4 * Palabras.Length];
			Buffer.BlockCopy(Palabras, 0, b, 0, b.Length);
			e.Escribir(b, b.Length);
		}

		/// <summary>FUN_00454423: lee las palabras (AdfObj 0x40: lo que quede si no alcanza; el resto queda como estaba).</summary>
		public void Leer(ArchivoAdf a)
		{
			var b = new byte[4 * Palabras.Length];
			var antes = new byte[b.Length];
			Buffer.BlockCopy(Palabras, 0, antes, 0, b.Length);
			var resta = Math.Max(0, Math.Min(b.Length, a.Restante));
			a.Leer(b, b.Length);
			Array.Copy(antes, resta, b, resta, b.Length - resta);
			Buffer.BlockCopy(b, 0, Palabras, 0, b.Length);
		}

		/// <summary>FUN_00454516: alta (sin revisar el rango).</summary>
		public void Alta(short i) => Palabras[(ushort)(i >> 5)] |= 1u << (i & 0x1f);

		/// <summary>FUN_00454539: baja (sin revisar el rango).</summary>
		public void Quitar(short i) => Palabras[(ushort)(i >> 5)] &= ~(1u << (i & 0x1f));

		/// <summary>FUN_0045443e: ¿está? (negativo o fuera de las palabras: no).</summary>
		public bool Contiene(short i) => i >= 0 && (i >> 5) < Palabras.Length && ((Palabras[i >> 5] >> (i & 0x1f)) & 1) != 0;

		/// <summary>FUN_004544f2: ¿vacío?</summary>
		public bool Vacio => Array.TrueForAll(Palabras, p => p == 0);

		/// <summary>FUN_004544b5: ¿sin bits en común? Recorre las palabras del OTRO conjunto.</summary>
		public bool Disjunto(Conjunto32 otro)
		{
			for (var k = 0; k < otro.Palabras.Length; k++)
				if ((otro.Palabras[k] & Palabras[k]) != 0)
					return false;
			return true;
		}

		/// <summary>FUN_0045458a: intersección en sitio (palabras de este).</summary>
		public void Intersecar(Conjunto32 otro)
		{
			for (var k = 0; k < Palabras.Length; k++)
				Palabras[k] &= otro.Palabras[k];
		}

		/// <summary>FUN_004545b6: copia las palabras del otro (las de este).</summary>
		public void Copiar(Conjunto32 otro)
		{
			for (var k = 0; k < Palabras.Length; k++)
				Palabras[k] = otro.Palabras[k];
		}
	}

	/// <summary>Pila de u16 con tope (+0 arreglo, +4 capacidad, +6 cima; -1 = vacía).</summary>
	public sealed class Pila16
	{
		public ushort[] Elementos { get; }
		public short Cima { get; private set; }

		public Pila16(short capacidad, short cima = -1)
		{
			Elementos = new ushort[capacidad];
			Cima = cima;
		}

		/// <summary>FUN_004542d2: vacía (cima = -1).</summary>
		public void Reiniciar() => Cima = -1;

		/// <summary>FUN_004542e2: apila si la cima es menor que la capacidad − 1; si no, nada.</summary>
		public void Apilar(ushort v)
		{
			if (Cima < Elementos.Length - 1)
				Elementos[++Cima] = v;
		}
	}

	/// <summary>Matriz de u16 (+0 ancho, +4 alto, +8 celdas, +0xc datos).</summary>
	public sealed class Matriz16
	{
		public int Ancho { get; private set; }
		public int Alto { get; private set; }
		public ushort[] Datos { get; private set; } = Array.Empty<ushort>();

		/// <summary>FUN_00430c09: suelta lo anterior y crea |ancho| × |alto| celdas con el valor (abs = FUN_0048882e).</summary>
		public void Crear(int ancho, int alto, ushort valor)
		{
			Soltar();
			Ancho = Math.Abs(ancho);
			Alto = Math.Abs(alto);
			Datos = new ushort[Ancho * Alto];
			Llenar(valor);
		}

		/// <summary>FUN_00430c4e: todas las celdas con el valor.</summary>
		public void Llenar(ushort valor) => Array.Fill(Datos, valor);

		/// <summary>FUN_00430c6c / FUN_00430bfb: sin datos y medidas en 0.</summary>
		public void Soltar()
		{
			Ancho = Alto = 0;
			Datos = Array.Empty<ushort>();
		}
	}

	/// <summary>Cola de celdas visitadas del buscador (+8 cuenta, +0x14 bits de 256 × 256, +0x18 cabeza, +0x1c cursor, +0x20 cola): cada celda
	/// entra una vez, al final, con su dato.</summary>
	public sealed class ColaCeldas
	{
		readonly uint[] bits = new uint[0x800];
		public List<(byte X, byte Y, uint Dato)> Celdas { get; } = new();

		/// <summary>+0x1c: índice del cursor en <see cref="Celdas"/> (-1 = nulo). Lo pone la primera alta.</summary>
		public int Cursor { get; set; } = -1;

		public int Cuenta { get; private set; }

		/// <summary>FUN_004315e0 / FUN_00431616: sin celdas, cursor nulo, cuenta 0 y los bits en 0.</summary>
		public void Limpiar()
		{
			Celdas.Clear();
			Cursor = -1;
			Cuenta = 0;
			Array.Clear(bits);
		}

		/// <summary>FUN_0043165a: envuelve la celda una vez (FUN_00431164: negativa + ancho; ≥ ancho − ancho; igual en y) y, si no estaba,
		/// la marca y la agrega al final (si el cursor es nulo, pasa a ella).</summary>
		public void Agregar(short x, short y, uint dato, short ancho, short alto)
		{
			x = (short)(x < 0 ? x + ancho : x >= ancho ? x - ancho : x);
			y = (short)(y < 0 ? y + alto : y >= alto ? y - alto : y);
			var i = (short)(x >> 5) + y * 8;
			var b = 1u << (x & 0x1f);
			if ((bits[i] & b) != 0)
				return;
			bits[i] |= b;
			Celdas.Add(((byte)x, (byte)y, dato));
			Cuenta++;
			if (Cursor < 0)
				Cursor = Celdas.Count - 1;
		}

		/// <summary>FUN_004316e9: envuelve la celda una vez y la marca sin encolarla.</summary>
		public void Marcar(short x, short y, short ancho, short alto)
		{
			x = (short)(x < 0 ? x + ancho : x >= ancho ? x - ancho : x);
			y = (short)(y < 0 ? y + alto : y >= alto ? y - alto : y);
			bits[(short)(x >> 5) + y * 8] |= 1u << (x & 0x1f);
		}

		/// <summary>¿Marcada? (el bit de la celda ya envuelta).</summary>
		public bool Marcada(int x, int y) => (bits[(short)(x >> 5) + y * 8] & (1u << (x & 0x1f))) != 0;
	}
}
