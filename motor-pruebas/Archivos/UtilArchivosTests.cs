using System;
using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Utilidades de archivos con lo que mide el exe (diferencial/prueba_adf.py, escrituras: barras, prueba, exigir, estado).
	public class UtilArchivosTests
	{
		sealed class Disco : ISistemaArchivosEscritura
		{
			public readonly Dictionary<string, byte[]> A = new();
			public readonly HashSet<string> Ocultos = new();
			public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string d) =>
				d == "" ? System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(A.Keys, n => (n, Ocultos.Contains(n) ? 0x22u : 0x21u))) : null;
			public byte[] Leer(string r) => A.TryGetValue(r, out var d) ? d : null;
			public void Escribir(string r, byte[] d) => A[r] = d;
			public bool Quitar(string r) => A.Remove(r);
			public bool Renombrar(string a, string b) => throw new NotSupportedException();
			public readonly HashSet<string> SoloLectura = new();
			public bool QuitarSoloLectura(string r) => A.ContainsKey(r) && (SoloLectura.Remove(r) || true);
		}

		[Fact]
		public void ComoElExe()
		{
			Assert.Equal("\\a\\aaa:\\.\\b", UtilArchivos.Barras("\\a/aaa:/.\\b"));
			var fs = new Disco();
			fs.A["f2.dat"] = new byte[] { 1 };
			Assert.True(UtilArchivos.PruebaDeEscritura(fs, "f2.dat"));
			Assert.Empty(fs.A);   // la prueba de escritura borra el archivo, aunque existiera
			Assert.Throws<System.IO.InvalidDataException>(() => UtilArchivos.Exigir(fs, "f2.dat"));
			// FUN_00403530: desprotege lo del listado «*.*»; lo oculto no se lista y queda igual
			var d = new Disco();
			d.A["x.agf"] = new byte[1];
			d.A["h.agf"] = new byte[1];
			d.SoloLectura.UnionWith(new[] { "x.agf", "h.agf" });
			d.Ocultos.Add("h.agf");
			UtilArchivos.Desproteger(d, Bitacora.HoraUtc(0));
			Assert.Equal(new[] { "h.agf" }, d.SoloLectura);
			var e = new EstadoArchivos();
			Assert.Equal((0, 1, 1, ""), (e.BarraDeCarga, e.Avance, e.AvanceTotal, e.Carpeta));
		}
	}
}
