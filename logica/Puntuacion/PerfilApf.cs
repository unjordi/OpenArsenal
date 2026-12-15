using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace OpenArsenal.Logica.Puntuacion
{
	// PERFIL DEL JUGADOR .apf (el archivo del original, docs/formatos.md §Perfil). Bytes ↔ campos, sin E/S (el archivo lo abre el adaptador).
	//  · Contenedor V2: "<nombre>" con cada byte +0x42 · u8 bandera · u32 tamaño · u32 comprimido · zlib clásica nivel 6 (ZlibClasico;
	//    reproduce byte a byte los perfiles reales, prueba PerfilApfTests).
	//  · Contenido en el orden de su escritor FUN_0045cfe8 (y su lector FUN_0045d321): u16 0x90 · char[12] firma · char[30] nombre del archivo
	//    · char[20] jugador · char[20] nacionalidad · char[30] último escenario · 6 × u8 (+4 = RANGO) · u32 TOTAL (0x4d40b0) · i32 REPUTACIÓN
	//    (0x4d40b4) · 6 × u8 (diplomacia + fecha) · 3 × u16 amonestaciones/degradaciones/prisiones · u32 acumulado (0x4d40c4) · u16 0x1c +
	//    u16 n + n × (u32 puntos, u32 segundos, char[18] ciudad) = CITACIONES · u16 8 + u16 n + n × (u8 tipo, u8 nivel_of, u8 nivel_def,
	//    u16 nombre) = VETERANOS.
	//  · Los char[n] se copian enteros (FUN_0040250d copia n bytes, también lo que quede tras el 0) → se guardan como bytes crudos.
	//  · Nombre de un perfil nuevo (FUN_0045d2a1): "<jugador>%02u.apf", el primer número libre.
	public sealed class PerfilApf
	{
		public byte[] Firma = Campo("ARSENAL2.D", 12), Archivo = new byte[30], Jugador = new byte[20], Nacionalidad = new byte[20], Ultimo = new byte[30];
		public byte[] Bytes6 = new byte[6], DiploFecha = new byte[6];
		public uint Total, Acumulado;
		public int Reputacion;
		public ushort Amonestaciones, Degradaciones, Prisiones;
		public readonly List<(uint Puntos, uint Segundos, byte[] Ciudad)> Citaciones = new();
		// FUN_004651f3: apila un veterano al FINAL de la lista enlazada global DAT_004d40cc — new de 12 bytes
		//     (3×u8 + u16 + puntero de cola), recorre hasta el último nodo y enlaza ahí (si la lista está vacía, el
		//     nuevo nodo es la cabeza). Aquí esa lista es un List<T> que preserva el orden de inserción (= al final).
		public readonly List<(byte Tipo, byte NivelOf, byte NivelDef, ushort Nombre)> Veteranos = new();
		public byte Bandera;

		public int Rango { get => Bytes6[4]; set => Bytes6[4] = (byte)value; }
		// contadores de diplomacia (0x4d40b8–ba, −5…5): los usa Diplomacia.Personalidad
		public sbyte Generosidad { get => (sbyte)DiploFecha[0]; set => DiploFecha[0] = (byte)value; }
		public sbyte Valentia { get => (sbyte)DiploFecha[1]; set => DiploFecha[1] = (byte)value; }
		public sbyte Lealtad { get => (sbyte)DiploFecha[2]; set => DiploFecha[2] = (byte)value; }

		/// <summary>FUN_0045d869 (al arrancar): el perfil en curso en blanco con el jugador «New Player» y la nacionalidad «AMERICAN»; luego
		/// FUN_0045d821 carga el de la configuración si lo hay.</summary>
		public static PerfilApf Inicial() => new() { Jugador = Campo("New Player", 20), Nacionalidad = Campo("AMERICAN", 20) };

		public static byte[] Campo(string s, int n)
		{
			var b = new byte[n];
			var t = Encoding.Latin1.GetBytes(s);
			Array.Copy(t, b, Math.Min(n - 1, t.Length));
			return b;
		}

		public static string Texto(byte[] b)
		{
			var i = Array.IndexOf(b, (byte)0);
			return Encoding.Latin1.GetString(b, 0, i < 0 ? b.Length : i);
		}

		// FUN_0045d2a1: el jugador truncado a 23 caracteres, el número = CUÁNTOS archivos calzan con "<jugador>??.apf" (~FUN_00403411 con 5:
		// disco y arsenal2.adf; con más de 99, 0), en "%s%02u.apf" (con huecos en la numeración repite un número existente, como el exe).
		public static string NombreNuevo(string jugador, Func<string, int> cuantos)
		{
			var j = jugador.Length > 23 ? jugador[..23] : jugador;
			var k = cuantos(j + "??.apf");
			return $"{j}{(uint)(k > 99 ? 0 : k):00}.apf";   // más de 99: el 00
		}

		// ---------- contenedor ----------
		public static (string Nombre, byte Bandera, byte[] Contenido) Desenvolver(byte[] d)
		{
			var i = 0;
			while (i < d.Length && d[i] - 0x42 != '>')
				i++;
			if (i + 10 > d.Length || d[0] - 0x42 != '<')
				throw new InvalidDataException("no es un contenedor V2");
			var nombre = new StringBuilder();
			for (var k = 1; k < i; k++)
				nombre.Append((char)(byte)(d[k] - 0x42));
			var tam = BitConverter.ToInt32(d, i + 2);
			var comp = BitConverter.ToInt32(d, i + 6);
			using var ms = new MemoryStream(d, i + 10, comp);
			using var zs = new ZLibStream(ms, CompressionMode.Decompress);
			using var o = new MemoryStream();
			zs.CopyTo(o);
			var c = o.ToArray();
			if (c.Length < tam)
				throw new InvalidDataException("contenido truncado");
			Array.Resize(ref c, tam);
			return (nombre.ToString(), d[i + 1], c);
		}

		public static byte[] Envolver(string nombre, byte bandera, byte[] contenido)
		{
			var z = ZlibClasico.Comprimir(contenido);   // no ZLibStream: en Linux usa la libz del sistema (zlib-ng en CachyOS comprime distinto)
			var o = new MemoryStream();
			foreach (var ch in "<" + nombre + ">")
				o.WriteByte((byte)(ch + 0x42));
			o.WriteByte(bandera);
			o.Write(BitConverter.GetBytes(contenido.Length), 0, 4);
			o.Write(BitConverter.GetBytes(z.Length), 0, 4);
			o.Write(z, 0, z.Length);
			return o.ToArray();
		}

		// ---------- contenido ----------
		// FUN_004304cf lee esta misma cabecera a la configuración 0x4c9400: Jugador → +0x268, Nacionalidad → +0x288,
		// Bytes6[0..5] → +0x2a9, +0x2a8, +0x25d, (descarta), +0x25e, +0x25f, Total → +0x260, Acumulado → +0x264.
		// FUN_0045d321: las marcas u16 (0x90, 0x1c, 8) se leen sin mirarlas; el byte +3 de los 6 (Bytes6[3]) pasa a ser el índice de la
		// nacionalidad en la lista de nacionalidades (~FUN_00443250, 0 si no está; nacion = null lo deja como viene); las citaciones de un
		// perfil con firma anterior a "ARSENAL 2.6" (strcmp) son (u8 grado, u8, u32 puntos, char[18]): segundos 0 y, con grado > 8, los
		// puntos = el umbral de ese grado (tabla 0x4c3e68).
		/// <summary>Lo que FUN_004304cf deja en la configuración 0x4c9400 al leer el perfil: nombre del jugador (+0x268) y nacionalidad (+0x288),
		/// los cinco bytes de Bytes6 que usa (color +0x2a9, nación +0x2a8, comandante +0x25d, rango +0x25e, ideología +0x25f; Bytes6[3], la base
		/// de nombres, no) y los totales (+0x260, +0x264).</summary>
		public sealed class OpcionesDelPerfil
		{
			public byte[] Jugador, Nacionalidad;
			public byte Color, Nacion, Comandante, Rango, Ideologia;
			public uint Total, Acumulado;
		}

		/// <summary>FUN_004304cf sobre este perfil.</summary>
		public OpcionesDelPerfil Opciones() => new OpcionesDelPerfil
		{
			Jugador = (byte[])Jugador.Clone(), Nacionalidad = (byte[])Nacionalidad.Clone(),
			Color = Bytes6[0], Nacion = Bytes6[1], Comandante = Bytes6[2], Rango = Bytes6[4], Ideologia = Bytes6[5],
			Total = Total, Acumulado = Acumulado,
		};

		/// <summary>FUN_0045d321: lee un perfil .apf (con la lista de nacionalidades para su índice).</summary>
		public static PerfilApf Leer(byte[] archivo, Func<byte[], byte> nacion = null)
		{
			var (_, bandera, c) = Desenvolver(archivo);
			var r = new BinaryReader(new MemoryStream(c));
			var p = new PerfilApf { Bandera = bandera };
			r.ReadUInt16();
			p.Firma = r.ReadBytes(12);
			p.Archivo = r.ReadBytes(30);
			p.Jugador = r.ReadBytes(20);
			p.Nacionalidad = r.ReadBytes(20);
			p.Ultimo = r.ReadBytes(30);
			p.Bytes6 = r.ReadBytes(6);
			p.Total = r.ReadUInt32();
			p.Reputacion = r.ReadInt32();
			p.DiploFecha = r.ReadBytes(6);
			p.Amonestaciones = r.ReadUInt16();
			p.Degradaciones = r.ReadUInt16();
			p.Prisiones = r.ReadUInt16();
			p.Acumulado = r.ReadUInt32();
			if (nacion != null)
				p.Bytes6[3] = nacion(p.Nacionalidad);
			var vieja = string.CompareOrdinal(Texto(p.Firma), "ARSENAL 2.6") < 0;
			r.ReadUInt16();
			for (int n = r.ReadUInt16(), k = 0; k < n; k++)
				if (vieja)
				{
					var grado = r.ReadByte();
					r.ReadByte();
					var pu = r.ReadUInt32();
					if (grado > 8)
						pu = (uint)Carrera.Grados[grado].Umbral;
					p.Citaciones.Add((pu, 0, r.ReadBytes(18)));
				}
				else
					p.Citaciones.Add((r.ReadUInt32(), r.ReadUInt32(), r.ReadBytes(18)));
			r.ReadUInt16();
			for (int n = r.ReadUInt16(), k = 0; k < n; k++)
				p.Veteranos.Add((r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadUInt16()));
			return p;
		}

		// FUN_0045cfe8: la firma que escribe es siempre la del exe ("ARSENAL2.D"), no la leída
		public byte[] Contenido()
		{
			var ms = new MemoryStream();
			var w = new BinaryWriter(ms);
			w.Write((ushort)0x90);
			foreach (var (b, n) in new[] { (Campo("ARSENAL2.D", 12), 12), (Archivo, 30), (Jugador, 20), (Nacionalidad, 20), (Ultimo, 30), (Bytes6, 6) })
				w.Write(Ajustar(b, n));
			w.Write(Total);
			w.Write(Reputacion);
			w.Write(Ajustar(DiploFecha, 6));
			w.Write(Amonestaciones);
			w.Write(Degradaciones);
			w.Write(Prisiones);
			w.Write(Acumulado);
			w.Write((ushort)0x1c);
			w.Write((ushort)Citaciones.Count);
			foreach (var (pu, se, ci) in Citaciones)
			{
				w.Write(pu);
				w.Write(se);
				w.Write(Ajustar(ci, 18));
			}

			w.Write((ushort)8);
			w.Write((ushort)Veteranos.Count);
			foreach (var (t, of, de, no) in Veteranos)
			{
				w.Write(t);
				w.Write(of);
				w.Write(de);
				w.Write(no);
			}

			return ms.ToArray();
		}

		public byte[] Escribir() => Envolver(Texto(Archivo), Bandera, Contenido());

		static byte[] Ajustar(byte[] b, int n)
		{
			var r = new byte[n];
			Array.Copy(b, r, Math.Min(n, b.Length));
			return r;
		}

		// ---------- ↔ estado de la carrera del remake ----------
		public Carrera.Estado AEstado()
		{
			var e = new Carrera.Estado { Rango = Rango, Total = (int)Total, Reputacion = Reputacion, Amonestaciones = Amonestaciones,
				Degradaciones = Degradaciones, Prisiones = Prisiones, Liberacion = (DiploFecha[3], DiploFecha[4], DiploFecha[5]) };
			foreach (var (pu, se, ci) in Citaciones)
				e.Citaciones.Add(((int)pu, (int)se, Texto(ci)));
			return e;
		}

		// vuelca el estado sobre este perfil; lo que el remake no maneja (nacionalidad, diplomacia, acumulado, veteranos…) se conserva
		public void DesdeEstado(Carrera.Estado e)
		{
			Rango = e.Rango;
			Total = (uint)e.Total;
			Reputacion = e.Reputacion;
			Amonestaciones = (ushort)e.Amonestaciones;
			Degradaciones = (ushort)e.Degradaciones;
			Prisiones = (ushort)e.Prisiones;
			(DiploFecha[3], DiploFecha[4], DiploFecha[5]) = e.Liberacion;
			var viejas = new List<(uint, uint, byte[])>(Citaciones);
			Citaciones.Clear();
			foreach (var (pu, se, ci) in e.Citaciones)
			{
				// la ciudad se conserva cruda (bytes tras el 0) si no cambió
				var cruda = viejas.Find(v => v.Item1 == (uint)pu && v.Item2 == (uint)se && Texto(v.Item3) == ci).Item3;
				Citaciones.Add(((uint)pu, (uint)se, cruda ?? Campo(ci, 18)));
			}
		}
	}
}
