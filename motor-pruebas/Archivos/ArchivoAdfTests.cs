using System;
using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// AdfObj (Infra.ArchivoAdf) con valores del exe (FUN_0040157d + vslots 0x14/0x40/0x44/0x48/0x60 en Unicorn con sus archivos en memoria,
	// diferencial/prueba_adf.py): el .adf es el de AdfTests (origin.txt + arsen2_002.adu) y la carpeta del juego «jd\».
	public class ArchivoAdfTests
	{
		static ArchivoAdf Abrir(string nombre)
		{
			var archivos = new Dictionary<string, byte[]> { ["jd\\raw.dat"] = System.Text.Encoding.Latin1.GetBytes("abc\ndefghij") };
			return ArchivoAdf.Abrir(nombre, "jd\\", r => archivos.GetValueOrDefault(r), AdfExe.Bytes);
		}

		[Fact]
		public void AbreDelAdfEnMinusculasYLeeHastaElFin()
		{
			var a = Abrir("ORIGIN.TXT");
			Assert.Equal(System.Text.Encoding.Latin1.GetString(Convert.FromHexString(AdfExe.DatosHex(0))), a.LeerLinea(32));   // sin terminador: el exe devuelve 0 y deja lo leído
			Assert.Throws<ArchivoAdf.Desborde>(() => a.LeerU8());
		}

		[Fact]
		public void AbreSueltoYLeeComoElExe()
		{
			var a = Abrir("raw.dat");
			Assert.Equal("abc", a.LeerLinea(4));
			Assert.Equal("def", a.LeerLinea(4));   // al tope consume 4 y el 0 pisa la 'g'
			Assert.Equal(0x6968, a.LeerU16());
			var b = new byte[5];
			Assert.False(a.Leer(b, 5));
			Assert.Equal("6A00000000", Convert.ToHexString(b));
		}

		[Fact]
		public void LaCargaPorPartesPisaLaPrimeraLineaComoElExe()
		{
			// vslot 0x38 sobre un suelto de texto de más de 0x1f bytes: su primera línea se lee dentro del búfer (sin el '\r', su '\n' queda
			// en 0) y el resto se lee contando la línea como línea + 1, así que el último byte queda sin leer (malloc del exe; aquí 0).
			var t = System.Text.Encoding.Latin1.GetBytes("ab\r\ncd\n" + new string('x', 30));
			var a = new ArchivoAdf();
			Assert.False(a.CargarPorPartes("t.txt", "jd\\", r => r == "jd\\t.txt" ? t : null, Array.Empty<byte>()));
			var b = new byte[t.Length];
			Assert.True(a.Leer(b, t.Length));
			Assert.Equal("ab\0cd\n" + new string('x', 30) + "\0", System.Text.Encoding.Latin1.GetString(b));
		}

		// el registro arsen2_002.adu del .adf copiado tal cual como archivo suelto «jd\arsen2_002.adu» y lo que el exe descomprime de él
		// (AdfTests.AduExe); origin.txt no sirve suelto: sus 15 bytes no alcanzan a su cabecera y el exe truena
		static readonly byte[] RegistroSuelto = Convert.FromHexString(AdfExe.Adu);
		static string AduExe => AdfExe.DatosHex(1);

		static string Todo(ArchivoAdf a)
		{
			var b = new byte[a.Restante];
			a.Leer(b, b.Length);
			return Convert.ToHexString(b);
		}

		[Fact]
		public void UnRegistroSueltoSeDescomprimeAlAbrirloYAlCargarloPorPartes()
		{
			Func<string, byte[]> leer = r => r == "jd\\arsen2_002.adu" ? RegistroSuelto : null;
			Assert.Equal(AduExe, Todo(ArchivoAdf.Abrir("arsen2_002.adu", "jd\\", leer, null)));
			var a = new ArchivoAdf();
			if (a.CargarPorPartes("arsen2_002.adu", "jd\\", leer, Array.Empty<byte>()))
				while (a.Paso()) { }
			Assert.False(a.Paso());   // ya cargado: otro paso dice terminado (FUN_00401f74 dejó +0xa8 en 0) y no toca el contenido
			Assert.Equal(AduExe, Todo(a));
		}

		[Fact]
		public void LaCargaPorPartesLeeDe0x10000EnCadaPaso()
		{
			// sin '\n' en los primeros 32 bytes: la primera lectura de línea llega al tope y deja 0x20 leídos; faltan 0x10001
			var t = new byte[0x10021];
			Array.Fill(t, (byte)'x');
			var a = new ArchivoAdf();
			Assert.True(a.CargarPorPartes("t.txt", "jd\\", r => r == "jd\\t.txt" ? t : null, Array.Empty<byte>()));   // 0x10000: falta 1
			Assert.False(a.Paso());   // el último byte: terminado
		}

		[Fact]
		public void CadaPasoLeeExactamente0x10000BytesDeLoQueFalta()
		{
			// regla de FUN_00401e3f (no capturada del exe): tras la carga quedan 0x20000 bytes → un paso que sigue (0x10000) y otro que termina
			var t = new byte[0x20 + 0x10000 + 0x20000];
			Array.Fill(t, (byte)'x');
			var a = new ArchivoAdf();
			Assert.True(a.CargarPorPartes("t.txt", "jd\\", r => r == "jd\\t.txt" ? t : null, Array.Empty<byte>()));
			Assert.True(a.Paso());
			Assert.False(a.Paso());
		}

		[Fact]
		public void UnaPrimeraLineaLargaQuedaEnElBufferConSu0EnElByte31()
		{
			var t = System.Text.Encoding.Latin1.GetBytes("0123456789abcdefghijklmnopqrstuvwxyzABCDEF");
			var a = new ArchivoAdf();
			Assert.False(a.CargarPorPartes("t.txt", "jd\\", r => r == "jd\\t.txt" ? t : null, Array.Empty<byte>()));
			var b = new byte[t.Length];
			Assert.True(a.Leer(b, t.Length));
			var esperado = (byte[])t.Clone();
			esperado[31] = 0;   // el 0 final de la línea al tope pisa el último guardado
			Assert.Equal(esperado, b);
		}

		[Fact]
		public void UnaCarpetaRelativaSeCuelgaDeLaDelJuego() => Assert.Null(Abrir("sub\\raw.dat"));
	}
}
