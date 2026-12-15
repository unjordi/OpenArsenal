using System;
using System.IO;
using Xunit;

namespace OpenArsenal.Presentacion.Tests
{
	/// <summary>Prueba que lee el submódulo privado recursos/V2 (archivos del juego): sin él sale SKIP, no falla.</summary>
	public sealed class ConRecursosFactAttribute : FactAttribute
	{
		public ConRecursosFactAttribute()
		{
			if (Recursos.V2() == null)
				Skip = "falta recursos/V2 (submódulo privado)";
		}
	}

	/// <summary>Como <see cref="ConRecursosFactAttribute"/>, para una teoría.</summary>
	public sealed class ConRecursosTheoryAttribute : TheoryAttribute
	{
		public ConRecursosTheoryAttribute()
		{
			if (Recursos.V2() == null)
				Skip = "falta recursos/V2 (submódulo privado)";
		}
	}

	public static class Recursos
	{
		/// <summary>recursos/V2 subiendo desde la carpeta de la prueba, o null si no está.</summary>
		public static string V2()
		{
			for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
				if (Directory.Exists(Path.Combine(d.FullName, "recursos", "V2", "mapas")))
					return Path.Combine(d.FullName, "recursos", "V2");
			return null;
		}

		/// <summary>arsfonts.pcx de recursos/V2 (el mismo que carga el exe); falla con su ruta si falta el submódulo.</summary>
		public static byte[] ArsFonts()
		{
			var v2 = V2() ?? throw new FileNotFoundException("[Recursos] falta recursos/V2: inicializa el submódulo recursos/");
			return File.ReadAllBytes(Path.Combine(v2, "graficos", "fuentes", "arsfonts.pcx"));
		}
	}
}
