using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Las canciones de la rocola que salen del arsenal2.adf de la copia del jugador: la lista del exe (FUN_00403411 con «*.mp3» sobre
	/// el .adf: nombres en minúsculas y ordenados como FUN_00403151) filtrada a las de alexel (000–003). Las de Carcariass (004–006) no suenan.</summary>
	public static class MusicaAdf
	{
		/// <summary>Prefijo de la ruta de una canción del .adf en la lista de la rocola («adf:000 alexel.mp3»).</summary>
		public const string Prefijo = "adf:";

		/// <summary>Los nombres de alexel en el orden del exe; vacío con <paramref name="adf"/> nulo.</summary>
		public static IReadOnlyList<string> Canciones(byte[] adf)
		{
			if (adf == null)
				return new List<string>();
			var lista = new ListaArchivos();
			Listado.Listar(lista, "*.mp3", 2, "arsenal2.adf", new SinCarpetaConAdf(adf));
			return lista.Elementos.Where(n => n.Contains("alexel")).ToList();
		}

		sealed class SinCarpetaConAdf : ISistemaArchivos
		{
			readonly byte[] adf;
			public SinCarpetaConAdf(byte[] adf) => this.adf = adf;
			public IEnumerable<(string Nombre, uint Atributos)> Carpeta(string dir) => null;
			public byte[] Leer(string ruta) => ruta == "arsenal2.adf" ? adf : null;
		}

		/// <summary>Los bytes de la canción (descomprimidos del registro del .adf); null si no está.</summary>
		public static byte[] Extraer(byte[] adf, string nombre)
		{
			var a = new Adf(adf);
			var r = a.Registros.LastOrDefault(x => string.Equals(x.Nombre, nombre, System.StringComparison.OrdinalIgnoreCase));
			return r == null ? null : a.Extraer(r);
		}
	}
}
