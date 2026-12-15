using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;

namespace OpenArsenal.Importador
{
	/// <summary>La copia original que da el jugador: una carpeta del juego (instalada, o el CD montado), el arsenal2.adf suelto o un .zip que lo trae.</summary>
	public sealed record CopiaOriginal(byte[] Adf, string Procedencia, string Sha256);

	/// <summary>Busca y verifica el arsenal2.adf de la copia original. Los datos originales no viajan con el remake: se leen de aquí.</summary>
	public static class Origen
	{
		/// <summary>SHA-256 de los arsenal2.adf conocidos (V2.0D, la del exe de referencia, y V2.0H): <see cref="Versiones"/>.</summary>
		public static IEnumerable<string> Sha256Conocidos => Versiones.PorHuella.Keys;

		/// <summary>Entradas que el juego usa: su ausencia en un adf con el hash esperado no existe; con otro hash revela que no es la V2.0D.</summary>
		static readonly string[] Esenciales = { "sprites.rgb", "0_irland.rgb", "game.sbk", "gamepal.pcx", "messages.eng", "0_irland.mmp" };

		/// <summary>Localiza arsenal2.adf en <paramref name="ruta"/> (carpeta, archivo .adf o .zip). Devuelve null y el porqué en <paramref name="error"/> si no está.</summary>
		public static CopiaOriginal Localizar(string ruta, out string error)
		{
			error = null;
			try
			{
				if (string.IsNullOrWhiteSpace(ruta))
				{
					error = "No se indicó la carpeta de la copia original de ARSENAL.";
					return null;
				}

				if (Directory.Exists(ruta))
				{
					var f = Buscar(ruta, 3);
					if (f == null)
					{
						error = $"No encuentro arsenal2.adf dentro de «{ruta}» (busco hasta 3 niveles). Elige la carpeta donde está instalado ARSENAL — Extended Power (V2.0D, V2.0H o la final), o el CD montado.";
						return null;
					}

					return Crear(File.ReadAllBytes(f), f);
				}

				if (!File.Exists(ruta))
				{
					error = $"«{ruta}» no existe.";
					return null;
				}

				if (ruta.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
				{
					using var z = ZipFile.OpenRead(ruta);
					var e = z.Entries.FirstOrDefault(x => x.Name.Equals("arsenal2.adf", StringComparison.OrdinalIgnoreCase));
					if (e == null)
					{
						error = $"El zip «{ruta}» no trae arsenal2.adf.";
						return null;
					}

					using var s = e.Open();
					using var m = new MemoryStream();
					s.CopyTo(m);
					return Crear(m.ToArray(), $"{ruta}:{e.FullName}");
				}

				if (ruta.EndsWith(".adf", StringComparison.OrdinalIgnoreCase))   // el contenido lo comprueba Verificar: el nombre puede traer «(1)»
					return Crear(File.ReadAllBytes(ruta), ruta);
				error = $"«{ruta}» no es una carpeta, un .zip ni un .adf.";
				return null;
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
			{
				error = $"No pude leer «{ruta}»: {e.Message}";
				return null;
			}
		}

		static CopiaOriginal Crear(byte[] adf, string procedencia) => new(adf, procedencia, Convert.ToHexString(SHA256.HashData(adf)).ToLowerInvariant());

		static string Buscar(string carpeta, int niveles)
		{
			var f = Path.Combine(carpeta, "arsenal2.adf");
			if (File.Exists(f))
				return f;
			if (niveles == 0)
				return null;
			try
			{
				foreach (var d in Directory.EnumerateDirectories(carpeta))
					if (Buscar(d, niveles - 1) is { } r)
						return r;
			}
			catch (UnauthorizedAccessException)
			{
			}

			return null;
		}

		/// <summary>Null si la copia sirve; si no, qué falla. Una huella conocida (D, H) sirve; cualquier otra versión (p. ej. la final) sirve si es un
		/// arsenal2.adf de ARSENAL V2 íntegro: se lee entero (cada registro descomprime a su tamaño), trae las entradas esenciales y sus bancos de
		/// sprites traen al menos los frames que el remake numera (<see cref="Versiones.FramesMinimos"/>).</summary>
		public static string Verificar(CopiaOriginal c)
		{
			if (Versiones.PorHuella.ContainsKey(c.Sha256))
				return null;
			try
			{
				var adf = new OpenArsenal.Motor.Infra.Adf(c.Adf);
				var ultimo = new Dictionary<string, OpenArsenal.Motor.Infra.Adf.Registro>();
				foreach (var r in adf.Registros)
					ultimo[r.Nombre] = r;
				var faltan = Esenciales.Where(n => !ultimo.ContainsKey(n)).ToList();
				if (faltan.Count > 0)
					return $"El arsenal2.adf de «{c.Procedencia}» no parece de ARSENAL — Extended Power V2 (versiones D, H o la final): le faltan {string.Join(", ", faltan)}.";
				foreach (var r in adf.Registros.Where(r => !r.Nombre.StartsWith('~') && r.Nombre.All(ch => ch >= ' ' && ch < 0x7f)))   // la D trae al final un registro sin nombre legible
					adf.Extraer(r);
				foreach (var (banco, minimo) in Versiones.FramesMinimos)
				{
					if (!ultimo.TryGetValue(banco, out var reg))
					{
						if (Versiones.Opcionales.Contains(banco))
							continue;
						return $"El arsenal2.adf de «{c.Procedencia}» no trae el banco de sprites {banco}.";
					}

					var n = Bancos.Frames(adf.Extraer(reg)).Count;
					if (n < minimo)
						return $"El arsenal2.adf de «{c.Procedencia}» trae {n} frames en {banco} y el remake necesita al menos {minimo}: no es una versión de ARSENAL — Extended Power V2 que pueda leer.";
				}
			}
			catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or OverflowException)
			{
				return $"El arsenal2.adf de «{c.Procedencia}» está dañado o no es de ARSENAL: {e.Message}";
			}

			return null;
		}
	}
}
