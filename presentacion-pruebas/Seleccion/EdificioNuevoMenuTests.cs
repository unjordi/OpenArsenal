using System.IO;
using System.Linq;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	public class EdificioNuevoMenuTests
	{
		/// <summary>Una fábrica que el bulldozer termina con la partida ya abierta ofrece producción y punto de reunión (vslots 0x7c y 0x84), como una del archivo.</summary>
		[ConRecursosFact]
		public void UnaFabricaConstruidaDespuesDeAbrirLaPartidaProduceYTienePuntoDeReunion()
		{
			var p = new Partida(Escenario.Leer(Path.Combine(Recursos.V2(), "partidas", "partida04-unjordi.gam")));
			var cp = new CursorPartida(p);
			var existente = p.Edificios.First(e => e.Tipo == 1 && e.Objeto != null);
			Assert.True(cp.De(existente.Objeto).Produce);
			Assert.False(cp.De(p.Edificios.First(e => e.Tipo == 0 && e.Objeto != null).Objeto).Produce);   // una casa no produce
			var ed = Enumerable.Range(0, p.Mundo.Ancho * p.Mundo.Alto).Select(i => (X: i % p.Mundo.Ancho, Y: i / p.Mundo.Ancho))
				.First(c => Partida.CabeEn(p.Mundo, 1, c.X, c.Y) && p.Ocupacion.En(c.X | c.Y << 8) == null);
			var nueva = p.CrearEdificio(1, p.Humano, p.Humano, ed.X, ed.Y);
			var w = cp.De(nueva.Objeto);
			Assert.True(w.Produce);
			Assert.True(w.ConReunion);
		}
	}
}
