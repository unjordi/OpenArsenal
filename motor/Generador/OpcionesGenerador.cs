namespace OpenArsenal.Motor.Generador
{
	/// <summary>Las opciones globales del generador de escenarios que fijan diez setters del exe, con el tipo de cada variable: bytes (se guarda el byte bajo), la
	/// de 32 bits y las dos de «short» que se guardan con extensión de signo. Quién las lee es la canalización del generador.</summary>
	public sealed class OpcionesGenerador
	{
		/// <summary>DAT_004ca1e4 (FUN_0043aa1d, short con signo).</summary>
		public int Opcion4ca1e4 { get; private set; }

		/// <summary>DAT_004ca1e8 (FUN_0043aa28, short con signo).</summary>
		public int Opcion4ca1e8 { get; private set; }

		/// <summary>DAT_004ca1ee (FUN_0043aa33).</summary>
		public byte Opcion4ca1ee { get; private set; }

		/// <summary>DAT_004bbed1 (FUN_0043aa3d).</summary>
		public byte Opcion4bbed1 { get; private set; }

		/// <summary>DAT_004bbed3 (FUN_0043aa47).</summary>
		public byte Opcion4bbed3 { get; private set; }

		/// <summary>DAT_004bbe68 (FUN_0043aa51): la vida (pasos) con que nace cada caminante del terreno (FUN_00434aa7 la copia a su +5).</summary>
		public byte VidaCaminante { get; private set; }

		/// <summary>DAT_004ca1e0 (FUN_0043aa5b, 32 bits).</summary>
		public int Opcion4ca1e0 { get; private set; }

		/// <summary>DAT_004bbed4 (FUN_0043aa65).</summary>
		public byte Opcion4bbed4 { get; private set; }

		/// <summary>DAT_004bc12e (FUN_00476a78).</summary>
		public byte Opcion4bc12e { get; private set; }

		/// <summary>DAT_004bc12f (FUN_00476a82).</summary>
		public byte Opcion4bc12f { get; private set; }

		public void Fijar4ca1e4(int v) => Opcion4ca1e4 = (short)v;
		public void Fijar4ca1e8(int v) => Opcion4ca1e8 = (short)v;
		public void Fijar4ca1ee(int v) => Opcion4ca1ee = (byte)v;
		public void Fijar4bbed1(int v) => Opcion4bbed1 = (byte)v;
		public void Fijar4bbed3(int v) => Opcion4bbed3 = (byte)v;
		public void FijarVidaCaminante(int v) => VidaCaminante = (byte)v;
		public void Fijar4ca1e0(int v) => Opcion4ca1e0 = v;
		public void Fijar4bbed4(int v) => Opcion4bbed4 = (byte)v;
		public void Fijar4bc12e(int v) => Opcion4bc12e = (byte)v;
		public void Fijar4bc12f(int v) => Opcion4bc12f = (byte)v;
	}
}
