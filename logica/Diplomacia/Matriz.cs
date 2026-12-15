namespace OpenArsenal.Logica.Diplomacia
{
	// Bits de la matriz de diplomacia DAT_004c8aa8[a·8+b] = lo que a opina de b (docs/diseno-juego.md §Diplomacia): 0x01 aliado · 0x02 en guerra ·
	// 0x04 agredido por a · 0x08 atacado · 0x10 traicionado · 0x20 engaño · 0x40 alto el fuego · 0x80 respeta territorio.
	public static class Matriz
	{
		public const byte Aliado = 0x01, Guerra = 0x02, Agredido = 0x04, Atacado = 0x08, Traicionado = 0x10, Engano = 0x20, Alto = 0x40, Territorio = 0x80;
	}
}
