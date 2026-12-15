using System.Collections.Generic;
using System.IO;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Tabla de textos de un archivo (DAT_004ca420 la de la ayuda; DAT_004c8ea4 la de la enciclopedia): nombre (char[0x20]) y una
	/// línea por entrada (+0x20 cuenta, +0x24 arreglo).</summary>
	public sealed class TablaTextos
	{
		public string Nombre = "";
		public string[] Lineas = System.Array.Empty<string>();

		/// <summary>FUN_0044309b: abre el archivo (FUN_004015ab; si no está, el fatal «Missing file», <see cref="InvalidDataException"/>),
		/// lee líneas de hasta 999 caracteres (FUN_00402454) hasta el fin, cambia cada '#' por '\r' y arma la tabla (FUN_0044385f: el nombre
		/// hasta 31 caracteres, la cuenta y el arreglo) con las líneas en orden; la primera queda vacía (se borra con 0).</summary>
		public static TablaTextos Cargar(string nombre, string carpeta, System.Func<string, byte[]> leer, byte[] adf)
		{
			var a = ArchivoAdf.Abrir(nombre, carpeta, leer, adf) ?? throw new InvalidDataException($"[TablaTextos] Missing file : {nombre}");
			var l = new List<string>();
			while (!a.Fin)
				l.Add(a.LeerLinea(1000).Replace('#', '\r'));
			if (l.Count > 0)
				l[0] = "";
			return new TablaTextos { Nombre = nombre.Length > 0x1f ? nombre[..0x1f] : nombre, Lineas = l.ToArray() };
		}
	}
}
