using System.IO;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Ficha del selector (FUN_0043f661), con la regla medida contra el exe (prueba_adf.py, escrituras: entrada).
	public class EntradaPartidaTests
	{
		static string Mapas()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "recursos", "V2", "mapas", "000022_3931.agf")))
					return Path.Combine(d.FullName, "recursos", "V2", "mapas");
			Assert.Fail("falta recursos/V2 (submódulo privado)");
			return null;
		}

		[ConRecursosFact]
		public void LaFichaDeUnEscenarioOriginal()
		{
			var a = ArchivoAdf.Abrir("000022_3931.agf", Mapas() + "/", File.ReadAllBytes, null);
			var e = EntradaPartida.Leer(a, 3);
			Assert.Equal(("PunchOut", "Ed the Sled", 0xa0, 0x100, 149), (e.Nombre, e.Autor, e.Ancho, e.Alto, e.Rejilla));
		}

		[Fact]
		public void LosAutoresOriginalesFirmanComoElEstudioYElFiltroRechaza()
		{
			var d = new byte[200];
			System.BitConverter.GetBytes(64u).CopyTo(d, 16);
			System.BitConverter.GetBytes(64u).CopyTo(d, 20);
			d[24] = 2;
			d[25] = 7;                                                  // clima sin medio: pasa a 0
			System.Text.Encoding.Latin1.GetBytes(DatosInfra.AutoresOriginales[1]).CopyTo(d, 119);
			var e = EntradaPartida.Leer(ArchivoAdf.Abrir("x.gam", "", _ => d, null), 3);
			Assert.Equal(("Tactical Soft", (byte)0), (e.Autor, e.Clima));
			d[24] = 9;                                                  // el primer byte de la cabecera debe ser < 9
			Assert.Null(EntradaPartida.Leer(ArchivoAdf.Abrir("x.gam", "", _ => d, null), 3));
		}
	}
}
