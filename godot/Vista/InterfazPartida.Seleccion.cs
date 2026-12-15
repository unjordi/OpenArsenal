using System.IO;
using System.Linq;
using Godot;
using OpenArsenal.Godot.Widgets;
using OpenArsenal.Motor;
using AccionesEditor = OpenArsenal.Presentacion.EditorDelMapa.AccionesEditor;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;
using Panel = OpenArsenal.Presentacion.Widgets.Panel;
using Button = OpenArsenal.Presentacion.Widgets.Button;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>La selección y las órdenes sobre el mapa: el clic de la vista (IClicVista de GruposDeControl.ClicEnVista) y el recuadro de arrastre.</summary>
	public partial class InterfazPartida
	{
		sealed class Acciones : IClicVista
		{
			public InterfazPartida J;
			public void Brocha(bool primera) => J.PintarBrocha(primera);
			/// <summary>FUN_004742e1: termina el recuadro y suelta los límites del ratón (FUN_00446a68).</summary>
			public void Soltar()
			{
				J.g.Soltar();
				J.g.MostrarMinimapa?.Invoke();   // FUN_00443f9e
				J.ui.Raton.SinLimites();
			}
			public void Alternar(int botones) => J.g.Alternar();   // FUN_004742f8
			/// <summary>FUN_00473c47: el recuadro empieza en el ratón (en píxeles de la pantalla del juego) y la selección se deshace.</summary>
			public void EmpezarRecuadro()
			{
				J.g.EmpezarRecuadro((short)J.RatonMapa.X, (short)J.RatonMapa.Y);
				J.g.OcultarMinimapa?.Invoke();   // FUN_00443f96: mientras se arrastra, el minimapa no tapa el mapa
				J.ui.Raton.Limitar(0, 0, (ushort)(ModosVideo.AnchoUi - 1), (ushort)(ModosVideo.AltoUi - 0x18 - 1));   // FUN_00446a3b con la vista (DAT_004d6708, DAT_004d66c8, DAT_004d66c4)
			}
			/// <summary>FUN_00473c8a: arrastrar el recuadro con la vista plana (en el V2.0D la perspectiva está apagada).</summary>
			public void ArrastrarRecuadro() => J.ArrastrarRecuadro();
			/// <summary>FUN_004744cc: la orden del cursor (el comando) a las seleccionadas marcadas (+0x30 &amp; 1) sobre la celda bajo el ratón
			/// (DAT_004d6648) con el objeto bajo el ratón (DAT_004d6670) o ninguno. El exe la manda por la red y la ejecuta FUN_004745c6 al
			/// recibirla (Partida.OrdenDeGrupo); aquí se ejecuta en el acto. NOTA DEL REMAKE: el exe parte la selección en paquetes por el
			/// tamaño del búfer de red; aquí va completa en uno.</summary>
			public void Ordenes()
			{
				var marcadas = J.g.Seleccion.OfType<ObjetoPartida>().Where(w => w.Marcada).Select(w => (object)w.Ocupante).ToList();
				if (marcadas.Count == 0)
					return;
				var celda = J.CeldaBajo();
				var objeto = J.g.BajoRaton is ObjetoPartida o ? (object)o.Ocupante : null;
				var antesSon = J.partida.SonidosDelTick.Count; var enfr = J.partida.EnfriamientoVoz;
				J.partida.OrdenDeGrupo(J.cursor, celda.X | celda.Y << 8, objeto, marcadas);
				GD.Print($"[juego] acuse: sonidos pedidos {J.partida.SonidosDelTick.Count - antesSon}, enfriamiento {enfr}");
				GD.Print($"[juego] orden {J.cursor:x} a {marcadas.Count} (ids {string.Join(",", J.g.Seleccion.OfType<ObjetoPartida>().Where(w => w.Marcada).Select(w => (w.Ocupante.GetType().GetProperty("Id")?.GetValue(w.Ocupante) ?? w.Ocupante.GetType().GetField("Id")?.GetValue(w.Ocupante) ?? w.Ocupante.GetType().Name)))}) en ({celda.X},{celda.Y}){(objeto == null ? "" : $" sobre {objeto.GetType().Name}")}; fuera del Motor {J.partida.FronteraOrdenes}");
			}
			public void PonerReunion()
			{
				if (J.g.Enfocada is ObjetoPartida { Edificio: { } e })
					J.partida.OrdenReunion(e, J.CeldaBajo().X | J.CeldaBajo().Y << 8);
				J.menu.PoniendoReunion = false;
			}
			public void Deseleccionar() => J.g.Deseleccionar();
			public void Cursor(byte c) => J.cursor = c;
			public void Centrar(int x, int y) => J.MoverCamara?.Invoke(new Vector2(x * 24, y * 24));   // FUN_0047aeaf → FUN_0047a74f
			public void MoverRaton(int x, int y) => J.GetViewport().WarpMouse(new Vector2(x, y) * J.Escala);   // ~FUN_00446d45
			public void CerrarMenu() => J.menu.Cerrar();
		}


		/// <summary>La vista para la selección (FUN_0047ab15/FUN_0047aa24): la esquina de arriba a la izquierda de la pantalla del juego en el mundo,
		/// envuelta dentro de él; la vista mide el alto de la pantalla menos la barra (24, DAT_004d66d4).</summary>
		CamaraVista Camara()
		{
			var (w, vista) = (PantallaMapa.X, PantallaMapa.Y - (int)(24 * Escala / EscalaMapa));
			int mundoW = partida.Mundo.Ancho * 24, mundoH = partida.Mundo.Alto * 24;
			var o = GetCanvasTransform().AffineInverse() * Vector2.Zero;
			int izq = ((int)System.MathF.Floor(o.X) % mundoW + mundoW) % mundoW, arriba = ((int)System.MathF.Floor(o.Y) % mundoH + mundoH) % mundoH;
			return new CamaraVista(mundoW, mundoH, (mundoW - w) / 2, (mundoH - vista) / 2, izq, izq + w, arriba, arriba + vista, izq + w / 2,
				w / 2, vista - 1, vista);
		}

		/// <summary>La pantalla del mapa en píxeles del mapa (la ventana entre el zoom de la cámara); con la interfaz a la misma escala es la pantalla de la interfaz.</summary>
		(int X, int Y) PantallaMapa => ((int)(GetViewport().GetVisibleRect().Size.X / EscalaMapa), (int)(GetViewport().GetVisibleRect().Size.Y / EscalaMapa));

		Perspectiva perspectivaPlana;

		/// <summary>FUN_00473c8a con el ratón de ahora, los ocupantes de la Partida, los sumergidos y los aviones en vuelo.</summary>
		void ArrastrarRecuadro()
		{
			var (pw, ph) = PantallaMapa;
			if (uiMapa.AnchoPantalla != pw || uiMapa.AltoPantalla != ph || perspectivaPlana == null)
			{
				(uiMapa.AnchoPantalla, uiMapa.AltoPantalla) = ((short)pw, (short)ph);
				uiMapa.Recorte = new Interfaz.Rect { X0 = 0, Y0 = 0, X1 = (short)(pw - 1), Y1 = (short)(ph - 1) };
				perspectivaPlana = Perspectiva.Preparar(pw, ph);
			}

			g.ArrastrarRecuadro(uiMapa, (short)RatonMapa.X, (short)RatonMapa.Y, perspectivaPlana, false, Camara(), (x, y) => cp.Ocupante(x, y),
				partida.Sumergidos.OfType<OpenArsenal.Motor.Unidades.IOcupante>().Select(o => (ISeleccionable)cp.De(o)).Where(o => o != null).ToList(),
				partida.Vuelo.OfType<OpenArsenal.Motor.Unidades.IOcupante>().Select(o => (ISeleccionable)cp.De(o)).Where(o => o != null).ToList());
		}
	}
}
