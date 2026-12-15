using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>El contenedor <c>.adf</c> de V2 (arsenal2.adf, arsenal2.far): una secuencia de registros [línea ofuscada «&lt;nombre&gt;» (cada
	/// byte + 0x42) terminada en 0 · u32 tamaño · u32 comprimido · zlib]. Lectura como FUN_00402180 (FindInAdf): la línea se lee hasta el
	/// byte 0 (FUN_00471a9f: '\n' también la cierra, '\r' se descarta, 0x1e bytes = archivo dañado; sin terminador antes del fin = fin del
	/// archivo), se le resta 0x42 a cada byte (FUN_004719f0) y el nombre es lo que va entre el primer byte y el último. La descompresión es
	/// zlib (<see cref="Extraer"/>), y el
	/// resultado debe medir lo declarado (si no, «uncompress 5 error»).</summary>
	public sealed class Adf
	{
		public sealed record Registro(string Nombre, int Tamano, int Comprimido, long Inicio);

		readonly byte[] datos;

		/// <summary>Los registros en el orden del archivo.</summary>
		public IReadOnlyList<Registro> Registros { get; }

		public Adf(byte[] datos)
		{
			this.datos = datos;
			Registros = Leer(datos);
		}

		public static Adf Abrir(string ruta) => new(File.ReadAllBytes(ruta));

		static List<Registro> Leer(byte[] d)
		{
			var lista = new List<Registro>();
			var p = 0;
			while (true)
			{
				var linea = new List<byte>();
				var n = 0;
				var cerrada = false;
				while (p < d.Length)
				{
					var c = d[p++];
					if (c == 0 || c == (byte)'\n')
					{
						cerrada = true;
						break;
					}

					if (c == (byte)'\r')
						continue;
					linea.Add(c);
					if (++n == 0x1e)
						throw new InvalidDataException($"[Adf] ADF CORRUPTED FindInAdf: línea de 0x1e bytes en {p - n}");
				}

				if (!cerrada || n == 0 || p + 8 > d.Length)
					return lista;
				var chars = new char[Math.Max(0, n - 2)];
				for (var i = 0; i < chars.Length; i++)
					chars[i] = (char)(byte)(linea[i + 1] - 0x42);
				var tamano = BitConverter.ToInt32(d, p);
				var comprimido = BitConverter.ToInt32(d, p + 4);
				p += 8;
				lista.Add(new Registro(new string(chars), tamano, comprimido, p));
				p += comprimido;
			}
		}

		/// <summary>FUN_00401768: el registro descomprimido; falla si no mide lo declarado. El exe usa su zlib 1.1.3 (inflateInit_ FUN_0047dd7a, inflate FUN_0047dd95, inflateEnd FUN_0047dbab); aquí, el ZLibStream de .NET.</summary>
		public byte[] Extraer(Registro r)
		{
			using var entrada = new MemoryStream(datos, (int)r.Inicio, r.Comprimido);
			using var z = new ZLibStream(entrada, CompressionMode.Decompress);
			using var salida = new MemoryStream(Math.Max(r.Tamano, 0));
			z.CopyTo(salida);
			if (salida.Length != r.Tamano)
				throw new InvalidDataException($"[Adf] uncompress 5 error: {r.Nombre} da {salida.Length} bytes y declara {r.Tamano}");
			return salida.ToArray();
		}

		/// <summary>FUN_00471a9f: lee una línea de hasta <paramref name="tope"/> bytes. Termina en 0 o '\n' (devuelve lo leído), al llegar al
		/// tope (devuelve el tope, la línea queda con tope − 1 y el resto sin leer) o en el fin del archivo (devuelve 0); '\r' se descarta.</summary>
		internal static int LeerLinea(Stream f, List<byte> linea, int tope)
		{
			linea.Clear();
			int c;
			while ((c = f.ReadByte()) >= 0)
			{
				if (c == 0 || c == '\n')
					return linea.Count;
				if (c == '\r')
					continue;
				linea.Add((byte)c);
				if (linea.Count == tope)
				{
					linea.RemoveAt(tope - 1);   // el exe consume el tope y su 0 final pisa el último guardado
					return tope;
				}
			}

			return 0;
		}

		/// <summary>FUN_0040198d: la línea ofuscada con la que se busca un nombre: «&lt;nombre&gt;» con el nombre cortado a 29 caracteres,
		/// en minúsculas (FUN_0047195b: A–Z y 0xC0–0xDF) y cada byte + 0x42 (FUN_004719dc); como cadena de C, termina en el primer 0.</summary>
		public static byte[] Etiqueta(string nombre)
		{
			var b = System.Text.Encoding.Latin1.GetBytes("<" + (nombre.Length > 29 ? nombre[..29] : nombre) + ">");
			var n = b.Length;
			for (var i = 0; i < b.Length; i++)
			{
				var c = (sbyte)b[i];
				if (c is > (sbyte)'@' and < (sbyte)'[' or > -0x41 and < -0x20)
					b[i] = (byte)(b[i] + 0x20);
				b[i] = (byte)(b[i] + 0x42);
				if (b[i] == 0 && n == b.Length)
					n = i;
			}

			return b[..n];
		}

		static int LeerU32(Stream f)
		{
			var b = new byte[4];
			var n = f.Read(b, 0, 4);
			return n == 4 ? BitConverter.ToInt32(b) : throw new InvalidDataException("[Adf] cabecera de registro cortada por el fin del archivo");
		}

		static bool Igual(List<byte> linea, byte[] etiqueta)
		{
			var n = linea.IndexOf(0);
			return (n < 0 ? linea.Count : n) == etiqueta.Length && linea.Take(etiqueta.Length).SequenceEqual(etiqueta);
		}

		/// <summary>FUN_00401d6a (IsInAdf): ¿hay un registro cuya línea sea la <see cref="Etiqueta"/> del nombre? Una línea de 0x20 bytes es
		/// error fatal («IsInAdf ADF CORRUPTED»).</summary>
		public static bool EstaEnAdf(byte[] adf, string nombre)
		{
			var f = new MemoryStream(adf, false);
			var et = Etiqueta(nombre);
			var l = new List<byte>();
			for (var n = LeerLinea(f, l, 0x20); n != 0; n = LeerLinea(f, l, 0x20))
			{
				if (n == 0x20)
					throw new InvalidDataException("[Adf] IsInAdf ADF CORRUPTED");
				LeerU32(f);
				var c = LeerU32(f);
				if (Igual(l, et))
					return true;
				f.Seek(c, SeekOrigin.Current);
			}

			return false;
		}

		/// <summary>FUN_00402c9b (EraseInAdf): marca como borrados TODOS los registros del nombre poniendo 0xC0 ('~' + 0x42) en el byte
		/// siguiente al inicio de su línea (que se lee «&lt;~…&gt;»). Devuelve si borró alguno; con una línea de 0x20 bytes para ahí, devuelve
		/// falso y deja lo ya marcado (el exe solo anota «EraseInAdf %s corrupted» en error.trc).</summary>
		public static bool Borrar(byte[] adf, string nombre)
		{
			var f = new MemoryStream(adf, true);
			var et = Etiqueta(nombre);
			var l = new List<byte>();
			var borrado = false;
			for (var n = LeerLinea(f, l, 0x20); n != 0; n = LeerLinea(f, l, 0x20))
			{
				if (n == 0x20)
					return false;
				if (Igual(l, et))
				{
					f.Seek(-n, SeekOrigin.Current);
					f.WriteByte(0xC0);
					f.Seek(n - 1, SeekOrigin.Current);
					borrado = true;
				}

				LeerU32(f);
				var c = LeerU32(f);
				f.Seek(c, SeekOrigin.Current);
			}

			return borrado;
		}

		/// <summary>FUN_00402b23 (CleanAdf): el .adf sin los registros borrados (nombre que empieza con '~' según FUN_004019c9). Cada registro
		/// que queda se copia desde (fin de su cabecera − largo de la línea − 9) y mide comprimido + largo de la línea + 9, en tramos de
		/// 0x2000 con un búfer que se reusa (al pasar el fin del archivo se copia lo que quedó en el búfer). Línea de 0x1e bytes = error
		/// fatal («CleanAdf ADF CORRUPTED»). NOTA DEL REMAKE: el búfer del exe es de malloc sin limpiar; aquí arranca en ceros.</summary>
		public static byte[] Limpiar(byte[] adf)
		{
			var f = new MemoryStream(adf, false);
			var sal = new MemoryStream();
			var buf = new byte[0x2000];
			var l = new List<byte>();
			for (var n = LeerLinea(f, l, 0x1e); n != 0; n = LeerLinea(f, l, 0x1e))
			{
				if (n == 0x1e)
					throw new InvalidDataException("[Adf] CleanAdf ADF CORRUPTED");
				LeerU32(f);
				var c = LeerU32(f);
				long total = c + n + 9;
				if (NombreDeLinea(l) is ['~', ..])
					f.Seek(c, SeekOrigin.Current);
				else
				{
					f.Seek(-(n + 9), SeekOrigin.Current);
					for (long tramo = 0x2000; total != 0; total -= tramo)
					{
						if (total < tramo)
							tramo = total;
						f.Read(buf, 0, (int)tramo);
						sal.Write(buf, 0, (int)tramo);
					}
				}
			}

			return sal.ToArray();
		}

		/// <summary>FUN_004019c9 sobre la línea cruda: si desofuscada empieza con '&lt;', lo que sigue (hasta 29 bytes) cortado en el
		/// primer '&gt;'; si no, la línea tal cual (sin desofuscar).</summary>
		static string NombreDeLinea(List<byte> linea)
		{
			var n = linea.IndexOf(0);
			var crudo = linea.Take(n < 0 ? linea.Count : n).ToArray();
			var d = crudo.Select(b => (byte)(b - 0x42)).ToArray();
			var z = Array.IndexOf(d, (byte)0);
			if (z >= 0)
				d = d[..z];
			if (d.Length == 0 || d[0] != '<')
				return System.Text.Encoding.Latin1.GetString(crudo);
			var resto = d[1..Math.Min(d.Length, 30)];
			var cierre = Array.IndexOf(resto, (byte)'>');
			return System.Text.Encoding.Latin1.GetString(cierre < 0 ? resto : resto[..cierre]);
		}

		/// <summary>FUN_00402ab0 (AppendFile): el archivo destino con el origen entero al final.</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_00402a61 (copia por bloques de 0x2000)
		public static byte[] Anexar(byte[] destino, byte[] origen) => destino.Concat(origen).ToArray();

		/// <summary>FUN_00402e67: integra al .adf un archivo suelto que ya trae registros (.adu): borra del .adf los registros con el nombre
		/// del archivo (su ruta tal cual) y le anexa el archivo; el exe borra después el archivo suelto.</summary>
		public static byte[] Integrar(byte[] adf, string nombreArchivo, byte[] archivo)
		{
			var copia = (byte[])adf.Clone();
			Borrar(copia, nombreArchivo);
			return Anexar(copia, archivo);
		}

		/// <summary>FUN_00402180 (FindInAdf): los nombres que cumplen el patrón (<see cref="Comodin"/>), en el orden del archivo; con
		/// <paramref name="sinTilde"/> (bandera 0x20) salta los que empiezan con '~'; un archivo suelto con ese nombre
		/// (<paramref name="existeSuelto"/>) tiene prioridad y no se lista.</summary>
		public List<string> Buscar(string patron, bool sinTilde, Func<string, bool> existeSuelto = null)
		{
			var lista = new List<string>();
			foreach (var r in Registros)
				if (Comodin(r.Nombre, patron) && (r.Nombre.Length == 0 || r.Nombre[0] != '~' || !sinTilde) && !(existeSuelto?.Invoke(r.Nombre) ?? false))
					lista.Add(r.Nombre);
			return lista;
		}

		/// <summary>FUN_004020f3(nombre, patrón): la parte del patrón antes de su primer '.' se compara carácter a carácter ('?' = cualquiera);
		/// un '*' salta al primer '.' del nombre (sin él, no cumple); agotada esa parte, salta un carácter del nombre (el '.' esperado, sin
		/// mirarlo). La extensión del patrón se compara igual, y un '*' en ella cumple. Distingue mayúsculas. Más allá del fin del nombre se
		/// compara contra 0 (el exe lee lo que quede en su búfer de 31 bytes). Un patrón sin '.' no se admite (el exe lee un puntero nulo).</summary>
		public static bool Comodin(string nombre, string patron)
		{
			var punto = patron.IndexOf('.');
			if (punto < 0)
				throw new ArgumentException("[Adf] el patrón necesita un '.'", nameof(patron));
			char N(int i) => i < nombre.Length ? nombre[i] : '\0';
			int i = 0, j = 0, k = punto;
			while (true)
			{
				if (k == 0)
				{
					i++;
					break;
				}

				k--;
				var c1 = patron[j++];
				if (c1 == '*')
				{
					var d = nombre.IndexOf('.', Math.Min(i, nombre.Length));
					if (d < 0)
						return false;
					i = d + 1;
					break;
				}

				var c2 = N(i++);
				if (c1 != c2 && c1 != '?')
					return false;
			}

			var q = punto + 1;
			for (var m = patron.Length - punto - 1; m > 0; m--)
			{
				var c1 = patron[q++];
				if (c1 == '*')
					return true;
				var c2 = N(i++);
				if (c1 != c2 && c1 != '?')
					return false;
			}

			return true;
		}
	}
}
