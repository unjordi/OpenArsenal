using OpenArsenal.Motor.Infra;

namespace OpenArsenal.Motor.Generador
{
	/// <summary>Lo que el exe deriva del tamaño del mapa (DAT_004ca114 × DAT_004ca118) y las tres rejillas que deja a cero: la del mapa
	/// (DAT_004ca1c0), la de zonas (DAT_004ca1c4) y la de territorio (DAT_004ca1c8, a 0xff).</summary>
	public sealed class MedidasMundo
	{
		public int Ancho { get; }
		public int Alto { get; }
		public int Celdas { get; }           // DAT_004c9938
		public int PxAncho { get; }          // DAT_004c9838
		public int PxAlto { get; }           // DAT_004c9950
		public int PxMedioAncho { get; }     // DAT_004c983c
		public int PxMedioAlto { get; }      // DAT_004c9830
		public int MedioAncho { get; }       // DAT_004ca1b0 y DAT_004ca1b4
		public int MedioAlto { get; }        // DAT_004c9910 y DAT_004ca1bc
		public Matriz16 Mapa { get; } = new();
		public Matriz16 Zonas { get; } = new();
		public Matriz16 Territorio { get; } = new();

		// FUN_00432c7b
		public MedidasMundo(int ancho, int alto)
		{
			Ancho = ancho;
			Alto = alto;
			Celdas = alto * ancho;
			PxAncho = ancho * 0x18;
			PxAlto = alto * 0x18;
			PxMedioAncho = PxAncho / 2;
			PxMedioAlto = PxAlto / 2;
			MedioAncho = ancho / 2;
			MedioAlto = alto / 2;
			Mapa.Crear(ancho, alto, 0);
			Zonas.Crear(ancho, alto, 0);
			Territorio.Crear(ancho, alto, 0xff);
		}
	}
}
