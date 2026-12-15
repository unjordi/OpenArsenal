using System.IO;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// El editor de escenarios guarda con el escritor del exe (FUN_00432e95, segundo argumento 0) lo que el usuario hizo: un edificio nuevo y una
	// baldosa cambiada; el cargador lo devuelve y la Partida que sale lo trae.
	public class EscenarioDelEditorTests
	{
		static string Gam()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam")))
					return Path.Combine(d.FullName, "recursos", "V2", "partidas", "partida04-unjordi.gam");
			Assert.Fail("falta recursos/V2 (submódulo privado)");
			return null;
		}

		/// <summary>Un usuario pone una casa y una baldosa en el editor, guarda el escenario y lo carga: la casa está donde la puso, con su dueño, la
		/// baldosa es la que pintó, el resto no cambió y el archivo es un escenario (no una partida).</summary>
		[ConRecursosFact]
		public void LoGuardadoPorElEditorSeCargaConLoQueSePuso()
		{
			var original = Escenario.Leer(Gam());
			var p = new Partida(Escenario.Leer(Gam()));
			var antes = p.Edificios.Count;
			var viejo = p.Mundo.Celda(10, 10);
			var nueva = viejo & 0xff00 | ((viejo & 0xff) == 0xb0 ? 0x50 : 0xb0);
			p.ModoEditor = true;
			p.CrearEdificio(0, 2, 2, 95, 81);
			p.Mundo.PonerCelda(10, 10, nueva);

			var bytes = GuardarPartida.Escribir(p.ComoEscenario(), false);
			var e = Escenario.Leer(bytes);
			Assert.Equal(8, bytes[28] & 8);
			Assert.Equal(original.Edificios.Count + 1, e.Edificios.Count);
			Assert.Contains(e.Edificios, b => b.Tipo == 0 && b.X == 95 && b.Y == 81 && b.Dueno == 2);
			Assert.Equal(nueva, e.Celda[10 + 10 * e.Ancho]);

			var q = new Partida(e);
			Assert.Equal(antes + 1, q.Edificios.Count);
			Assert.Contains(q.Edificios, b => b.Tipo == 0 && b.X == 95 && b.Y == 81 && b.Dueno == 2);
			Assert.Equal(nueva, q.Mundo.Celda(10, 10));
			Assert.Equal(viejo, new Partida(Escenario.Leer(Gam())).Mundo.Celda(10, 10));   // la partida original no cambió
		}

		/// <summary>Lo que el usuario edita en el panel del editor (ciudad, comandante, byte +0x49 y el clima del escenario) queda en el escenario guardado y en la
		/// Partida que lo carga.</summary>
		[ConRecursosFact]
		public void LoDelPanelDelEditorSeGuardaYSeCarga()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			var j = p.Humano;
			var clima = (p.Mundo.Clima + 1) % 3;
			p.FijarCiudad(j, "Springfield");
			p.FijarComandante(j, 7);
			p.FijarRangoJefe(j, 5);
			p.Mundo.Clima = clima;

			var e = Escenario.Leer(GuardarPartida.Escribir(p.ComoEscenario(), false));
			var jug = e.Jugadores.Single(x => x.Indice == j);
			Assert.Equal("Springfield", jug.Ciudad);
			Assert.Equal(7, jug.Comandante);
			Assert.Equal(5, jug.B48[1]);
			Assert.Equal(clima, e.Clima);

			var q = new Partida(e);
			Assert.Equal("Springfield", q.CiudadDeCampamento(j));
			Assert.Equal(7, q.RegistroDe(j, 4));
			Assert.Equal(5, q.RegistroDe(j, 0x49));
			Assert.Equal(clima, q.Mundo.Clima);
		}

		/// <summary>Guardar la imagen del mapa y cargarla de vuelta (mapsave → mapload) da un escenario del mismo tamaño con cada celda en el tile de su banda, y el generador
		/// lo completa con sus pasos (montañas, llanuras, rocas, bosque, minas) sin tocar el tamaño.</summary>
		[ConRecursosFact]
		public void LaImagenDelMapaSeCargaYSeGenera()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			var pcx = p.ImagenDeBandas();
			var e = p.EscenarioDeImagen(pcx);
			Assert.Equal((p.Mundo.Ancho, p.Mundo.Alto), (e.Ancho, e.Alto));
			for (var y = 0; y < e.Alto; y += 7)
				for (var x = 0; x < e.Ancho; x += 5)
					Assert.Equal(Generador.Pcx.TileDeBanda[Logica.Terreno.TerrenoMutable.Banda(p.Mundo.Celda(x, y) & 0xff)], e.Celda[y * e.Ancho + x]);
			Assert.Empty(e.Edificios);

			var q = new Partida(e);
			var lineas = q.GenerarMapaCompleto(false);
			Assert.Contains("rise mountains", lineas);
			Assert.Contains("plant forest", lineas);
			Assert.Equal(e.Ancho, q.Mundo.Ancho);
			Assert.True(q.Mundo.Celdas.Select(c => c & 0x1ff).Distinct().Count() > 8, "el generador debía variar los tiles");
		}

		/// <summary>Un mapa que no mide 256 de ancho se guarda y se carga con sus objetos en su sitio: la rejilla de ids del archivo es fila-mayor del ancho del mapa y la celda de la
		/// ocupación va empaquetada.</summary>
		[ConRecursosFact]
		public void UnMapaDeOtroAnchoGuardaYCargaSusObjetos()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			var q = new Partida(p.EscenarioEnBlanco(147, 224, 0));
			var c = q.CrearEdificio(0, 2, 2, 100, 200);   // x < 147 e y · 256 > 147 · 224: con el índice sin convertir se salía de la rejilla
			var e = Escenario.Leer(GuardarPartida.Escribir(q.ComoEscenario(), false));
			Assert.Equal((147, 224), (e.Ancho, e.Alto));
			Assert.Equal(c.Id, e.IdsObjeto[200 * 147 + 100]);
			Assert.Contains(new Partida(e).Edificios, b => b.Tipo == 0 && b.X == 100 && b.Y == 200);
		}

		/// <summary>La cabecera del escenario nuevo es la de FUN_0043b6e7: semilla, ancho, alto, +0xc a cero (campamentos), clima en +0xd y el byte 0x11e en +0xe, y se guarda así.</summary>
		[ConRecursosFact]
		public void ElEscenarioNuevoLlevaLaCabeceraDeLaSemillaYElByte()
		{
			var p = new Partida(Escenario.Leer(Gam()));
			var q = new Partida(p.EscenarioEnBlanco(100, 90, 2, 0xabcd, 0x41));
			var e = Escenario.Leer(GuardarPartida.Escribir(q.ComoEscenario(), false));
			Assert.Equal(0xabcdu, e.PunteroRejilla);
			Assert.Equal(new byte[] { 0, 2, 0x41 }, e.Bytes24[..3]);
			Assert.Equal((100, 90), (e.Ancho, e.Alto));
		}
	}
}
