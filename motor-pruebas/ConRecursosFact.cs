using System.IO;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Prueba que necesita el submódulo privado recursos/V2: sin él se marca omitida (SKIP), nunca verde ni roja.</summary>
	public sealed class ConRecursosFactAttribute : FactAttribute
	{
		public ConRecursosFactAttribute()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (Directory.Exists(Path.Combine(d.FullName, "recursos", "V2")))
					return;
			Skip = "falta recursos/V2 (submódulo privado)";
		}
	}

	/// <summary>Theory que necesita el submódulo privado recursos/V2: sin él se marca omitida (SKIP).</summary>
	public sealed class ConRecursosTheoryAttribute : TheoryAttribute
	{
		public ConRecursosTheoryAttribute()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (Directory.Exists(Path.Combine(d.FullName, "recursos", "V2")))
					return;
			Skip = "falta recursos/V2 (submódulo privado)";
		}
	}
}
