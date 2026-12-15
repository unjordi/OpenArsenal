using System;
using System.IO;

namespace OpenArsenal.Importador.Tests
{
	/// <summary>Una carpeta de prueba que se borra al salir del using, también si la prueba falla. En Linux y macOS va a /var/tmp: en muchas distribuciones /tmp es RAM.</summary>
	sealed class CarpetaTemporal : IDisposable
	{
		public string Ruta { get; }

		public CarpetaTemporal()
		{
			var raiz = Directory.Exists("/var/tmp") ? "/var/tmp" : Path.GetTempPath();
			Ruta = Path.Combine(raiz, "openarsenal-prueba-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(Ruta);
		}

		public void Dispose() => Directory.Delete(Ruta, true);
	}
}
