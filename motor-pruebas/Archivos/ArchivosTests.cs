using System;
using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Listado de archivos (Infra.Listado.Listar = FUN_00403411) con valores del exe en Unicorn sobre carpetas en memoria
	// (diferencial/prueba_adf.py, ArchivosVirtuales.con_carpetas): el .adf de AdfTests y una carpeta con «B.AGF», «a.agf», un oculto
	// y «sub\c.agf».
	public class ArchivosTests
	{
		sealed class Disco : ISistemaArchivos
		{
			public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string dir) => dir switch
			{
				"" => new[] { (".", 0x10u), ("B.AGF", 0x20u), ("a.agf", 0x20u), ("Oculto.agf", 2u), ("sub", 0x10u) },
				"sub\\" => new[] { ("c.agf", 0u) },
				_ => null,
			};

			public byte[] Leer(string r) => r switch
			{
				"arsenal2.adf" => AdfExe.Bytes,
				"B.AGF" or "a.agf" => new byte[] { 0x78 },
				_ => null,
			};
		}

		[Fact]
		public void ListaComoElExe()
		{
			var l = new ListaArchivos();
			var d = new Disco();
			Assert.Equal(0, Listado.Listar(l, "*.agf", 0x101, "arsenal2.adf", d));          // recursivo: con su carpeta; el patrón distingue mayúsculas
			Assert.Equal(new[] { "a.agf", "sub\\c.agf" }, l.Elementos);
			Assert.Equal(98, Listado.Listar(l, "*.*", 3, "arsenal2.adf", d));               // carpeta + .adf, en minúsculas y ordenado
			Assert.Equal(new[] { "a.agf", "arsen2_002.adu", "b.agf", "origin.txt" }, l.Elementos);
			Assert.Equal(138, Listado.Listar(l, "*.txt", 0x42, "arsenal2.adf", d, 98));     // 0x40: se suma a la lista y al avance
			Assert.Equal(new[] { "a.agf", "arsen2_002.adu", "b.agf", "origin.txt", "origin.txt" }, l.Elementos);
			Assert.Equal(98, Listado.Listar(l, "*.*", 0x16, "arsenal2.adf", d));            // 4: sin extensión
			Assert.Equal(new[] { "arsen2_002", "origin" }, l.Elementos);
			// FUN_00403111: distingue mayúsculas; el cursor queda en el que coincide o en la cola
			Assert.True(l.Contiene("origin"));
			Assert.Equal(1, l.Cursor);
			Assert.False(l.Contiene("ORIGIN"));
			Assert.Equal(2, l.Cursor);
			Assert.Equal(0, Listado.Listar(l, "sub\\*.agf", 1, "arsenal2.adf", d));      // patrón con carpeta: lista esa carpeta, sin la ruta
			Assert.Equal(new[] { "c.agf" }, l.Elementos);
		}
	}
}
