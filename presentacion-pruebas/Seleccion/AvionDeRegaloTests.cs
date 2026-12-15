using System.IO;
using System.Linq;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	public class AvionDeRegaloTests
	{
		/// <summary>El avión que regala un aeródromo recién activado (tipo 29 posado) es el ocupante de su celda y, con el ratón encima, el cursor es el de
		/// una unidad propia que se puede seleccionar.</summary>
		[ConRecursosFact]
		public void ElAvionDelAerodromoSeSelecciona()
		{
			var v2 = Recursos.V2();
			var p = new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")));
			var aer = p.Edificios.First(e => e.Tipo == 4 && e.Dueno == p.Humano);
			var f = (IPartidaFabrica)p;
			var (cx, cy) = (aer.X + 3, aer.Y + 2);
			f.CrearUnidad(29, aer.Dueno, aer.Dueno, cx | cy << 8, 10);
			var cp = new CursorPartida(p);
			var ob = cp.Ocupante(cx, cy);
			Assert.NotNull(ob);

			byte cursor = 0xff;
			var g = new GruposDeControl { JugadorLocal = (byte)aer.Dueno, PonerCursor = c => cursor = c };
			g.CursorDelMapa(false, (cx, cy), false, 0, cp);
			Assert.Equal(6, cursor);   // FUN_0045576f: propio, unidad y sin Shift → 6 (un edificio propio da 9, uno ajeno 7 o 10)
		}
	}
}
