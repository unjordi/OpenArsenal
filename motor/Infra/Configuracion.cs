namespace OpenArsenal.Motor.Infra
{
	/// <summary>La configuración del programa (DAT_004d35c0…DAT_004d3655, lo que guarda arsenal2.cfg) como sus bytes.</summary>
	public sealed class Configuracion
	{
		public const int Base = 0x4d35c0;
		public readonly byte[] Bytes = new byte[0x96];

		/// <summary>FUN_00459706: los valores por omisión. Vacía el perfil (+0x00, 0x1e) y el escenario (+0x1e, 0x1e) y la zona +0x46 (0x40);
		/// pone +0x3c = 0, +0x3d = 2, +0x3e = 1, +0x3f = 8, +0x40 = 0, +0x41 = 0x10, +0x42 = 100, +0x43 = 0x4b, +0x44 = 0x32, +0x45 = 0,
		/// +0x86 = 0x80, +0x87 = 0x40, +0x88 = 0x60, +0x89 = 0x32, +0x8c = 0 (4 bytes), +0x90 = 0x280 y +0x92 = 0x1e0 (u16) y +0x94 = 2. Lo
		/// demás (+0x8a, +0x8b, +0x95) queda como estaba.</summary>
		public void PorOmision()
		{
			System.Array.Clear(Bytes, 0x00, 0x1e);
			System.Array.Clear(Bytes, 0x1e, 0x1e);
			Bytes[0x3c] = 0; Bytes[0x3d] = 2; Bytes[0x3e] = 1; Bytes[0x3f] = 8; Bytes[0x40] = 0; Bytes[0x41] = 0x10;
			Bytes[0x42] = 100; Bytes[0x43] = 0x4b; Bytes[0x44] = 0x32; Bytes[0x45] = 0;
			System.Array.Clear(Bytes, 0x46, 0x40);
			System.Array.Clear(Bytes, 0x8c, 4);
			Bytes[0x86] = 0x80; Bytes[0x87] = 0x40; Bytes[0x88] = 0x60; Bytes[0x89] = 0x32;
			Bytes[0x90] = 0x80; Bytes[0x91] = 0x02; Bytes[0x92] = 0xe0; Bytes[0x93] = 0x01;
			Bytes[0x94] = 2;
		}

		/// <summary>+0x90/+0x92 (DAT_004d3650/52): la resolución de la partida; +0x94 (DAT_004d3654): los bytes por píxel.</summary>
		public short AnchoPantalla { get => System.BitConverter.ToInt16(Bytes, 0x90); set => System.BitConverter.GetBytes(value).CopyTo(Bytes, 0x90); }
		public short AltoPantalla { get => System.BitConverter.ToInt16(Bytes, 0x92); set => System.BitConverter.GetBytes(value).CopyTo(Bytes, 0x92); }

		public const string Archivo = "arsenal2.cfg";

		/// <summary>FUN_004597b3: abre arsenal2.cfg (suelto o en el .adf, FUN_004016a2) y lo lee; falso si no está. Los 0xc bytes de la
		/// versión se saltan; +0x00 y +0x1e (0x1e cada uno), los diez bytes +0x3c…+0x45 y la zona +0x46 (0x40); luego, cada sección solo si
		/// queda algo por leer (FUN_0040228d): +0x86…+0x88, +0x89, +0x8c (u32), +0x90 y +0x92 (u16) y +0x94.</summary>
		public bool Leer(ISistemaArchivos fs, string carpeta, byte[] adf)
		{
			var a = ArchivoAdf.Abrir(Archivo, carpeta, fs.Leer, adf);
			if (a == null)
				return false;
			var t = new byte[0x40];
			a.Leer(t, 0xc);
			Zona(a, 0x00, 0x1e);
			Zona(a, 0x1e, 0x1e);
			for (var i = 0x3c; i <= 0x45; i++)
				Bytes[i] = a.LeerU8();
			Zona(a, 0x46, 0x40);
			if (a.Restante != 0)
			{
				Bytes[0x86] = a.LeerU8();
				Bytes[0x87] = a.LeerU8();
				Bytes[0x88] = a.LeerU8();
			}

			if (a.Restante != 0)
				Bytes[0x89] = a.LeerU8();
			if (a.Restante != 0)
				System.BitConverter.GetBytes(a.LeerU32()).CopyTo(Bytes, 0x8c);
			if (a.Restante != 0)
			{
				AnchoPantalla = (short)a.LeerU16();
				AltoPantalla = (short)a.LeerU16();
			}

			if (a.Restante != 0)
				Bytes[0x94] = a.LeerU8();
			return true;
		}

		/// <summary>FUN_0040229a: hasta <paramref name="n"/> bytes de la zona (lo que quede del archivo).</summary>
		void Zona(ArchivoAdf a, int desde, int n)
		{
			var t = new byte[n];
			var antes = a.Restante;
			a.Leer(t, n);
			System.Array.Copy(t, 0, Bytes, desde, System.Math.Min(n, System.Math.Max(antes, 0)));
		}

		/// <summary>FUN_004599ac: graba arsenal2.cfg: la versión (DAT_004d35b4, 0xc), +0x00 y +0x1e, los diez bytes +0x3c…+0x45, +0x46 (0x40),
		/// +0x86…+0x89, +0x8c (u32), +0x90 y +0x92 (u16) y +0x94; lo cierra empaquetado como registro (FUN_004026c2 con nombre 0).</summary>
		public void Grabar(ISistemaArchivosEscritura fs, byte[] version, string carpeta)
		{
			var w = new EscritorAdf(fs, Archivo);
			w.Escribir(version, 0xc);
			w.Escribir(Bytes[0x00..0x1e], 0x1e);
			w.Escribir(Bytes[0x1e..0x3c], 0x1e);
			for (var i = 0x3c; i <= 0x45; i++)
				w.U8(Bytes[i]);
			w.Escribir(Bytes[0x46..0x86], 0x40);
			for (var i = 0x86; i <= 0x89; i++)
				w.U8(Bytes[i]);
			w.U32(System.BitConverter.ToUInt32(Bytes, 0x8c));
			w.U16((ushort)AnchoPantalla);
			w.U16((ushort)AltoPantalla);
			w.U8(Bytes[0x94]);
			w.CerrarEmpaquetado(null, carpeta);
		}
	}
}
