using System.Collections.Generic;
using System.Text;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Comandante de la sala aplicado al registro del jugador (FUN_0045ce30), regla medida contra el exe (prueba_adf.py, escrituras: comandante).
	public class ComandantesTests
	{
		static byte[] Entrada(string nacionalidad) => Encoding.Latin1.GetBytes("12345678" + nacionalidad + "\0");

		static string Texto(byte[] r, int i) => Encoding.Latin1.GetString(r, i, System.Array.IndexOf(r, (byte)0, i) - i);

		[Fact]
		public void SakharinLlenaElRegistroYLeDaSuNacionAlHq()
		{
			var r = new byte[Comandantes.Registro];
			byte? hq = null;
			Comandantes.Aplicar(r, 0, 13, new List<byte[]> { Entrada("DEUTSCH"), Entrada("CCCP") }, n => hq = n);
			Assert.Equal(("Sergeï Sakharin", "CCCP"), (Texto(r, 0x15), Texto(r, 6)));
			Assert.Equal(new byte[] { 4, 0x35, 1 }, r[3..6]);
			Assert.Equal(new byte[] { 2, 0, 1, 33 }, r[0x3c..0x40]);
			Assert.Equal(new byte[] { 13, 7 }, r[0x49..0x4b]);
			Assert.Equal((byte)4, hq);
		}

		[Fact]
		public void SinNacionalidadQueEmpateLaBaseDeNombresEsLaCero()
		{
			var r = new byte[Comandantes.Registro];
			r[5] = 9;
			Comandantes.Aplicar(r, 0, 1, new List<byte[]> { Entrada("AMERICAN LARGO"), Entrada("NIHON") }, null);
			Assert.Equal(0, r[5]);
			Assert.Equal((byte)1, Comandantes.BaseDeNombres(Encoding.Latin1.GetBytes("NIHON\0"), 0, new List<byte[]> { Entrada("AMERICAN"), Entrada("NIHON") }));
		}
	}
}
