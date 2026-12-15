using System;
using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Las listas del objeto base (Infra.GuardadoObjeto, vslots 0x1c8–0x214) en el formato que escribe el exe (prueba_adf.py, escrituras:
	// base-escribir y base-leer): cuenta u16 y elementos; enlaces = rol u16 + id u32.
	public class GuardadoObjetoTests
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

		[Fact]
		public void EscribeYLeeComoElExe()
		{
			var fs = new Disco();
			var e = new EscritorAdf(fs, "b.dat");
			GuardadoObjeto.EscribirTrabajos(e, new ushort[] { 0x29, 1 });
			GuardadoObjeto.EscribirEnlaces(e, new[] { ((ushort)8, 0x12345678u) });
			e.Cerrar();
			Assert.Equal("020029000100" + "01000800" + "78563412", Convert.ToHexString(fs.A["b.dat"]));
			var a = ArchivoAdf.Abrir("b.dat", "", fs.Leer, null);
			Assert.Equal(new ushort[] { 0x29, 1 }, GuardadoObjeto.LeerTrabajos(a));
			Assert.Equal(new[] { ((ushort)8, 0x12345678u) }, GuardadoObjeto.LeerEnlaces(a));
			Assert.Throws<ArchivoAdf.Desborde>(() => GuardadoObjeto.LeerVariables(a));
		}

		[Fact]
		public void BloquesComoElExe()
		{
			// FUN_0046f272 salta bloques «u32 largo + datos»; FUN_0046f29e los copia (largo y datos) y los salta en el origen
			var fs = new Disco();
			fs.A["bl.dat"] = Convert.FromHexString("01000000AA" + "02000000BBCC" + "00000000");
			var a = ArchivoAdf.Abrir("bl.dat", "", fs.Leer, null);
			Bloques.Saltar(a, 1);
			var e = new EscritorAdf(fs, "c.dat");
			Bloques.Copiar(e, a, 2);
			e.Cerrar();
			Assert.Equal("02000000BBCC00000000", Convert.ToHexString(fs.A["c.dat"]));
			Assert.Equal(0, a.Restante);
		}
	}
}
