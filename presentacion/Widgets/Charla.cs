namespace OpenArsenal.Presentacion.Widgets;

/// <summary>El cuadro para escribir un mensaje en la partida (FUN_0044e20e, teclas 0x103 y 0x104).</summary>
public static class Charla
{
	/// <summary>FUN_0044e20e: si no hay un widget 0x100, vacía el búfer (DAT_004d3390), borra la tecla pendiente (0x100) y abre un OkPanel
	/// 0x100 de tipo 3 (0x139×0x61) que al aceptar envía (~FUN_0044e167), con el texto 0x3ba (7 en (0x14, 0x19) de 0x69×0xf, fuente 7,
	/// blanco, alineación 6) y el campo 0x14 en (0x82, 0x19) de 0x96×0xf de hasta 0x27 caracteres del conjunto con acentuados, estilo
	/// 0x50, fuente 9, que toma el foco del teclado.</summary>
	public static void Abrir(Interfaz ui, IEntradaPartida d, byte[] bufer, System.Action enviar)
	{
		if (ui.BuscarId(0x100) != null) return;
		bufer[0] = 0;
		d.Estado = 0x100;
		var q = new OkPanel(ui, 0x100, 3, enviar, null, 0x139, 0x61);
		(ui.Raiz as Panel)?.Agregar(q);
		q.Agregar(new TextBox(ui, 7, 0x14, 0x19, 0x69, 0xf, System.Text.Encoding.Latin1.GetBytes(ui.Texto(0x3ba) + "\0"), 7, ui.Blanco, 6));
		ui.Foco = new InputBox(ui, 0x14, 0x82, 0x19, 0x96, 0xf, bufer, 0x27, Set256.Interfaz().Nombre, 0x50, 9, null,
			ui.Negro, ui.RojoClaro, ui.RojoOscuro, ui.Blanco);
		q.Agregar(ui.Foco);
	}
}
