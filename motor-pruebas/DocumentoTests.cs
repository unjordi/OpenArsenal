using System.Collections.Generic;
using System.IO;
using System.Text;
using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Texto de un documento leído de archivo (FUN_00464cfd), regla medida contra el exe (prueba_adf.py, escrituras: documento).
	public class DocumentoTests
	{
		static System.Func<string, byte[]> Disco(Dictionary<string, byte[]> d) => r => d.TryGetValue(r, out var b) ? b : null;

		[Fact]
		public void LasEtiquetasCrecenHastaElTamanoDelArchivoMas200()
		{
			var plantilla = "Hola {name}{name}{name}";
			var datos = new MaquetaDocumento.Datos { Nombre = new string('a', 99) };
			var t = DocumentoAdf.Cargar("doc.txt", "", Disco(new() { ["doc.txt"] = Encoding.Latin1.GetBytes(plantilla) }), null, datos);
			Assert.Equal(plantilla.Length + 200 - 1, t.Length);
			Assert.StartsWith("Hola aaa", t);
		}

		[Fact]
		public void UnDocumentoQueNoEstaEsElErrorFatalDelExe()
		{
			Assert.Throws<InvalidDataException>(() => DocumentoAdf.Cargar("doc.txt", "", Disco(new()), null, new MaquetaDocumento.Datos()));
			Assert.Equal("Hola", DocumentoAdf.Cargar("doc.txt", "", Disco(new() { ["doc.txt"] = Encoding.Latin1.GetBytes("Hola") }), null,
				new MaquetaDocumento.Datos()));
		}
	}
}
