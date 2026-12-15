using System;
using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Idioma y versiones (Infra.Idioma) con lo que mide el exe en Unicorn (diferencial/prueba_adf.py, escrituras: versiones, origen):
	// FUN_004720cd nombra con el contador antes de sumar; FUN_004594ed borra los .pak viejos de ARSENAL2.Ca y sella ARSENAL2.D.
	public class IdiomaTests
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

		[Fact]
		public void ElTemporalUsaElContadorAntesDeSumar()
		{
			var e = new EstadoArchivos { ContadorTemporal = 2 };
			Assert.Equal("arsen002.tmp", e.NombreTemporal());
			Assert.Equal("arsen003.tmp", e.NombreTemporal());   // el siguiente temporal usa el contador ya sumado
			e.ContadorTemporal = 1000;
			Assert.Equal("arsen000.tmp", e.NombreTemporal());
			Assert.Equal("arsen001.tmp", e.NombreTemporal());
		}

		[Fact]
		public void VersionesComoElExe()
		{
			var fs = new Disco();
			var v = System.Text.Encoding.Latin1.GetBytes("ARSENAL2.Ca\0" + new string('y', 12));
			fs.A["arsenal2.adf"] = Paquetes.Registro("sprites77.pak", new byte[] { 1 }, 1).Concat(Paquetes.Registro("versions", v, v.Length)).ToArray();
			Idioma.Versiones(fs, new EstadoArchivos { ContadorTemporal = 2 }, "");
			var adf = new Adf(fs.A["arsenal2.adf"]);
			Assert.Equal(new[] { "~prites77.pak", "~ersions", "versions" }, adf.Registros.Select(r => r.Nombre));
			Assert.Equal("ARSENAL2.D\0\0" + new string('y', 12), System.Text.Encoding.Latin1.GetString(adf.Extraer(adf.Registros[2])));
			Assert.Equal(new[] { "arsenal2.adf" }, fs.A.Keys);
			Assert.Equal("web", Idioma.Origen(fs.A["arsenal2.adf"]));
		}
	}
}
