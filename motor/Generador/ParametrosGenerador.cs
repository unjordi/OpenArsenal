namespace OpenArsenal.Motor.Generador
{
	/// <summary>FUN_0043b6e7: los parámetros con que el generador de mapas empieza: la semilla del escenario (DAT_004ca110), su ancho y alto (DAT_004ca114,
	/// DAT_004ca118), el byte DAT_004ca11e del encabezado, el divisor de alturas (DAT_004bbe6c, <see cref="Relieve"/>) y los campamentos hallados a cero
	/// (DAT_004ca11c); con ellos, las medidas del mundo (<see cref="MedidasMundo"/>). Sin efecto aquí: FUN_004084ca (el reinicio global del
	/// programa) y la reserva de la ocupación a cero (<see cref="Unidades.Ocupacion"/>).</summary>
	public sealed class ParametrosGenerador
	{
		public int Semilla { get; }
		public int Ancho { get; }
		public int Alto { get; }
		public byte Byte11e { get; }
		public uint Rugosidad { get; }
		public int Campamentos { get; set; }
		public MedidasMundo Medidas { get; }

		/// <summary>FUN_0043323c: la cabecera de un mapa nuevo (el bloque de 0x8c bytes desde DAT_004ca110 que guarda el escenario): todo a cero salvo la semilla (+0,
		/// u32 = <c>rand() % 0x10000</c> del CRT, FUN_00471bd9), el ancho (+4) y el alto (+8) en 0x80, los campamentos (+0xc, byte) en 8 y el byte +0xe en 0x3c.</summary>
		public static byte[] CabeceraNueva(Logica.RandCrt crt)
		{
			var h = new byte[0x8c];
			System.BitConverter.GetBytes(crt.Siguiente(0x10000)).CopyTo(h, 0);
			System.BitConverter.GetBytes(0x80).CopyTo(h, 4);
			System.BitConverter.GetBytes(0x80).CopyTo(h, 8);
			h[0xc] = 8;
			h[0xe] = 0x3c;
			return h;
		}

		public ParametrosGenerador(int semilla, int ancho, int alto, byte byte11e, byte rugosidad)
		{
			Semilla = semilla;
			Ancho = ancho;
			Alto = alto;
			Byte11e = byte11e;
			Rugosidad = rugosidad;
			Campamentos = 0;
			Medidas = new MedidasMundo(ancho, alto);
		}
	}
}
