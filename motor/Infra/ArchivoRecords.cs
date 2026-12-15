using System;
using System.IO;
using OpenArsenal.Logica.Puntuacion;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>El archivo «records» del jugador: lector FUN_00465825 (con el libro por omisión FUN_0046604f si no se puede leer, que además lo guarda) y escritor
	/// FUN_0046591d sobre <see cref="LibroRecords"/>. La ruta la pone quien llama (en Godot, user://records).</summary>
	public static class ArchivoRecords
	{
		/// <summary>FUN_00465825: el libro del archivo; si falta o no se puede leer, el libro por omisión, ya guardado en esa ruta.</summary>
		public static LibroRecords Cargar(string ruta)
		{
			try
			{
				if (File.Exists(ruta))
				{
					var bytes = File.ReadAllBytes(ruta);
					if (bytes.Length >= 2 && Completo(bytes))
						return LibroRecords.Leer(bytes);
				}
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
			}

			var libro = LibroRecords.Predeterminado();
			Guardar(ruta, libro);
			return libro;
		}

		/// <summary>FUN_0046591d: escribe el libro (hasta 100 entradas).</summary>
		public static void Guardar(string ruta, LibroRecords libro)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ruta))!);
			File.WriteAllBytes(ruta, libro.Escribir());
		}

		/// <summary>El archivo mide lo que declara su contador (u16 + 46 bytes por entrada).</summary>
		static bool Completo(byte[] b) => b.Length == 2 + 46 * BitConverter.ToUInt16(b, 0);
	}
}
