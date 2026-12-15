using Godot;

namespace OpenArsenal.Godot.Juego;

/// <summary>El exe deja la caja «loading» en pantalla hasta que la partida está lista; Godot descarga la escena del menú al cargar la de la partida. Esto conserva el último cuadro
/// del menú (con la caja) en una capa de la raíz, que sobrevive al cambio de escena, hasta unos cuadros después de armada la pantalla de la partida.</summary>
public static class PantallaCarga
{
	static CanvasLayer capa;
	static TextureRect imagen;
	static SceneTree arbol;
	const double TopeSegundos = 30;   // si la escena siguiente nunca arma la pantalla de la partida, no se queda tapada

	/// <summary>Antes de cambiar de escena: el último cuadro dibujado queda a pantalla completa.</summary>
	public static void Mantener(SceneTree a, Viewport vista)
	{
		Soltar();
		arbol = a;
		var img = DisplayServer.GetName() == "headless" ? null : vista.GetTexture()?.GetImage();   // sin ventana no hay cuadro que sostener
		if (img == null)
			return;
		var tex = ImageTexture.CreateFromImage(img);
		imagen = new TextureRect { Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, TextureFilter = CanvasItem.TextureFilterEnum.Nearest, MouseFilter = Control.MouseFilterEnum.Ignore };
		capa = new CanvasLayer { Layer = 100 };
		capa.AddChild(imagen);
		a.Root.AddChild(capa);
		a.ProcessFrame += Ajustar;
		Ajustar();
		a.CreateTimer(TopeSegundos).Timeout += Soltar;
		GD.Print("[carga] último cuadro del menú sostenido hasta la partida");
	}

	static void Ajustar()
	{
		if (imagen != null && GodotObject.IsInstanceValid(imagen))
		{
			// el lienzo mide el tamaño del contenido (960×540 en los menús, la resolución de la partida) o, sin escala de contenido, el de la ventana
			var raiz = arbol.Root;
			imagen.Size = raiz.ContentScaleMode == Window.ContentScaleModeEnum.Disabled ? new Vector2(DisplayServer.WindowGetSize().X, DisplayServer.WindowGetSize().Y) : new Vector2(raiz.ContentScaleSize.X, raiz.ContentScaleSize.Y);
		}
	}

	/// <summary>La partida ya dibujó: tras unos cuadros se quita la capa.</summary>
	public static void SoltarTras(SceneTree a, int cuadros)
	{
		if (capa == null)
			return;
		int n = cuadros;
		void Cuenta()
		{
			if (--n > 0) return;
			a.ProcessFrame -= Cuenta;
			Soltar();
		}

		a.ProcessFrame += Cuenta;
	}

	/// <summary>Quita la capa sostenida; se puede llamar varias veces (tope de tiempo, la partida ya dibujó, vuelta al menú): desconecta una sola vez.</summary>
	public static void Soltar()
	{
		if (arbol != null)
		{
			arbol.ProcessFrame -= Ajustar;
			arbol = null;
		}

		if (capa != null && GodotObject.IsInstanceValid(capa))
			capa.QueueFree();
		capa = null; imagen = null;
	}
}
