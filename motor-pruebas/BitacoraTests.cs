using System;
using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Bitácoras (Infra.Bitacora) con lo que escribe el stdio REAL del exe en el arnés (diferencial/windows.py emula CreateFileA/WriteFile;
	// prueba_adf.py, escrituras: bitacora): «a+» en modo texto quita un Ctrl-Z final y escribe '\n' como "\r\n".
	public class BitacoraTests
	{
		sealed class Disco : ISistemaArchivosEscritura
		{
			public readonly Dictionary<string, byte[]> A = new();
			public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string d) => null;
			public byte[] Leer(string r) => A.TryGetValue(r, out var d) ? d : null;
			public void Escribir(string r, byte[] d) => A[r] = d;
			public bool Quitar(string r) => A.Remove(r);
			public bool Renombrar(string a, string b) => throw new NotSupportedException();
		}

		static string T(byte[] b) => System.Text.Encoding.Latin1.GetString(b);

		[Fact]
		public void ComoElExe()
		{
			var fs = new Disco();
			fs.A["c.txt"] = new byte[] { (byte)'z', 0x1a };
			Bitacora.Linea(fs, "c.txt", "cz");
			Assert.Equal("zcz\r\n", T(fs.A["c.txt"]));
			Bitacora.Linea(fs, "a.txt", "tres\n");
			Assert.Equal("tres\r\n\r\n", T(fs.A["a.txt"]));
			Bitacora.Error(fs, "x", Bitacora.HoraUtc(0xffffffff));   // recortada a 0x7ffffffe
			Assert.Equal("2038/01/19-03h:14mn:06s\tx\r\n", T(fs.A["error.trc"]));
		}
	}
}
