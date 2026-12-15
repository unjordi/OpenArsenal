using System.Text;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Ficha de una partida o escenario en el selector (FUN_0043f661): lee la cabecera del archivo abierto (12 B de versión y
	/// FUN_00432dd6) y la acepta solo si ancho y alto (comparados con signo) son menores que 0x101 y el primer byte es menor que 9. El clima
	/// que no tenga medio (≥ <c>medios</c>, DAT_004ca350) pasa a 0. El nombre es el tercer texto de la cabecera; el autor, el cuarto
	/// descifrado restando 'c' a cada byte (FUN_004719f0). La vista previa (FUN_00443aa7) parte de la rejilla, justo tras la cabecera.</summary>
	public sealed class EntradaPartida
	{
		public string Archivo, Nombre, Autor;
		public uint Puntero;          // +0x28: primer u32 de la cabecera
		public int Ancho, Alto;       // +0x20 / +0x24
		public byte B0, Clima, B2, B3;   // +0x2c, +0x2d, +0x2e, +0x2f
		public int Rejilla;           // posición de la rejilla en el archivo (la vista previa)
		/// <summary>+0x30: la vista previa ya pintada (FUN_00443aa7, a media resolución), la pone quien la arma.</summary>
		public object VistaPrevia;

		/// <summary>null si la cabecera no pasa el filtro; <see cref="ArchivoAdf.Desborde"/> si el archivo es más corto que ella.</summary>
		public static EntradaPartida Leer(ArchivoAdf a, int medios)
		{
			a.Leer(new byte[12], 12);               // vslot 0x40: copia lo que haya, sin error
			var puntero = a.LeerU32();              // FUN_00432dd6: los números con 0x4c / 0x44 (error si faltan)
			var ancho = (int)a.LeerU32();
			var alto = (int)a.LeerU32();
			var b = new byte[5];
			for (var i = 0; i < 5; i++)
				b[i] = a.LeerU8();
			var t = new byte[120];                  // los textos con 0x40 (NOTA DEL REMAKE: lo que falte queda en 0; en el exe, lo que hubiera en la pila)
			for (var i = 0; i < 4; i++)
			{
				var x = new byte[30];
				a.Leer(x, 30);
				x.CopyTo(t, 30 * i);
			}

			Texto4(t);
			if (ancho >= 0x101 || alto >= 0x101 || b[0] >= 9)
				return null;
			var autor = Cadena(t, 90);
			for (var i = 0; i < autor.Length; i++)
				autor[i] -= (byte)'c';
			var fin = System.Array.IndexOf(autor, (byte)0);   // un byte 'c' descifrado es 0: ahí termina la cadena
			if (fin >= 0)
				autor = autor[..fin];
			return new EntradaPartida
			{
				Archivo = a.Nombre, Puntero = puntero, Ancho = ancho, Alto = alto, B0 = b[0], Clima = b[1] >= medios ? (byte)0 : b[1], B2 = b[2],
				B3 = b[3], Nombre = Encoding.Latin1.GetString(Cadena(t, 60)), Autor = Encoding.Latin1.GetString(autor),
				Rejilla = a.Tamano - a.Restante,
			};
		}

		/// <summary>FUN_00432dd6: si el cuarto texto es uno de los autores originales (cifrados), queda el del estudio.</summary>
		public static void Texto4(byte[] t)
		{
			var c = Encoding.Latin1.GetString(Cadena(t, 90));
			if (System.Array.IndexOf(DatosInfra.AutoresOriginales, c) < 0)
				return;
			var e = Encoding.Latin1.GetBytes(DatosInfra.AutorEstudio + "\0");
			e.CopyTo(t, 90);
		}

		// strcpy desde el texto: hasta el 0 (NOTA DEL REMAKE: si no lo hay en lo que queda de la cabecera, el exe sigue por su pila; aquí se corta)
		static byte[] Cadena(byte[] t, int desde)
		{
			var n = 0;
			while (desde + n < t.Length && t[desde + n] != 0)
				n++;
			return t[desde..(desde + n)];
		}
	}
}
