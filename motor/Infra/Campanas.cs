using System.Collections.Generic;
using System.IO;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Una campaña del selector (registro de 0x5c B de FUN_00440a8b): su número en la lista, el progreso (la primera línea del
	/// .acf con FUN_00471999, en un byte), el nombre, el primer escenario y la imagen (líneas de 0x1e, FUN_00402454).</summary>
	public sealed record Campana(byte Indice, byte Progreso, string Nombre, string Escenario, string Imagen);

	public static class Campanas
	{
		/// <summary>FUN_00440a8b: lista «*.acf» del .adf (banderas 2: los sueltos no cuentan) y lee cada uno en ese orden; uno que no abre es el error
		/// fatal «Missing file» del exe (<see cref="InvalidDataException"/>).</summary>
		public static List<Campana> Leer(ISistemaArchivos fs, string adf)
		{
			var lista = new ListaArchivos();
			Listado.Listar(lista, "*.acf", 2, adf, fs);
			return Leer(lista.Elementos, "", fs.Leer, fs.Leer(adf));
		}

		/// <summary>La lectura de cada «*.acf» de FUN_00440a8b sobre los nombres dados: sueltos en la carpeta o dentro del .adf.</summary>
		public static List<Campana> Leer(IEnumerable<string> nombres, string carpeta, System.Func<string, byte[]> leer, byte[] adf)
		{
			var r = new List<Campana>();
			byte i = 0;
			foreach (var n in nombres)
			{
				var a = ArchivoAdf.Abrir(n, carpeta, leer, adf) ?? throw new InvalidDataException($"[Campanas] Missing file : {n}");
				var progreso = (byte)Numero(a.LeerLinea(0x14));
				r.Add(new Campana(i++, progreso, a.LeerLinea(0x1e), a.LeerLinea(0x1e), a.LeerLinea(0x1e)));
			}

			return r;
		}

		/// <summary>FUN_00471999: los dígitos de la cadena como número decimal; lo demás se ignora.</summary>
		public static int Numero(string s)
		{
			var v = 0;
			foreach (var c in s)
				if (c >= '0' && c <= '9')
					v = v * 10 + (c - '0');
			return v;
		}
	}
}
