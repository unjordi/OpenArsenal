namespace OpenArsenal.Logica.Edificios
{
	// RADAR (FUN_0040e3d7 = vslot 0x1a8 del radar, en el recuento): constantes de la regla; el recorrido de los aviones en vuelo lo ejecuta
	// motor/PartidaIARadar.cs.
	//  · Alcance: el avión a < 50 celdas del radar; Cercania: el avión o su blanco a < 30.
	//  · Un bombardero (tipos 50–52) da el aviso de aviones enemigos (AvisoAviones) y arma el Enfriamiento de 45 recuentos.
	//  · La bomba atómica cargada da el aviso de bomba atómica (AvisoAtomico, VidaAtomico) sin esperar al enfriamiento.
	public static class Radar
	{
		public const int Alcance = 0x32, Cercania = 0x1e, Enfriamiento = 0x2d, AvisoAviones = 0xef, AvisoAtomico = 0x319, VidaAtomico = 0x14;

		public static bool Bombardero(int tipo) => tipo == 0x32 || tipo == 0x33 || tipo == 0x34;
	}
}
