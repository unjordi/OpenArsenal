using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Los archivos del juego vistos por el exe: carpetas (con _findfirst y GetFileAttributesA) y el .adf.</summary>
	public interface ISistemaArchivos
	{
		/// <summary>Las entradas de una carpeta (con su '\' final) en el orden de _findfirst/_findnext, con «.» y «..» si las hay, y sus
		/// atributos de Windows (0x10 carpeta, 2 oculto, 4 sistema, 0x100 temporal); null si la carpeta no existe.</summary>
		IEnumerable<(string Nombre, uint Atributos)> Carpeta(string dir);

		/// <summary>El contenido de un archivo; null si no existe.</summary>
		byte[] Leer(string ruta);
	}

	/// <summary>La lista de nombres del exe (DAT_004c7b40) con su cursor: <see cref="Cursor"/> = índice; -1 = cabeza, Count = cola. Nueva
	/// (FUN_0040f6d2: centinelas cabeza y cola enlazados, cursor en la cola, cuenta 0) queda vacía con el cursor en la cola.</summary>
	public sealed class ListaArchivos
	{
		public List<string> Elementos { get; } = new();
		public int Cursor { get; set; }

		/// <summary>FUN_004438e5: inserta tras el cursor (si el cursor es la cola, tras el último) y el cursor pasa al nuevo.</summary>
		public void AgregarTrasCursor(string s)
		{
			if (Cursor == Elementos.Count)
				Cursor = Elementos.Count - 1;
			Elementos.Insert(++Cursor, s);
		}

		/// <summary>FUN_00403111: ¿está el nombre (strcmp)? Recorre desde el primero; el cursor queda en el que coincide o, si no, en la cola.</summary>
		public bool Contiene(string nombre)
		{
			for (Cursor = 0; Cursor < Elementos.Count; Cursor++)
				if (string.CompareOrdinal(Elementos[Cursor], nombre) == 0)
					return true;
			return false;
		}

		/// <summary>FUN_00453d30: agrega tras el cursor (FUN_004438e5) los elementos de <paramref name="otra"/> desde su primero; el cursor de
		/// la otra queda en su cola.</summary>
		public void CopiarDe(ListaArchivos otra)
		{
			foreach (var e in otra.Elementos)
				AgregarTrasCursor(e);
			otra.Cursor = otra.Elementos.Count;
		}

		/// <summary>Vaciar con FUN_0040f723 desde el primero: el cursor queda en la cola.</summary>
		public void Vaciar()
		{
			Elementos.Clear();
			Cursor = 0;
		}
	}

	/// <summary>Listado de archivos del exe (lista global DAT_004c7b40, «FileList») y lo que corre sobre ella al arrancar.</summary>
	public static class Listado
	{
		/// <summary>FUN_00403411 (LoadResourceDirectory): llena <paramref name="lista"/> (sin la bandera 0x40 la vacía antes y pone el
		/// avance en 0) con los archivos que cumplen el patrón: 1 = de su carpeta (FUN_0040327a), 2 = del .adf (FUN_00402180); luego los pasa
		/// a minúsculas (FUN_0047195b), los ordena (FUN_00403151) salvo con 0x80 y les quita la extensión con 4 (FUN_004030fc). La carpeta
		/// y el patrón salen de FUN_004031c6 con la carpeta vacía por omisión. Devuelve el avance (DAT_004c7b98): por cada registro del .adf
		/// listado, 5 + comprimido + largo de su línea.</summary>
		/// <remarks>Lo nuevo entra tras el cursor (FUN_004438e5). Al terminar el cursor queda en el primero; con 4, en la cola si hay
		/// elementos (así un listado con 0x40 inserta tras el primero de la lista anterior).</remarks>
		public static long Listar(ListaArchivos lista, string patron, int banderas, string adf, ISistemaArchivos fs, long avance = 0)
		{
			if ((banderas & 0x40) == 0)
			{
				lista.Vaciar();
				avance = 0;
			}

			var (dir, pat) = Partir(patron);
			if ((banderas & 1) != 0)
				Carpeta(lista, pat, banderas, dir, fs);
			if ((banderas & 2) != 0)
				avance += BuscarEnAdf(lista, pat, banderas, fs.Leer(adf), fs);
			var l = lista.Elementos;
			for (var i = 0; i < l.Count; i++)
				l[i] = Minusculas(l[i]);
			if ((banderas & 0x80) == 0)
				Ordenar(l);
			lista.Cursor = 0;
			if ((banderas & 4) != 0 && l.Count > 0)
			{
				for (var i = 0; i < l.Count; i++)
				{
					var p = l[i].LastIndexOf('.');
					if (p >= 0)
						l[i] = l[i][..p];
				}

				lista.Cursor = l.Count;
			}

			return avance;
		}

		/// <summary>FUN_004031c6 con la carpeta del juego vacía: (carpeta hasta el último '\' o ':' inclusive, patrón de hasta 31).</summary>
		static (string, string) Partir(string ruta)
		{
			ruta = ruta.Length > 0x7f ? ruta[..0x7f] : ruta;
			var corte = ruta.LastIndexOf('\\');
			if (corte < 0)
				corte = ruta.LastIndexOf(':');
			var pat = corte < 0 ? ruta : ruta[(corte + 1)..];
			return (corte < 0 ? "" : ruta[..(corte + 1)], pat.Length > 0x1f ? pat[..0x1f] : pat);
		}

		/// <summary>FUN_0047195b: A–Z y 0xC0–0xDF a minúsculas.</summary>
		public static string Minusculas(string s) =>
			new(s.Select(c => c is >= 'A' and <= 'Z' or >= (char)0xC0 and <= (char)0xDF ? (char)(c + 0x20) : c).ToArray());

		/// <summary>FUN_0040327a: recorre la carpeta: con (banderas &amp; 0x110) == 0x110 agrega antes la carpeta misma; salta lo oculto,
		/// de sistema o temporal y lo que empieza con '.'. Sin 0x100: agrega los archivos que cumplen el patrón (FUN_004020f3) y, con 0x10,
		/// las carpetas con su '\'. Con 0x100: agrega con su carpeta los archivos que cumplen y entra a cada carpeta si la ruta cabe en 0x80.</summary>
		static void Carpeta(ListaArchivos lista, string patron, int banderas, string dir, ISistemaArchivos fs)
		{
			if ((banderas & 0x110) == 0x110)
				lista.AgregarTrasCursor(dir);
			var entradas = fs.Carpeta(dir);
			if (entradas == null)
				return;
			foreach (var (nombre, atr) in entradas)
			{
				if ((atr & 0x106) != 0 || nombre.StartsWith('.'))
					continue;
				var carpeta = (atr & 0x10) != 0;
				if ((banderas & 0x100) == 0)
				{
					if (!carpeta)
					{
						if (Adf.Comodin(nombre, patron))
							lista.AgregarTrasCursor(nombre);
					}
					else if ((banderas & 0x10) != 0)
						lista.AgregarTrasCursor(nombre + "\\");
				}
				else if (!carpeta)
				{
					if (Adf.Comodin(nombre, patron))
						lista.AgregarTrasCursor(dir + nombre);   // en modo recursivo agrega la ruta (FUN_004719bb: carpeta + nombre)
				}
				else if (nombre.Length + 1 + dir.Length < 0x80)
					Carpeta(lista, patron, banderas, dir + nombre + "\\", fs);
			}
		}

		/// <summary>FUN_00402180 (FindInAdf): agrega los nombres de los registros que cumplen el patrón (sin los que empiezan con '~' si
		/// hay 0x20) cuando no hay un archivo suelto con ese nombre; devuelve el avance. Línea de 0x1e bytes = error fatal.</summary>
		static long BuscarEnAdf(ListaArchivos lista, string patron, int banderas, byte[] adf, ISistemaArchivos fs)
		{
			long avance = 0;
			if (adf == null)
				return 0;
			var f = new MemoryStream(adf, false);
			var l = new List<byte>();
			var b = new byte[4];
			for (var n = Adf.LeerLinea(f, l, 0x1e); n != 0; n = Adf.LeerLinea(f, l, 0x1e))
			{
				if (n == 0x1e)
					throw new InvalidDataException("[Archivos] ADF CORRUPTED FindInAdf");
				f.Read(b, 0, 4);
				f.Read(b, 0, 4);
				var c = BitConverter.ToInt32(b);
				var d = l.Select(x => (byte)(x - 0x42)).ToList();
				var z = d.IndexOf(0, Math.Min(1, d.Count));   // FUN_004719f0 desofusca toda la línea; el nombre empieza en el segundo byte
				var nombre = System.Text.Encoding.Latin1.GetString(d.Skip(1).Take(Math.Max(0, (z < 0 ? n : Math.Min(z, n)) - 1)).ToArray());
				if (nombre.Length > n - 2)
					nombre = nombre[..Math.Max(0, n - 2)];
				if (Adf.Comodin(nombre, patron) && (nombre.Length == 0 || nombre[0] != '~' || (banderas & 0x20) == 0) && fs.Leer(nombre) == null)
				{
					lista.AgregarTrasCursor(nombre.Length > 0xfe ? nombre[..0xfe] : nombre);
					avance += 5 + c + n;
				}

				f.Seek(c, SeekOrigin.Current);
			}

			return avance;
		}

		/// <summary>FUN_00403151: el ordenamiento del exe sobre su lista enlazada: en cada pasada toma cada elemento, lo quita (FUN_00421e49),
		/// avanza mientras el siguiente sea menor (strcmp) y lo reinserta antes (FUN_0045c8a3); repite mientras alguno se mueva.</summary>
		static void Ordenar(List<string> l)
		{
			if (l.Count <= 1)
				return;
			bool movido;
			do
			{
				movido = false;
				var cursor = 0;
				do
				{
					var s = l[cursor];
					l.RemoveAt(cursor);
					while (cursor != l.Count && Cmp(s, l[cursor]) >= 1)
					{
						movido = true;
						cursor++;
					}

					l.Insert(cursor, s);
					if (cursor != l.Count)
						cursor++;
				}
				while (cursor != l.Count);
			}
			while (movido);
		}

		static int Cmp(string a, string b)
		{
			for (var i = 0; ; i++)
			{
				int x = i < a.Length ? (byte)a[i] : 0, y = i < b.Length ? (byte)b[i] : 0;
				if (x != y)
					return x - y;
				if (x == 0)
					return 0;
			}
		}
	}
}

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Los archivos del juego con escritura (lo que hace el mantenimiento al arrancar).</summary>
	public interface ISistemaArchivosEscritura : ISistemaArchivos
	{
		void Escribir(string ruta, byte[] datos);

		/// <summary>remove: falso si no existe.</summary>
		bool Quitar(string ruta);

		/// <summary>rename: falso si el origen no existe o el destino ya existe.</summary>
		bool Renombrar(string origen, string destino);

		/// <summary>FUN_00491cb6(ruta, 0x80) (chmod de escritura): quita el atributo de sólo lectura; falso si no existe.</summary>
		bool QuitarSoloLectura(string ruta) => Leer(ruta) != null;
	}

	/// <summary>El mantenimiento de archivos al arrancar (FUN_00403803).</summary>
	public static class MantenimientoArchivos
	{
		/// <summary>FUN_00403620: el nombre que trae un archivo en su primera línea («&lt;nombre&gt;» ofuscado, FUN_004019c9); null si no
		/// existe, la línea está vacía o llega a 0x20, o no tiene esa forma.</summary>
		public static string Cabecera(byte[] archivo)
		{
			if (archivo == null)
				return null;
			var l = new List<byte>();
			var n = Adf.LeerLinea(new MemoryStream(archivo, false), l, 0x20);
			if (n == 0 || n == 0x20)
				return null;
			var d = l.Select(b => (byte)(b - 0x42)).ToArray();
			var z = Array.IndexOf(d, (byte)0);
			if (z >= 0)
				d = d[..z];
			if (d.Length == 0 || d[0] != '<')
				return null;
			var resto = d[1..Math.Min(d.Length, 30)];
			var cierre = Array.IndexOf(resto, (byte)'>');
			return cierre < 0 ? null : System.Text.Encoding.Latin1.GetString(resto, 0, cierre);
		}

		/// <summary>FUN_00403803: renombra los .apf y .gam sueltos a su nombre de cabecera, integra los .gam al .far, lo mismo con los .map,
		/// y deja el .far con a lo más 50 .agf (FUN_00403763).</summary>
		public static void AlArrancar(ISistemaArchivosEscritura fs)
		{
			RenombrarSueltos(fs, "*.apf");
			RenombrarSueltos(fs, "*.gam");
			IntegrarSueltos(fs, "*.gam", "arsenal2.far");
			RenombrarSueltos(fs, "*.map");
			IntegrarSueltos(fs, "*.map", "arsenal2.far");
			TopeDeEscenarios(fs, "arsenal2.far");
		}

		/// <summary>FUN_00403674: cada archivo suelto del patrón (listado ordenado) cuya cabecera nombra a otro archivo se renombra a ese
		/// nombre (si ya existe, el exe no lo hace).</summary>
		public static void RenombrarSueltos(ISistemaArchivosEscritura fs, string patron)
		{
			var l = new ListaArchivos();
			Listado.Listar(l, patron, 1, "arsenal2.adf", fs);
			foreach (var r in l.Elementos)
			{
				var c = Cabecera(fs.Leer(r));
				if (c != null && c != r)
					fs.Renombrar(r, c);
			}
		}

		/// <summary>FUN_004036f4: cada archivo suelto del patrón con cabecera se integra al .adf <paramref name="adf"/> con
		/// FUN_00402e67 (se borran del .adf sus registros, se le anexa el archivo y el archivo se borra).</summary>
		public static void IntegrarSueltos(ISistemaArchivosEscritura fs, string patron, string adf)
		{
			var l = new ListaArchivos();
			Listado.Listar(l, patron, 1, "arsenal2.adf", fs);
			foreach (var r in l.Elementos)
				if (Cabecera(fs.Leer(r)) != null)
				{
					var d = fs.Leer(adf);
					if (d != null)
						Adf.Borrar(d, r);
					fs.Escribir(adf, Adf.Anexar(d ?? Array.Empty<byte>(), fs.Leer(r)));
					fs.Quitar(r);
				}
		}

		/// <summary>FUN_00403763: con más de 50 .agf en el .adf (en su orden, sin los que hay sueltos) borra los primeros hasta dejar 50; luego,
		/// si lo borrado ('~') del .adf pesa más de 1 000 000 (avance del listado), lo limpia (FUN_00402b23).</summary>
		public static void TopeDeEscenarios(ISistemaArchivosEscritura fs, string adf)
		{
			var l = new ListaArchivos();
			Listado.Listar(l, "*.agf", 0x82, adf, fs);
			var d = fs.Leer(adf);
			for (var i = 0; l.Elementos.Count - i > 0x32; i++)
				if (d != null)
					Adf.Borrar(d, l.Elementos[i]);
			if (d != null)
				fs.Escribir(adf, d);
			var avance = Listado.Listar(l, "~*.*", 2, adf, fs);
			if (l.Elementos.Count != 0 && avance > 1000000)
				fs.Escribir(adf, Adf.Limpiar(fs.Leer(adf)));
		}
	}
}

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Utilidades de archivos del exe.</summary>
	public static class UtilArchivos
	{
		/// <summary>FUN_00452639: cada '/' pasa a '\'.</summary>
		public static string Barras(string ruta) => ruta.Replace('/', '\\');

		/// <summary>FUN_0040358b: crea (o vacía) el archivo, escribe «write_test» y lo borra; verdadero si se escribieron los 10 bytes.</summary>
		public static bool PruebaDeEscritura(ISistemaArchivosEscritura fs, string ruta)
		{
			fs.Escribir(ruta, System.Text.Encoding.Latin1.GetBytes("write_test"));
			fs.Quitar(ruta);
			return true;
		}

		/// <summary>FUN_00403530 (UnProtectFiles): a cada archivo de la carpeta (listado «*.*», en minúsculas) le quita el sólo lectura; si
		/// falla, lo anota en error.trc (en Windows no falla: el listado solo trae archivos que existen y no distingue mayúsculas).</summary>
		public static void Desproteger(ISistemaArchivosEscritura fs, DateTime ahora)
		{
			var l = new ListaArchivos();
			Listado.Listar(l, "*.*", 1, "arsenal2.adf", fs);
			foreach (var r in l.Elementos)
				if (!fs.QuitarSoloLectura(r))
					Bitacora.Error(fs, $"UnProtectFiles {r} FAILED", ahora);
		}

		/// <summary>FUN_004035ce: error fatal si el archivo no existe («FILE %s NOT FOUND in directory %s»).</summary>
		public static void Exigir(ISistemaArchivos fs, string ruta)
		{
			if (fs.Leer(ruta) == null)
				throw new InvalidDataException($"[Archivos] FILE {ruta} NOT FOUND");
		}
	}

	/// <summary>El estado de archivos al arrancar: sin barra de carga (DAT_004c7b54 = 0), avance 1 de 1 (DAT_004c7b94,
	/// DAT_004b71a0) y la carpeta del juego vacía (DAT_004c7b9c).</summary>
	public sealed class EstadoArchivos
	{
		// FUN_00403845 deja el estado así al arrancar
		public int BarraDeCarga { get; set; }
		public int Avance { get; set; } = 1;
		public int AvanceTotal { get; set; } = 1;
		public string Carpeta { get; set; } = "";

		/// <summary>DAT_004d6602 (short): contador de FUN_004720cd.</summary>
		public int ContadorTemporal { get; set; }

		/// <summary>FUN_004720cd: «arsen%03i.tmp» con el contador ANTES de sumarle 1 (medido en el ensamblador; el decompilado lo pierde);
		/// más de 999 (sin signo) vuelve a 0.</summary>
		public string NombreTemporal()
		{
			var n = (ushort)ContadorTemporal > 999 ? 0 : (ushort)ContadorTemporal;
			ContadorTemporal = (short)(n + 1);
			return $"arsen{n:000}.tmp";
		}
	}
}
