using System.IO;
using System.Linq;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	/// <summary>Lo que los menús del recuadro le preguntan al objeto de la selección y el exe saca del objeto: los pasajeros de un transporte
	/// (FUN_00419040), si una unidad necesita servicio (0x344 = FUN_004195cd) y si un edificio ya tiene punto de reunión (0x1a4 = FUN_0040f354).
	/// Los widgets se miden contra el exe con objetos falsos (MenuTests); aquí, el objeto real sobre la partida 04.</summary>
	public class ObjetoPartidaMenusTests
	{
		static Partida Partida04(params uint[] corren)
		{
			var v2 = Recursos.V2();
			return new Partida(Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam")),
				new[] { OpenArsenal.Motor.Unidades.Camion.RolMina, OpenArsenal.Motor.Unidades.Camion.RolFundicion },
				BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), corren.Length == 0 ? null : corren);
		}

		/// <summary>El transporte 816 lleva adentro dos unidades (tipos 0 y 7, en el orden de la lista de adentro): son sus pasajeros.</summary>
		[ConRecursosFact]
		public void ElTransporteDaSusPasajeros()
		{
			var p = Partida04(816);
			ISeleccionable t = new CursorPartida(p).PorId(816);
			Assert.Equal(new[] { 0, 7 }, t.Pasajeros.Select(x => x.Tipo).ToArray());
		}

		/// <summary>La unidad propia dañada bajo el umbral necesita servicio; una sana no.</summary>
		[ConRecursosFact]
		public void LaUnidadDanadaNecesitaServicioYLaSanaNo()
		{
			var p = Partida04();
			var cp = new CursorPartida(p);
			var danada = p.Unidades.First(u => u.Dueno == p.Local && u.NecesitaReparar());
			var sana = p.Unidades.First(u => u.Dueno == p.Local && !u.NecesitaReparar());
			Assert.True(((ISeleccionable)cp.DeObjeto(danada)).NecesitaServicio);
			Assert.False(((ISeleccionable)cp.DeObjeto(sana)).NecesitaServicio);
		}

		/// <summary>«Keep» del editor (FUN_00456b92) sobre una unidad y un edificio: la primera pulsación pone +0x30 &amp; 0x80000000 (el botón sale
		/// hundido al rearmar) y la segunda la quita.</summary>
		[ConRecursosFact]
		public void KeepAlternaLaBanderaDeConservar()
		{
			var p = Partida04();
			var cp = new CursorPartida(p);
			foreach (var o in new ISeleccionable[] { cp.DeObjeto(p.Unidades.First(u => u.Dueno == p.Local)), cp.DeObjeto(p.EdificiosPorId[2434]) })
			{
				Assert.Equal(0u, o.Banderas30 >> 31);
				o.AlternarConservar();
				Assert.Equal(1u, o.Banderas30 >> 31);
				o.AlternarConservar();
				Assert.Equal(0u, o.Banderas30 >> 31);
			}
		}

		/// <summary>La fábrica 1832 tiene su grupo de reunión (1870) en su celda: su botón de reunión sale hundido; la 2434 no tiene.</summary>
		[ConRecursosFact]
		public void LaFabricaConGrupoTienePuntoDeReunionYLaOtraNo()
		{
			var p = Partida04();
			var cp = new CursorPartida(p);
			Assert.True(((ISeleccionable)cp.DeObjeto(p.EdificiosPorId[1832])).ConPuntoReunion);
			Assert.False(((ISeleccionable)cp.DeObjeto(p.EdificiosPorId[2434])).ConPuntoReunion);
		}
	}
}
