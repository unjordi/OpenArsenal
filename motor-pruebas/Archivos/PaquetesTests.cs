using System;
using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Instalar un paquete .adu (Infra.Paquetes.InstalarPaquete = FUN_00402e8d) con lo que deja el exe en Unicorn (diferencial/prueba_adf.py,
	// escrituras; hora 0x11223344, valor 7): el .adf de AdfTests y un paquete con arsen2_002.adu («nuevo») y tema.mp3 («m»).
	public class PaquetesTests
	{
		sealed class Disco : ISistemaArchivosEscritura
		{
			public readonly Dictionary<string, byte[]> A = new();
			public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string d) => null;
			public byte[] Leer(string r) => A.TryGetValue(r, out var d) ? (byte[])d.Clone() : null;
			public void Escribir(string r, byte[] d) => A[r] = d;
			public bool Quitar(string r) => A.Remove(r);
			public bool Renombrar(string a, string b) => throw new NotSupportedException();
		}

		static string Texto(byte[] b) => System.Text.Encoding.Latin1.GetString(b);

		[Fact]
		public void InstalaUnPaqueteComoElExe()
		{
			var fs = new Disco();
			fs.A["arsenal2.adf"] = AdfExe.Bytes;
			fs.A["p.adu"] = Paquetes.Registro("arsen2_002.adu", System.Text.Encoding.Latin1.GetBytes("nuevo"), 5)
				.Concat(Paquetes.Registro("tema.mp3", new[] { (byte)'m' }, 1)).ToArray();
			var l = new ListaArchivos();
			Assert.True(Paquetes.InstalarPaquete(fs, "p.adu", 7, 0x11223344, "", l));
			Assert.Equal(new[] { "arsenal2.adf", "playlist.txt" }, fs.A.Keys.OrderBy(k => k, StringComparer.Ordinal));
			Assert.Equal("tema.mp3\r\n", Texto(fs.A["playlist.txt"]));   // stdio en modo texto
			var adf = new Adf(fs.A["arsenal2.adf"]);
			Assert.Equal(new[] { "origin.txt", "~rsen2_002.adu", "arsen2_002.adu", "tema.mp3", "p.adu" }, adf.Registros.Select(r => r.Nombre));
			Assert.Equal("nuevo", Texto(adf.Extraer(adf.Registros[2])));
			Assert.Equal("\u0007\0\0\0D3\"\u0011" + "arsen2_002.adu\0tema.mp3\0", Texto(adf.Extraer(adf.Registros[4])));   // el recibo: valor, hora, nombres
		}
	}
}
