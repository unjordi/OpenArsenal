namespace OpenArsenal.Motor.Generador
{
	/// <summary>Los valores que el botón de azar del generador de mapas (FUN_0043ac63) da a sus opciones.</summary>
	public readonly record struct OpcionesAlAzar(int Ancho4ca1e4, int Alto4ca1e8, int Densidad4ca1ee, int Semilla4ca1e0, int Opcion4bbed1, int VidaCaminante,
		int Opcion4bbed4, int Opcion4bbed3);

	public static class AzarDeOpciones
	{
		/// <summary>FUN_0043ac63 con el rand() del CRT (FUN_00471bd9), en su orden: si el tamaño no está fijado (DAT_004ca290 = 0) ancho y alto = (rand(4) + 4) · 0x20 cada
		/// uno; luego densidad = rand(11) + 0x32, semilla = rand(0x10000), opción bbed1 = rand(11) + 5, vida del caminante = rand(3) + 3, bbed4 = rand(2) + 2 y
		/// bbed3 = (rand(4) + 1) · 4. Cuando el tamaño está fijado devuelve <paramref name="ancho"/> y <paramref name="alto"/> sin tocarlos.</summary>
		public static OpcionesAlAzar Generar(Logica.RandCrt crt, bool tamanoFijado, int ancho, int alto)
		{
			if (!tamanoFijado)
			{
				ancho = (crt.Siguiente(4) + 4) * 0x20;
				alto = (crt.Siguiente(4) + 4) * 0x20;
			}

			var densidad = (byte)(crt.Siguiente(0xb) + 0x32);
			var semilla = crt.Siguiente(0x10000);
			var o1 = (byte)(crt.Siguiente(0xb) + 5);
			var vida = (byte)(crt.Siguiente(3) + 3);
			var o4 = (byte)(crt.Siguiente(2) + 2);
			var o3 = (byte)((crt.Siguiente(4) + 1) * 4);
			return new OpcionesAlAzar((short)ancho, (short)alto, densidad, semilla, o1, vida, o4, o3);
		}
	}
}
