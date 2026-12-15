using System.IO;
using System.Text;
using OpenArsenal.Logica.Puntuacion;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Documentos de texto con etiquetas (campañas, papeles de la carrera) leídos de un archivo.</summary>
	public static class DocumentoAdf
	{
		/// <summary>FUN_00464cfd: abre el archivo (FUN_004015ab: suelto o en el .adf; si no está, el fatal «Missing file» del exe,
		/// <see cref="InvalidDataException"/>), toma su contenido hasta el primer 0 y lo pasa por la sustitución de etiquetas (FUN_00464449,
		/// <see cref="MaquetaDocumento.Sustituir"/>) con lugar para el tamaño del archivo + 200.</summary>
		public static string Cargar(string nombre, string carpeta, System.Func<string, byte[]> leer, byte[] adf, MaquetaDocumento.Datos datos)
		{
			var a = ArchivoAdf.Abrir(nombre, carpeta, leer, adf) ?? throw new InvalidDataException($"[Documento] Missing file : {nombre}");
			var b = a.Contenido;
			var n = System.Array.IndexOf(b, (byte)0, 0, a.Tamano);
			return MaquetaDocumento.Sustituir(Encoding.Latin1.GetString(b, 0, n < 0 ? a.Tamano : n), datos, a.Tamano + 200);
		}
	}
}
