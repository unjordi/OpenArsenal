using System.Linq;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Las partes animadas de un edificio como tuplas comparables (tipo, x, y, capa, banderas, dueño).</summary>
	static class ParteDe
	{
		public static (int Tipo, short X, short Y, byte Capa, byte Banderas, byte Dueno)[] Lista(Unidades.Edificio e) =>
			e.Partes.Select(p => ((int)p.Tipo, p.X, p.Y, p.Capa, p.Banderas, p.Dueno)).ToArray();
	}
}
