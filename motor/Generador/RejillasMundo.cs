namespace OpenArsenal.Motor.Generador
{
	/// <summary>Las rejillas del <see cref="Mundo"/> vistas por los muelles del generador (envuelven con módulo; el exe una sola vuelta, igual en las
	/// celdas que piden).</summary>
	public sealed class RejillasMundo : IRejillasMuelle
	{
		readonly Mundo m;
		public RejillasMundo(Mundo m) => this.m = m;
		public int Ancho => m.Ancho;
		public int Alto => m.Alto;
		public int Mapa(int x, int y) => m.Celda(x, y);
		public void PonerTile(int x, int y, int tile) => m.PonerCelda(x, y, (m.Celda(x, y) & 0xff00) | tile);
		public int Zona(int x, int y) => m.Zonas.Cruda(x, y);
		public void PonerZona(int x, int y, int bits) => m.Zonas.Poner(x, y, bits);
		public bool PasaBulldozer(int tile) => m.PasableTile(0, tile);
		public bool AguaBarco(int tile) => m.PasableTile(0x13, tile);
		public int Banda(int x, int y) => Logica.Terreno.TerrenoMutable.Banda(m.Celda(x, y) & 0xff);
	}
}
