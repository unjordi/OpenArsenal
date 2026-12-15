using System;
using System.Collections.Generic;
using System.IO;

namespace OpenArsenal.Logica.Puntuacion
{
	// LIBRO DE RÉCORDS (archivo "records" del original).
	//  · Formato (lector FUN_00465825, escritor FUN_0046591d): u16 cantidad y, por entrada, char[20] nombre, u8, u8, char[18] ciudad,
	//    u8, u8 y u32 puntos (little-endian). Los char[n] se guardan enteros, también lo que quede tras el 0. El escritor guarda a lo
	//    más 100 entradas (las primeras).
	//  · Insertar (FUN_00465a2b → ~FUN_0045c8a3): mete la entrada ANTES de la posición del cursor de la lista.
	//  · Alta (FUN_00465a84): carga, avanza el cursor mientras el puntaje nuevo sea MENOR (con signo) que el de la entrada (orden descendente; con
	//    empate el nuevo queda delante), inserta, guarda; el puesto (DAT_004c3b40) = cuántas lo superan, −1 si pasa de 99.
	//  ENTRADA del alta (FUN_00463ad6, al abrir la pantalla de fin, por cada campamento activo con la puntuación máxima DAT_004d4294 ≠ 0):
	//    nombre = el del jefe (registro +0x15), B1 = su rango (+0x49), B2 = su ideología (+0x4a), ciudad = la del campamento
	//    (0x4c83b8 + 0x20·i), B3 = grado de la partida (FUN_004625b9), B4 = estrellas (FUN_004625d0), puntos = la máxima.
	public sealed class LibroRecords
	{
		public const int Tope = 100, PuestoFuera = -1;

		public sealed class Entrada
		{
			public byte[] Nombre = new byte[20], Ciudad = new byte[18];
			public byte B1, B2, B3, B4;
			public uint Puntos;
		}

		public static Entrada Crear(string nombre, int rango, int ideologia, string ciudad, int grado, int estrellas, int puntos) => new Entrada
		{
			Nombre = Latin1(nombre ?? "", 20), B1 = (byte)rango, B2 = (byte)ideologia, Ciudad = Latin1(ciudad ?? "", 18),
			B3 = (byte)grado, B4 = (byte)estrellas, Puntos = (uint)puntos,
		};

		public readonly List<Entrada> Entradas = new List<Entrada>();

		public static LibroRecords Leer(byte[] archivo)
		{
			var l = new LibroRecords();
			if (archivo == null || archivo.Length < 2)
				return l;
			var r = new BinaryReader(new MemoryStream(archivo));
			for (int n = r.ReadUInt16(), k = 0; k < n; k++)
				l.Entradas.Add(new Entrada { Nombre = r.ReadBytes(20), B1 = r.ReadByte(), B2 = r.ReadByte(), Ciudad = r.ReadBytes(18),
					B3 = r.ReadByte(), B4 = r.ReadByte(), Puntos = r.ReadUInt32() });
			return l;
		}

		public byte[] Escribir()
		{
			var ms = new MemoryStream();
			var w = new BinaryWriter(ms);
			var n = Math.Min(Entradas.Count, Tope);
			w.Write((ushort)n);
			for (var k = 0; k < n; k++)
			{
				var e = Entradas[k];
				w.Write(e.Nombre, 0, 20); w.Write(e.B1); w.Write(e.B2);
				w.Write(e.Ciudad, 0, 18); w.Write(e.B3); w.Write(e.B4);
				w.Write(e.Puntos);
			}
			return ms.ToArray();
		}

		// LIBRO POR DEFECTO (FUN_0046604f): si el archivo no se puede leer, se crean estas 10 entradas (nombre, B1, B2, ciudad, B3, B4,
		// puntos; textos en Latin-1) insertando cada una delante de la anterior, y se guarda.
		static readonly (string Nombre, byte B1, byte B2, string Ciudad, byte B3, byte B4, int Puntos)[] PorDefecto =
		{
			("Adolf Dupont", 10, 0, "Koursk", 0, 0, -52784),
			("Napol\u00e9on", 0x10, 1, "Austerlitz", 1, 0, -21149),
			("J.R Ewing", 9, 2, "Dallas", 2, 0, -15447),
			("Pokemon", 7, 4, "Machu Pichu", 4, 0, 0x8ca),
			("Jean Valjean", 5, 2, "Cayenne", 5, 1, 0x19fa),
			("Albator", 6, 9, "Alpha Centaurus", 5, 2, 0x1de6),
			("superman", 0xb, 6, "Gotham", 5, 3, 0x25f1),
			("Phil Etting", 0xd, 7, "Seatle", 6, 0, 10000),
			("Romuald Genevois", 0xe, 8, "Besan\u00e7on", 7, 0, 20000),
			("\u00c9ric Mathiault", 0xf, 9, "Montr\u00e9al", 8, 0, 50000),
		};

		static byte[] Latin1(string t, int n)
		{
			var b = new byte[n];
			for (var i = 0; i < t.Length && i < n - 1; i++)
				b[i] = (byte)t[i];
			return b;
		}

		public static LibroRecords Predeterminado()
		{
			var l = new LibroRecords();
			foreach (var d in PorDefecto)
				l.Entradas.Insert(0, new Entrada { Nombre = Latin1(d.Nombre, 20), B1 = d.B1, B2 = d.B2, Ciudad = Latin1(d.Ciudad, 18),
					B3 = d.B3, B4 = d.B4, Puntos = (uint)d.Puntos });
			return l;
		}

		// devuelve el puesto (0 = el primero) o −1 si pasa de 99
		/// <summary>FUN_00465a84: alta en el libro (inserción FUN_00465a2b); devuelve el puesto (−1 fuera de los 100).</summary>
		public int Alta(Entrada e)
		{
			var i = 0;
			while (i < Entradas.Count && (int)e.Puntos < (int)Entradas[i].Puntos)
				i++;
			Entradas.Insert(i, e);
			return i > 99 ? PuestoFuera : i;
		}
	}
}
