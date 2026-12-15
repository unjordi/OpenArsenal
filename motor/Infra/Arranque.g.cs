// GENERADO por herramientas/arranque-exe.py desde arsenal2_game.exe (V2.0D). No editar a mano.
namespace OpenArsenal.Motor.Infra
{
	public static partial class Arranque
	{
		/// <summary>Pasos de FUN_00409333 por FUN_004011fe: texto de la caja, función del exe y espera mínima.</summary>
		public static readonly (string Nombre, uint Funcion, int Peso)[] Pasos =
		{
			("Init CACHE", 0x00403803, 200),
			("Init SPRITES", 0x0046f6cb, 50),
			("Init MEDIAS", 0x0043f317, 50),
			("Init MESSAGES", 0x004437aa, 25),
			("Init SOUNDS", 0x0046b7ac, 100),
			("Init MIXER", 0x00445ee0, 25),
			("Init SONGS", 0x0046aeea, 25),
			("Init MAP", 0x0043327d, 25),
			("Init MOTIONS", 0x0047bafd, 25),
			("Init BUILDINGS", 0x0040e8ff, 25),
			("Init DEVICES", 0x0041b3d6, 25),
			("Init RESEARCH", 0x00460d7a, 25),
			("Init CITIES", 0x00410e70, 25),
			("Init TREES", 0x00472bc7, 25),
			("Init BIRDS", 0x0047bafd, 15),
			("Init WINONA", 0x0047bafd, 15),
			("Init RECORDS", 0x0046604f, 50),
			("Load PLAYER", 0x0045d869, 25),
			("Inits completed", 0x0047bafd, 50),
		};
	}
}
