using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.SeleccionDelJugador
{
	/// <summary>Panel de cantidades del recuadro de un edificio ("QtyPanelObj", vtable 0x4aecdc, 0x50 B): Panel id 0x3a de
	/// 0x3f×0x2a en (x + 1, y + 0x14), estilo 0, fondo negro, borde gris, borde alterno blanco, fuente 6 y +0x12 |= 8. Lo arma el recuadro
	/// con sus nueve <see cref="QtyButton"/> (vslot 0x134).</summary>
	public sealed class QtyPanel : Panel
	{
		// FUN_00457d66: constructor de QtyPanel
		public QtyPanel(Interfaz ui, short x, short y)
			: base(ui, 0x3a, (short)(x + 1), (short)(y + 0x14), 0x3f, 0x2a, 0, ui.Negro, ui.Gris, ui.Blanco, 6)
		{
			Estado |= 8;
		}

		/// <summary>vslot 0x8 (FUN_00457da8).</summary>
		public override string Nombre() { Traza(0x08); return "QtyPanelObj"; }

		/// <summary>vslot 0x18 (FUN_00457dae): rectángulo negro de (X0, Y0) a (X1 + 2, Y1 + 2) —la sombra— y luego como Panel (FUN_0047c28a).</summary>
		public override void Dibujar(IPintor p)
		{
			Traza(0x18);
			p.Rectangulo(X0, Y0, X1 + 2, Y1 + 2, Ui.Negro);
			DibujarFondo(p);
			DibujarHijos(p);
		}
	}

	/// <summary>Botón de cantidad <c>i</c> (0–8) del <see cref="QtyPanel"/> ("QtyButtonObj", vtable 0x4aee30): Button id 0x3b de
	/// 0x15×0xe en (i % 3 · 0x15, i / 3 · 0xe), texto i + 0x23, estilo 3, fuente 6, hundido si es la cantidad elegida; colores negro, gris,
	/// blanco, negro, blanco y verde. Su acción es ~FUN_00456aed (manda la cantidad de la unidad enfocada por la red: 0.4).</summary>
	public sealed class QtyButton : Button
	{
		// FUN_00457de1: constructor de QtyButton
		public QtyButton(Interfaz ui, byte i, bool hundido, System.Action<Button> accion)
			: base(ui, 0x3b, (short)(i % 3 * 0x15), (short)(i / 3 * 0xe), 0x15, 0xe, accion, (ushort)(i + 0x23), 3, 0, 6, 0, hundido,
				ui.Negro, ui.Gris, ui.Blanco, ui.Negro, ui.Blanco, ui.Verde) { }

		/// <summary>vslot 0x8 (FUN_00457e4f).</summary>
		public override string Nombre() { Traza(0x08); return "QtyButtonObj"; }

		/// <summary>vslot 0x18 (FUN_00457e55): el interior (un píxel adentro del borde) granate con texto blanco, o blanco con texto negro si
		/// está hundido (+0x12 &amp; 0x20); el texto centrado (0x34 y luego 0x30) en fuente 0 y alineación 0xf; con +0x12 &amp; 4, dos marcos
		/// blancos: el del botón y uno un píxel por fuera.</summary>
		public override void Dibujar(IPintor p)
		{
			Traza(0x18);
			bool hundido = (Estado & 0x20) != 0;
			p.Rectangulo(X0 + 1, Y0 + 1, X1 - 1, Y1 - 1, hundido ? Ui.Blanco : Ui.Granate);
			uint color = hundido ? Ui.Negro : Ui.Blanco;
			int y = CentroY(), x = CentroX();
			p.Texto(x, y, Ui.Texto(Texto), 0, color, 0xf);
			if ((Estado & 4) != 0)
			{
				Win.Recuadro(p, X0, Y0, X1, Y1, Ui.Blanco);
				Win.Recuadro(p, X0 - 1, Y0 - 1, X1 + 1, Y1 + 1, Ui.Blanco);
			}
		}
	}
}
