using Godot;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>macOS a pantalla completa: cuando el puntero sale de la ventana enfocada (hacia otra pantalla) lo regresa al punto del borde más
	/// cercano, donde el desplazamiento por el borde lo ve.</summary>
	public partial class ConfinadorRaton : Node
	{
		public override void _Notification(int what)
		{
			if (what != NotificationWMMouseExit || !System.OperatingSystem.IsMacOS()
			    || DisplayServer.WindowGetMode() is not (DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen)
			    || GetWindow() is not { } w || !w.HasFocus())
				return;
			var p = DisplayServer.MouseGetPosition() - w.Position;
			DisplayServer.WarpMouse(new Vector2I(System.Math.Clamp(p.X, 0, w.Size.X - 1), System.Math.Clamp(p.Y, 0, w.Size.Y - 1)));
		}
	}
}
