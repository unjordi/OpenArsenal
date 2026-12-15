using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>El objeto de archivo del exe (AdfObj, vtable 0x493370): abre un archivo por nombre —suelto en su carpeta o dentro de
	/// arsenal2.adf— lo deja entero en memoria (descomprimido) y lo lee por partes. Campos del exe: +4 nombre, +0xa4 tamaño, +0xa8
	/// comprimido, +0xac posición, +0xb0 búfer.</summary>
	public sealed class ArchivoAdf : ILecturaAdf
	{
		/// <summary>FUN_00471e47 en una lectura que se pasa del fin («AdfObj READ OVERFLOW»).</summary>
		public sealed class Desborde : Exception
		{
			public Desborde() : base("[ArchivoAdf] AdfObj READ OVERFLOW") { }
		}

		public string Nombre { get; private set; } = "";
		int tamano, comprimido, pos;
		byte[] buf = Array.Empty<byte>();

		/// <summary>+0xa4: lo que mide el archivo abierto (descomprimido).</summary>
		public int Tamano => tamano;

		/// <summary>El búfer (descomprimido) entero.</summary>
		public byte[] Contenido => buf;

		/// <summary>vslot 0x3c (FUN_0040228d): lo que falta por leer.</summary>
		public int Restante => tamano - pos;

		/// <summary>FUN_004015ab / vslot 0x14 (FUN_004016a2): suelto (vslot 0x18) y, si no está, dentro del .adf (vslot 0x1c). Null si no
		/// está en ninguno (el constructor del exe lo reporta como «Missing file»). <paramref name="leer"/> devuelve el contenido de una
		/// ruta o null si no existe; <paramref name="carpeta"/> es la carpeta del juego (DAT_004c7b9c), con su '\\' final.</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_0040172e (el registro del .adf a su búfer)
		public static ArchivoAdf Abrir(string nombre, string carpeta, Func<string, byte[]> leer, byte[] adf)
		{
			var a = new ArchivoAdf();
			return a.AbrirSuelto(nombre, carpeta, leer) || (adf != null && a.AbrirEnAdf(nombre, adf)) ? a : null;
		}

		/// <summary>vslot 0x18 (FUN_00401a1b): la carpeta y el nombre salen de FUN_004031c6 (lo que sigue al último '\\' o ':'; sin ellos,
		/// la carpeta del juego; una carpeta relativa se cuelga de la del juego). Lee el archivo entero (vslot 0xc, FUN_004016e9 en tramos
		/// de 0x4000) y, si empieza con la línea ofuscada «&lt;nombre&gt;» y su 0, es un registro de .adf: lee la línea, el tamaño, lo
		/// comprimido y lo descomprime (vslot 0x10).</summary>
		public bool AbrirSuelto(string ruta, string carpeta, Func<string, byte[]> leer)
		{
			var (dir, nom) = Partir(ruta, carpeta);
			Nombre = nom.Length > 0x7f ? nom[..0x7f] : nom;
			var d = leer(dir + Nombre);
			if (d == null)
				return false;
			tamano = d.Length;
			buf = d;
			pos = 0;
			var et = Adf.Etiqueta(Nombre);
			var cero = Array.IndexOf(buf, (byte)0);
			if (cero == et.Length && buf.AsSpan(0, cero).SequenceEqual(et))
			{
				LeerLinea(0x20);
				var b = new byte[4];
				Leer(b, 4);
				tamano = BitConverter.ToInt32(b);
				if (tamano - pos < 4)   // NOTA DEL REMAKE: el exe sigue leyendo con lo que falta ≤ 0 (memcpy de tamaño negativo) y truena
					throw new InvalidDataException($"[ArchivoAdf] {Nombre}: registro suelto más corto que su cabecera");
				Leer(b, 4);
				comprimido = BitConverter.ToInt32(b);
				Descomprimir();
			}

			return true;
		}

		/// <summary>vslot 0x1c (FUN_00401ae4): busca en el .adf el registro cuya línea es la <see cref="Adf.Etiqueta"/> del nombre entero (con
		/// su ruta), lee su parte comprimida y la descomprime. Línea de 0x20 bytes = error fatal («ADF CORRUPTED OpenInAdf»).</summary>
		public bool AbrirEnAdf(string nombre, byte[] adf)
		{
			Nombre = nombre.Length > 0x7f ? nombre[..0x7f] : nombre;   // vslot 0x8 (FUN_004016d1): el nombre en +4, hasta 0x80 con el 0
			var et = Adf.Etiqueta(Nombre);
			var f = new MemoryStream(adf, false);
			var l = new List<byte>();
			var b = new byte[4];
			for (var n = Adf.LeerLinea(f, l, 0x20); n != 0; n = Adf.LeerLinea(f, l, 0x20))
			{
				if (n == 0x20)
					throw new InvalidDataException("[ArchivoAdf] ADF CORRUPTED OpenInAdf");
				f.Read(b, 0, 4);
				tamano = BitConverter.ToInt32(b);
				f.Read(b, 0, 4);
				comprimido = BitConverter.ToInt32(b);
				var z = l.IndexOf(0);
				if ((z < 0 ? l.Count : z) == et.Length && l.Take(et.Length).SequenceEqual(et))
				{
					buf = new byte[comprimido];
					f.Read(buf, 0, comprimido);
					pos = 0;
					Descomprimir();
					return true;
				}

				f.Seek(comprimido, SeekOrigin.Current);
			}

			return false;
		}

		/// <summary>FUN_004031c6: (carpeta, nombre) de una ruta.</summary>
		static (string, string) Partir(string ruta, string carpeta)
		{
			var corte = ruta.LastIndexOf('\\');
			if (corte < 0)
				corte = ruta.LastIndexOf(':');
			if (corte < 0)
				return (carpeta, ruta);
			var dir = ruta[..(corte + 1)];
			return (dir[0] != '\\' && (dir.Length < 2 || dir[1] != ':') ? carpeta + dir : dir, ruta[(corte + 1)..]);
		}

		/// <summary>vslot 0x10 (FUN_00401768) sobre el búfer desde la posición: lo descomprimido pasa a ser el búfer (posición 0).</summary>
		void Descomprimir()
		{
			using var z = new ZLibStream(new MemoryStream(buf, pos, Math.Min(comprimido, buf.Length - pos)), CompressionMode.Decompress);
			using var sal = new MemoryStream();
			z.CopyTo(sal);
			if (sal.Length != tamano)
				throw new InvalidDataException($"[ArchivoAdf] uncompress 5 error: {Nombre}");
			buf = sal.ToArray();
			pos = 0;
		}

		// Carga por partes: el archivo abierto (+0xb4) y la descompresión en curso (+0xb8).
		byte[] abierto;
		int abiertoPos;
		bool inflando;
		byte[] salida;
		int producido;

		/// <summary>vslot 0x38 (FUN_00401e3f) con nombre: reinicia, parte la ruta (FUN_004031c6), abre suelto (0x30, FUN_00401bd3) o dentro del
		/// .adf (0x2c, FUN_00401c8b, con la línea del nombre SIN carpeta) y da el primer paso; falso si no está. Sin .adf y sin suelto, error
		/// fatal («SeekInAdf CANNOT OPEN ADF»).</summary>
		public bool CargarPorPartes(string ruta, string carpeta, Func<string, byte[]> leer, byte[] adf)
		{
			Cerrar();
			var (dir, nom) = Partir(ruta, carpeta);
			Nombre = nom.Length > 0x7f ? nom[..0x7f] : nom;
			var et = Adf.Etiqueta(Nombre);
			if (!CargarSuelto(leer(dir + Nombre), et) && !BuscarEnAdf(et, adf))
				return false;
			return Paso();
		}

		/// <summary>vslot 0x28 (FUN_00401638): suelta el búfer y cierra.</summary>
		void Cerrar()
		{
			buf = Array.Empty<byte>();
			abierto = null;
			inflando = false;
			tamano = comprimido = pos = 0;
		}

		/// <summary>vslot 0x30 (FUN_00401bd3): el búfer mide el archivo; si mide más de 0x1f, lee su primera línea DENTRO del búfer (como
		/// FUN_00471a9f: sin los '\r' y con su 0 final, que pisa el '\n' o el byte 31): si es la línea buscada lee tamaño y comprimido (es un
		/// registro); si no, lo leído cuenta como línea + 1 bytes (0x20 si llegó al tope).</summary>
		bool CargarSuelto(byte[] d, byte[] et)
		{
			if (d == null)
				return false;
			abierto = d;
			abiertoPos = 0;
			tamano = d.Length;
			buf = new byte[tamano];
			if (tamano > 0x1f)
			{
				var f = new MemoryStream(d, false);
				var l = new List<byte>();
				var n = Adf.LeerLinea(f, l, 0x20);
				abiertoPos = (int)f.Position;
				l.CopyTo(buf);
				if (l.Count < buf.Length)
					buf[l.Count] = 0;
				if (n == 0x20)
					pos = 0x20;
				else if (n != 0 && l.Count == et.Length && l.SequenceEqual(et))
				{
					tamano = BitConverter.ToInt32(d, abiertoPos);
					comprimido = BitConverter.ToInt32(d, abiertoPos + 4);
					abiertoPos += 8;
				}
				else
					pos = n + 1;
			}

			return true;
		}

		/// <summary>vslot 0x2c (FUN_00401c8b): busca el registro y deja el archivo abierto en su parte comprimida, con el búfer de ese tamaño.
		/// Línea de 0x20 = fatal («SeekInAdf ADF CORRUPTED»).</summary>
		bool BuscarEnAdf(byte[] et, byte[] adf)
		{
			if (adf == null)
				throw new InvalidDataException("[ArchivoAdf] AdfObj SeekInAdf CANNOT OPEN ADF");
			var f = new MemoryStream(adf, false);
			var l = new List<byte>();
			var b = new byte[4];
			for (var n = Adf.LeerLinea(f, l, 0x20); n != 0; n = Adf.LeerLinea(f, l, 0x20))
			{
				if (n == 0x20)
					throw new InvalidDataException("[ArchivoAdf] AdfObj SeekInAdf ADF CORRUPTED");
				f.Read(b, 0, 4);
				tamano = BitConverter.ToInt32(b);
				f.Read(b, 0, 4);
				comprimido = BitConverter.ToInt32(b);
				var z = l.IndexOf(0);
				if ((z < 0 ? l.Count : z) == et.Length && l.Take(et.Length).SequenceEqual(et))
				{
					buf = new byte[comprimido];
					abierto = adf;
					abiertoPos = (int)f.Position;
					return true;
				}

				f.Seek(comprimido, SeekOrigin.Current);
			}

			Cerrar();
			return false;
		}

		/// <summary>vslot 0x38 (FUN_00401e3f) sin nombre: un paso más. Con el archivo abierto lee hasta 0x10000 bytes de lo que falte (el
		/// comprimido, o el tamaño si no hay) y sigue (verdadero) hasta completarlo; luego, si hay comprimido, descomprime por partes (0x34,
		/// FUN_00401f74, 0x40000 por paso). Falso = terminado.</summary>
		public bool Paso()
		{
			if (abierto != null)
			{
				var total = comprimido != 0 ? comprimido : tamano;
				var tramo = Math.Min(total - pos, 0x10000);
				var hay = Math.Max(0, Math.Min(tramo, abierto.Length - abiertoPos));
				Array.Copy(abierto, abiertoPos, buf, pos, hay);
				abiertoPos += hay;
				pos += tramo;
				if (pos < total)
					return true;
				abierto = null;
				pos = 0;
			}

			return (inflando || comprimido != 0) && Desempacar(0x40000);
		}

		/// <summary>vslot 0x34 (FUN_00401f74): descomprime hasta <paramref name="n"/> bytes más; verdadero mientras falte. Al empezar pasa
		/// lo comprimido (+0xa8) al flujo y lo deja en 0, así que, terminado, otro paso de <see cref="Paso"/> da falso. Al terminar lo
		/// descomprimido es el búfer y debe medir el tamaño («UnPak ERROR 4»).</summary>
		bool Desempacar(int n)
		{
			if (!inflando)
			{
				using var z = new ZLibStream(new MemoryStream(buf, 0, Math.Min(comprimido, buf.Length)), CompressionMode.Decompress);
				comprimido = 0;
				var m = new MemoryStream();
				z.CopyTo(m);
				salida = m.ToArray();
				if (salida.Length != tamano)
					throw new InvalidDataException($"[ArchivoAdf] UnPak ERROR 4: {Nombre}");
				producido = 0;
				inflando = true;
			}

			producido += Math.Min(n, tamano - producido);
			if (producido < tamano)
				return true;
			buf = salida;
			pos = 0;
			inflando = false;
			return false;
		}

		/// <summary>Los <paramref name="n"/> bytes desde la posición, sin moverla (lo que hace el exe al copiar de b0 + ac). NOTA DEL REMAKE:
		/// pasado el fin del búfer el exe copia memoria ajena; aquí se lanza error.</summary>
		public byte[] Mirar(int n)
		{
			if (n < 0 || pos < 0 || pos + n > buf.Length)
				throw new InvalidOperationException("[ArchivoAdf] copia fuera del búfer");
			return buf[pos..(pos + n)];
		}

		/// <summary>vslot 0x98 (FUN_004027c1).</summary>
		public void Saltar(int n) => pos += n;

		/// <summary>vslot 0x9c (FUN_004027ce).</summary>
		public void Posicionar(int n) => pos = n;

		/// <summary>vslot 0xa0 (FUN_004027db): desde el fin.</summary>
		public void DesdeElFin(int n) => pos = tamano + n;

		/// <summary>vslot 0xa4 (FUN_004027ee): ¿se acabó? (comparación sin signo).</summary>
		public bool Fin => (uint)pos >= (uint)tamano;

		/// <summary>vslot 0x40 (FUN_0040229a): copia hasta <paramref name="n"/> bytes (lo que quede) y avanza; verdadero si cabían todos.</summary>
		public bool Leer(byte[] destino, int n)
		{
			var resta = tamano - pos;
			if (resta < 0 || pos < 0)   // NOTA DEL REMAKE: el exe copia con tamaño negativo y truena, o lee memoria ajena antes del búfer
				throw new InvalidOperationException("[ArchivoAdf] lectura con la posición fuera del búfer");
			var m = Math.Min(n, resta);
			if (m > 0)
				Array.Copy(buf, pos, destino, 0, m);
			pos += m;
			return n <= resta;
		}

		byte[] Exacto(int n)
		{
			var b = new byte[4];
			if (!Leer(b, n))
				throw new Desborde();
			return b;
		}

		/// <summary>vslot 0x44 (FUN_004022df).</summary>
		public byte LeerU8() => Exacto(1)[0];

		/// <summary>vslot 0x48 (FUN_0040230d).</summary>
		public ushort LeerU16() => BitConverter.ToUInt16(Exacto(2));

		/// <summary>vslot 0x4c (FUN_0040233c).</summary>
		public uint LeerU32() => BitConverter.ToUInt32(Exacto(4));

		/// <summary>vslot 0x60 (FUN_00402454): como FUN_00471a9f sobre el búfer: termina en 0 o '\n', al llegar al tope (consume el tope y
		/// la cadena queda con tope − 1: el 0 pisa el último) o al fin (devuelve 0 pero deja lo leído); '\r' se descarta.</summary>
		public string LeerLinea(int tope)
		{
			var l = new List<byte>();
			var b = new byte[1];
			while (Leer(b, 1))
			{
				if (b[0] == 0 || b[0] == '\n')
					return System.Text.Encoding.Latin1.GetString(l.ToArray());
				if (b[0] == '\r')
					continue;
				l.Add(b[0]);
				if (l.Count == tope)
					return System.Text.Encoding.Latin1.GetString(l.ToArray(), 0, tope - 1);   // el 0 final pisa el último guardado
			}

			return System.Text.Encoding.Latin1.GetString(l.ToArray());   // fin sin terminador: el exe devuelve 0 y deja lo leído
		}
	}
}

namespace OpenArsenal.Motor.Infra
{
	/// <summary>AdfObj en escritura (vslots 0x64–0x94): reescribe un archivo de la carpeta actual con un búfer de 0x2000.</summary>
	public sealed class EscritorAdf : IEscrituraAdf
	{
		readonly ISistemaArchivosEscritura fs;
		readonly MemoryStream archivo = new();
		readonly byte[] buf = new byte[0x2000];
		int pos;

		public string Nombre { get; private set; }

		/// <summary>vslot 0x64 (FUN_004024a1): pone el nombre (vslot 8, hasta 0x7f) y crea el archivo vacío.</summary>
		public EscritorAdf(ISistemaArchivosEscritura fs, string nombre)
		{
			this.fs = fs;
			Nombre = nombre.Length > 0x7f ? nombre[..0x7f] : nombre;
			fs.Escribir(Nombre, Array.Empty<byte>());
		}

		/// <summary>vslot 0x68 (FUN_0040250d): copia al búfer y lo vuelca al archivo cada vez que se llena.</summary>
		public void Escribir(byte[] d, int n)
		{
			var i = 0;
			while (true)
			{
				if (pos >= buf.Length)
				{
					archivo.Write(buf, 0, pos);
					pos = 0;
				}

				var m = Math.Min(buf.Length - pos, n);
				Array.Copy(d, i, buf, pos, m);
				pos += m;
				n -= m;
				if (n == 0)
					break;
				i += m;
			}
		}

		/// <summary>vslots 0x6c/0x70/0x74 (FUN_00402584/00402593/004025a2); 0x78/0x7c/0x80/0x84 escriben lo mismo por partes.</summary>
		public void U8(byte v) => Escribir(new[] { v }, 1);

		public void U16(ushort v) => Escribir(BitConverter.GetBytes(v), 2);

		public void U32(uint v) => Escribir(BitConverter.GetBytes(v), 4);

		/// <summary>vslot 0x84 (FUN_004025f7): los tres bytes bajos.</summary>
		public void U24(uint v) => Escribir(BitConverter.GetBytes(v), 3);

		/// <summary>vslot 0x88 (FUN_00402628): la cadena con su 0.</summary>
		public void Cadena(string s)
		{
			var b = System.Text.Encoding.Latin1.GetBytes(s + "\0");
			Escribir(b, b.Length);
		}

		/// <summary>vslot 0x90 (FUN_00402680): vuelca lo que quede y cierra.</summary>
		public void Cerrar()
		{
			archivo.Write(buf, 0, pos);
			pos = 0;
			fs.Escribir(Nombre, archivo.ToArray());
		}

		/// <summary>vslot 0x94 (FUN_004026c2): cierra, renombra si se da un nombre (rename de Windows: no pisa) y lo empaqueta como
		/// registro (FUN_004028c6).</summary>
		public void CerrarEmpaquetado(string nuevo, string carpeta)
		{
			Cerrar();
			if (!string.IsNullOrEmpty(nuevo))
			{
				fs.Renombrar(Nombre, nuevo);
				Nombre = nuevo.Length > 0x7f ? nuevo[..0x7f] : nuevo;
			}

			Paquetes.Empaquetar(fs, Nombre, null, carpeta);
		}
	}

	/// <summary>Registros, paquetes .adu y actualización del .adf.</summary>
	public static class Paquetes
	{
		/// <summary>FUN_00402808: el registro de unos datos: si ya empiezan con «&lt;nombre&gt;» ofuscado y su 0, tal cual; si no, línea, tamaño,
		/// comprimido y el deflate. NOTA DEL REMAKE: el exe comprime con su zlib 1.1.3 (FUN_004018a4); aquí, el zlib de .NET: los bytes
		/// comprimidos pueden diferir, lo descomprimido es igual.</summary>
		public static byte[] Registro(string nombre, byte[] datos, int tamano)
		{
			var et = Adf.Etiqueta(nombre);
			var cero = Array.IndexOf(datos, (byte)0, 0, Math.Min(tamano, datos.Length));
			if (cero == et.Length && datos.AsSpan(0, cero).SequenceEqual(et))
				return datos[..tamano];
			var z = new MemoryStream();
			using (var c = new System.IO.Compression.ZLibStream(z, System.IO.Compression.CompressionLevel.Optimal, true))
				c.Write(datos, 0, tamano);
			return et.Concat(new byte[] { 0 }).Concat(BitConverter.GetBytes(tamano)).Concat(BitConverter.GetBytes((int)z.Length))
				.Concat(z.ToArray()).ToArray();
		}

		/// <summary>FUN_004028c6 (PakFile): reescribe un archivo de la carpeta como registro con el nombre dado (o el suyo). Carpeta y
		/// nombre por FUN_004031c6 con búferes de 100. Falso si no existe (el exe lo anota en error.trc).</summary>
		public static bool Empaquetar(ISistemaArchivosEscritura fs, string ruta, string nombre, string carpeta)
		{
			var (dir, nom) = Partir(ruta, carpeta);
			var d = fs.Leer(dir + nom);
			if (d == null)
				return false;
			fs.Escribir(dir + nom, Registro(string.IsNullOrEmpty(nombre) ? nom : nombre, d, d.Length));
			return true;
		}

		static (string, string) Partir(string ruta, string carpeta)
		{
			ruta = ruta.Length > 99 ? ruta[..99] : ruta;
			var corte = ruta.LastIndexOf('\\');
			if (corte < 0)
				corte = ruta.LastIndexOf(':');
			if (corte < 0)
				return (carpeta, ruta);
			var dir = ruta[..(corte + 1)];
			return (dir[0] != '\\' && (dir.Length < 2 || dir[1] != ':') ? carpeta + dir : dir, ruta[(corte + 1)..]);
		}

		/// <summary>FUN_004029ba: agrega a la lista los nombres de los registros de un paquete; falso si no existe o si una línea llega a
		/// 0x20 o no es «&lt;nombre&gt;» (lo leído hasta ahí queda en la lista).</summary>
		public static bool Nombres(byte[] paquete, ListaArchivos lista)
		{
			if (paquete == null)
				return false;
			var f = new MemoryStream(paquete, false);
			var l = new List<byte>();
			var b = new byte[4];
			for (var n = Adf.LeerLinea(f, l, 0x20); n != 0; n = Adf.LeerLinea(f, l, 0x20))
			{
				var nom = n == 0x20 ? null : MantenimientoArchivos.Cabecera(l.Concat(new byte[] { 0 }).ToArray());
				if (nom == null)
					return false;
				lista.AgregarTrasCursor(nom.Length > 0xfe ? nom[..0xfe] : nom);
				f.Read(b, 0, 4);
				f.Read(b, 0, 4);
				f.Seek(BitConverter.ToInt32(b), SeekOrigin.Current);
			}

			return true;
		}

		/// <summary>FUN_00402d92: mete al .adf un archivo suelto: lo abre como AdfObj (vslot 0x18, descomprime si es registro), borra del
		/// .adf los registros con el nombre <paramref name="nuevo"/> (o la ruta tal cual), anexa el registro con el nombre (el nuevo o el de
		/// la ruta sin carpeta; FUN_00402756 + FUN_00402808) y borra el archivo. Crea el .adf si no existe.</summary>
		public static void ActualizarEntrada(ISistemaArchivosEscritura fs, string archivo, string nuevo, string adf, string carpeta)
		{
			if (fs.Leer(adf) == null)
				fs.Escribir(adf, Array.Empty<byte>());
			if (fs.Leer(archivo) == null)
				return;
			var a = new ArchivoAdf();
			if (!a.AbrirSuelto(archivo, carpeta, fs.Leer))
				return;
			var d = fs.Leer(adf);
			Adf.Borrar(d, string.IsNullOrEmpty(nuevo) ? archivo : nuevo);
			var nombre = string.IsNullOrEmpty(nuevo) ? a.Nombre : nuevo.Length > 0x7f ? nuevo[..0x7f] : nuevo;
			fs.Escribir(adf, d.Concat(Registro(nombre, a.Contenido, a.Tamano)).ToArray());
			fs.Quitar(archivo);
		}

		/// <summary>FUN_00402e8d (instalar un paquete .adu): lee sus nombres; si es válido, borra del .adf esos nombres, le anexa el paquete,
		/// reescribe el paquete como recibo (u32 <paramref name="valor"/>, u32 hora, los nombres con su 0; los .mp3 además van a
		/// playlist.txt) y lo mete al .adf (FUN_00402d92). Si no, borra el paquete. La lista global queda vacía antes y, si falla, después.</summary>
		public static bool InstalarPaquete(ISistemaArchivosEscritura fs, string ruta, uint valor, uint hora, string carpeta, ListaArchivos lista)
		{
			const string adf = "arsenal2.adf";
			lista.Vaciar();
			if (Nombres(fs.Leer(ruta), lista))
			{
				var d = fs.Leer(adf);
				foreach (var n in lista.Elementos)
					if (d != null)
						Adf.Borrar(d, n);
				var paquete = fs.Leer(ruta);
				fs.Escribir(adf, (d ?? Array.Empty<byte>()).Concat(paquete).ToArray());
				var e = new EscritorAdf(fs, ruta);
				e.U32(valor);
				e.U32(hora);
				foreach (var n in lista.Elementos)
				{
					var p = n.LastIndexOf('.');
					if (p >= 0 && n[(p + 1)..] == "mp3")
						Bitacora.Linea(fs, "playlist.txt", n);
					e.Cadena(n);
				}

				e.Cerrar();
				ActualizarEntrada(fs, ruta, null, adf, carpeta);
				lista.Cursor = lista.Elementos.Count;
				return true;
			}

			lista.Vaciar();
			fs.Quitar(ruta);
			return false;
		}
	}
}
