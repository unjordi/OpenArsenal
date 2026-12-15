namespace OpenArsenal.Motor
{
	/// <summary>Los nombres de ciudad de los campamentos de una partida generada (FUN_004114b4).</summary>
	public sealed partial class Partida
	{
		/// <summary>DAT_004c83b8 + 0x20 · campamento: la ciudad de cada campamento (a lo más 17 caracteres).</summary>
		public readonly string[] CiudadDe = new string[8];

		/// <summary>FUN_004114b4: con el rand() del CRT elige la lista de ciudades de la región (FUN_004113df) y reparte una a cada uno de los primeros
		/// <paramref name="campamentos"/> (FUN_00411482 una por una, sacándola de la lista).</summary>
		public void AsignarCiudades(int region, int campamentos)
		{
			var lista = Logica.Campamento.NombresCiudad.Lista(region, Crt);
			var nombres = Logica.Campamento.NombresCiudad.Repartir(campamentos, lista, Crt);
			for (var i = 0; i < nombres.Length && i < CiudadDe.Length; i++)
				if (nombres[i] != null)
					CiudadDe[i] = nombres[i];
		}
	}
}
