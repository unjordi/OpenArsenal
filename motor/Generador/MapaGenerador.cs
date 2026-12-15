using OpenArsenal.Logica.Terreno;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>La rejilla del Mundo vista por el terreno mutable del generador: toroidal y con la erosión en su bit 0x400.</summary>
	public sealed class MapaGenerador : IMapaTerreno, IErosionEnRejilla
	{
		readonly Mundo m;
		public MapaGenerador(Mundo m) => this.m = m;
		public int Ancho => m.Ancho;
		public int Alto => m.Alto;
		public bool Dentro(int x, int y) => true;
		public int Tile(int x, int y) => m.Celda(x, y) & 0xff;
		public void Poner(int x, int y, int codigo) => m.PonerCelda(x, y, (m.Celda(x, y) & 0xff00) | codigo);   // FUN_00430dd9
		public bool Erodible(int x, int y) => (m.Celda(x, y) & 0x400) != 0;
		public void PonerErodible(int x, int y, bool si) => m.PonerCelda(x, y, si ? m.Celda(x, y) | 0x400 : m.Celda(x, y) & ~0x400);
	}
}
