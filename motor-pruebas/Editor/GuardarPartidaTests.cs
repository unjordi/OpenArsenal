using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Escritor de partida (FUN_00432e95): cada escenario y partida original de recursos/V2 (los escribió el exe) se lee con el cargador del
	// Motor y se vuelve a escribir igual byte a byte.
	public class GuardarPartidaTests
	{
		static string V2()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
					return Path.Combine(d.FullName, "recursos", "V2");
			Assert.Fail("falta recursos/V2 (submódulo privado)");
			return null;
		}

		[ConRecursosFact]
		public void GuardarComoEscenarioOComoPartidaMarcaLaCabecera()
		{
			// el jugador guarda la misma partida como escenario y como partida: el quinto byte de la cabecera (byte 28 del archivo) lleva el
			// bit 8 solo en el escenario; con el nombre del jugador (modo 3) el cuarto texto (byte 119) pasa a ser él ofuscado con + 'c'
			var d = File.ReadAllBytes(Directory.EnumerateFiles(V2(), "*.agf", SearchOption.AllDirectories).OrderBy(x => x).First(x => Escenario.EsArchivo(File.ReadAllBytes(x))));
			var e = Escenario.Leer(d);
			var esc = GuardarPartida.Escribir(e, partida: false);
			var par = GuardarPartida.Escribir(e, partida: true, autor: "Ana");
			Assert.Equal(8, esc[28] & 8);
			Assert.Equal(0, par[28] & 8);
			Assert.Equal(new byte[] { (byte)('A' + 'c'), (byte)('n' + 'c'), (byte)('a' + 'c'), 0 }, par[119..123]);
			Assert.Equal(d[123..149], par[123..149]);   // lo que sigue al 0 del texto queda
			Assert.Equal(d[119..149], esc[119..149]);   // como escenario el autor no cambia
		}
	}
}
