using System.Linq;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Comandos de la partida de un jugador que la sesión local recibe al empezar el ciclo siguiente (FUN_0044ebd3 → FUN_0044e3e8).
	public class ComandosLocalesTests
	{
		static Partida Partida04() => (Partida)typeof(OrdenesTests).GetMethod("Partida04", System.Reflection.BindingFlags.NonPublic
			| System.Reflection.BindingFlags.Static).Invoke(null, new object[] { (System.Action<Partida>)(_ => { }), null });

		// comando 10 (FUN_004223c0 → FUN_0044ded1): la marca de guía +0x31 & 0x20 de una unidad del humano se pone al empezar el ciclo
		// siguiente y no antes; con poner = falso se quita
		[ConRecursosFact]
		public void LaGuiaDelGrupoDeControlLlegaAlCicloSiguiente()
		{
			var p = Partida04();
			var u = p.Unidades.First(x => x.Dueno == 2 && x.Movil != null);
			bool Guia() => ((int)u.Movil.Banderas & 0x2000) != 0;
			Assert.False(Guia());
			p.EnviarGuia(u.Movil, true);
			Assert.False(Guia());
			p.Tick();
			Assert.True(Guia());
			p.EnviarGuia(u.Movil, false);
			p.Tick();
			Assert.False(Guia());
		}
	}
}
