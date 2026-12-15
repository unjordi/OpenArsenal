using Godot;
using OpenArsenal.Godot.Widgets;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Un texto de la vista con contorno negro (FUN_0041dd47: Fuentes.EscribirContorno con las fuentes de arsfonts.pcx) en su
	/// posición, con la fuente y la alineación que le da su llamador (nombre del HQ 0xd / 7, nombre del arma 10 / 1).</summary>
	public partial class TextoVista : Node2D
	{
		readonly byte fuente, alineacion;
		string texto = "";
		uint color = 0xffffff;

		public TextoVista(byte fuente, byte alineacion)
		{
			(this.fuente, this.alineacion) = (fuente, alineacion);
			PintorGodot.ArchivoFuentes ??= Datos.V2("graficos/fuentes/arsfonts.pcx");
		}

		public void Poner(string t, Color c)
		{
			var rgb = (uint)c.R8 << 16 | (uint)c.G8 << 8 | (uint)c.B8;
			if (t == texto && rgb == color)
				return;
			(texto, color) = (t, rgb);
			QueueRedraw();
		}

		public override void _Draw() => new PintorGodot(this).TextoBoton(0, 0, texto, color, alineacion, fuente);
	}
}
