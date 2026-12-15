using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Presentacion.Sala;

/// <summary>Cuadro de mensaje con un campo de texto (el nombre de la partida al guardar: texto 0x390, id 0x11e).</summary>
public static class CuadroEntrada
{
	/// <summary>FUN_004756b8: si no hay ya un widget <paramref name="id"/>, un OkPanel con ese id (tipo 1, <paramref name="aceptar"/>, sin
	/// cancelar, 0x139 × 0x61) agregado a la raíz (FUN_0047d7f4), con el texto <paramref name="texto"/> de la tabla en un TextBox 7 en
	/// (0x14, 0x19) de 0x69 × 0xf (fuente 7, blanco, alineación 6) y el campo 0x14 en (0x82, 0x19) de 0x96 × 0xf sobre
	/// <paramref name="buffer"/> (hasta <paramref name="maximo"/>, con <paramref name="permitidos"/>, estilo 0x50, fuente 6; negro, rojo
	/// claro, rojo oscuro y blanco), que queda con el foco del teclado (DAT_004d6760). Devuelve el campo (null si ya había cuadro).</summary>
	public static InputBox Pedir(Interfaz ui, byte[] buffer, byte maximo, System.Action aceptar, ushort texto, Set256 permitidos, ushort id)
	{
		if (ui.BuscarId(id) != null)
			return null;
		var q = new OkPanel(ui, id, 1, aceptar, null, 0x139, 0x61);
		(ui.Raiz as Panel)?.Agregar(q);
		q.Agregar(new TextBox(ui, 7, 0x14, 0x19, 0x69, 0xf, System.Text.Encoding.Latin1.GetBytes(ui.Texto(texto) + "\0"), 7, ui.Blanco, 6));
		var campo = new InputBox(ui, 0x14, 0x82, 0x19, 0x96, 0xf, buffer, maximo, permitidos, 0x50, 6, null, ui.Negro, ui.RojoClaro,
			ui.RojoOscuro, ui.Blanco);
		ui.Foco = campo;
		q.Agregar(campo);
		return campo;
	}
}
