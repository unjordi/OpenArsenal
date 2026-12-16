using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenArsenal.Presentacion.Widgets;

namespace OpenArsenal.Godot.Vista
{
	/// <summary>Los modos de vídeo de la partida sobre la ventana de Godot: la lista (FUN_0047a3de) y fijar uno (FUN_0042157a). Un píxel del
	/// juego mide <see cref="Zoom"/> píxeles de la ventana (la cámara de la partida), así que el modo (w, h) es una ventana de (w, h) · zoom.</summary>
	public static class ModosVideo
	{
		/// <summary>La escala de la cámara de la partida (Principal).</summary>
		public static float Zoom = 1;

		/// <summary>Píxeles de la interfaz de la partida (HUD, carpetas, minimapa) por píxel de la pantalla del modo: el mapa sigue a 1×1 y la interfaz se
		/// dibuja a esta escala (2 por omisión, <see cref="OpenArsenal.Godot.Juego.OpcionesRemake.EscalaInterfaz"/>; 1 en el editor).</summary>
		public static float EscalaUiPedida = 2;

		/// <summary>La escala vigente: la pedida, sin que la pantalla lógica baje de 640 × 480 (el mínimo del exe); en un modo chico (800 × 600…) la interfaz va a 1×.</summary>
		public static float EscalaUi
		{
			get => Ancho <= 0 ? EscalaUiPedida : System.Math.Max(1f, (float)System.Math.Floor(System.Math.Min(EscalaUiPedida, System.Math.Min(Ancho / 640f, Alto / 480f))));
			set => EscalaUiPedida = value;
		}

		/// <summary>Píxeles de la ventana por píxel de la interfaz de la partida.</summary>
		public static float PxPorUi => EscalaUi * Zoom;

		/// <summary>La pantalla lógica de la interfaz: el modo (la ventana) entre su escala. El exe da los mismos números a todo (mapa e interfaz).</summary>
		public static short AnchoUi => (short)(Ancho / EscalaUi);
		public static short AltoUi => (short)(Alto / EscalaUi);

		/// <summary>DAT_004c9194 × DAT_004c9198: el modo vigente; 0 × 0 hasta el primer <see cref="Fijar"/>.</summary>
		public static short Ancho, Alto;

		/// <summary>Los candidatos cuando el sistema no da sus modos (<see cref="ModosSistema"/> vacío: Android, sin ventana, sin xrandr).</summary>
		static readonly (short W, short H)[] Estandar =
		{
			(640, 480), (800, 600), (1024, 768), (1152, 864), (1280, 720), (1280, 768), (1280, 800), (1280, 960), (1280, 1024), (1360, 768),
			(1366, 768), (1440, 900), (1600, 900), (1600, 1200), (1680, 1050), (1920, 1080), (1920, 1200), (2560, 1440), (2560, 1600),
		};

		static List<ModoVideo> lista;

		/// <summary>DAT_004c9150: la lista de modos. FUN_0047a44b pide al sistema los modos de la pantalla principal (EnumDisplayModes) y el callback FUN_0047a3de agrega
		/// los de al menos 640 × 480 con +0x10 disponible = 1; aquí <see cref="ModosSistema"/>, con los estándar si el sistema no los da. Se arma una vez (Godot pinta
		/// a una sola profundidad). NOTA DEL REMAKE: se juega en ventana, así que solo entran los que caben en el área útil de la pantalla.</summary>
		public static IReadOnlyList<ModoVideo> Lista => lista ??= QueCaben(Candidatos()) is { Count: > 0 } l ? l : QueCaben(Estandar);   // si ninguno del sistema cabe en ventana, los estándar

		static List<ModoVideo> QueCaben(IEnumerable<(short W, short H)> modos) => modos.Where(m => m.W >= 0x280 && m.H >= 0x1e0 && Cabe(m.W, m.H))
			.Select(m => new ModoVideo { Ancho = m.W, Alto = m.H, Disponible = true }).ToList();

		static IEnumerable<(short W, short H)> Candidatos()
		{
			var sistema = SinVentana ? new List<(short, short)>() : ModosSistema.Leer(CentroDeLaVentana());
			if (!SinVentana)
				RegistrarPantallas();
			global::Godot.GD.Print($"[video] modos del sistema: {(sistema.Count == 0 ? "ninguno (los estándar)" : string.Join(" ", sistema.Select(m => $"{m.Item1}x{m.Item2}")))}");
			return sistema.Count > 0 ? sistema : Estandar;
		}

		static bool SinVentana => DisplayServer.GetName() == "headless";

		/// <summary>El centro de la ventana relativo a la esquina de la pantalla principal, en las unidades del sistema (en macOS Godot mide en puntos ×
		/// <see cref="DisplayServer.ScreenGetMaxScale"/>): para leer los modos de la pantalla donde está la ventana.</summary>
		static (double X, double Y) CentroDeLaVentana()
		{
			var c = DisplayServer.WindowGetPosition() + DisplayServer.WindowGetSize() / 2 - DisplayServer.ScreenGetPosition(DisplayServer.GetPrimaryScreen());
			var escala = System.OperatingSystem.IsMacOS() ? System.Math.Max(DisplayServer.ScreenGetMaxScale(), 0.01f) : 1f;
			return (c.X / escala, c.Y / escala);
		}

		/// <summary>La ventana de (w, h) · zoom con su barra de título y bordes cabe en el área útil de la pantalla donde está la ventana.</summary>
		static bool Cabe(int w, int h)
		{
			if (SinVentana)
				return true;
			var libre = Libre();
			return w * Zoom * UnidadesPorPixel() <= libre.X && h * Zoom * UnidadesPorPixel() <= libre.Y;
		}

		/// <summary>Unidades de Godot por píxel físico en la pantalla de la ventana: en macOS Godot mide todas las pantallas a la escala mayor (con una Retina
		/// conectada, un monitor de escala 1 mide el doble); el modo está en píxeles físicos (<see cref="ModosSistema"/>), así un píxel del juego es uno de la pantalla.</summary>
		static float UnidadesPorPixel() => DisplayServer.ScreenGetMaxScale() / System.Math.Max(DisplayServer.ScreenGetScale(DisplayServer.WindowGetCurrentScreen()), 0.01f);

		/// <summary>Lo que puede medir la ventana: a pantalla completa, la pantalla entera; en ventana, el área útil (sin barra de menús ni Dock) menos la decoración.</summary>
		static Vector2I Libre() => PantallaCompleta
			? DisplayServer.ScreenGetSize(DisplayServer.WindowGetCurrentScreen())
			: DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen()).Size - Decoracion();

		static bool PantallaCompleta => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;

		/// <summary>Barra de título y bordes de la ventana principal (cero a pantalla completa o sin bordes).</summary>
		static Vector2I Decoracion()
		{
			if (PantallaCompleta)
				return Vector2I.Zero;
			var d = DisplayServer.WindowGetSizeWithDecorations() - DisplayServer.WindowGetSize();
			return new Vector2I(System.Math.Max(d.X, 0), System.Math.Max(d.Y, 0));
		}

		static void RegistrarPantallas()
		{
			var actual = DisplayServer.WindowGetCurrentScreen();
			for (var i = 0; i < DisplayServer.GetScreenCount(); i++)
				GD.Print($"[video] pantalla {i}{(i == actual ? " (la de la ventana)" : "")}: {DisplayServer.ScreenGetSize(i).X}x{DisplayServer.ScreenGetSize(i).Y} en {DisplayServer.ScreenGetPosition(i)} · útil {DisplayServer.ScreenGetUsableRect(i)} · escala {DisplayServer.ScreenGetScale(i)}");
			GD.Print($"[video] decoración de la ventana {Decoracion()} · libre {Libre()} · unidades por píxel {UnidadesPorPixel()}");
		}

		/// <summary>FUN_0042157a: si ya es el modo vigente, verdadero; si no, busca el modo en la lista (FUN_004214db) y lo pone (la ventana de
		/// (w, h) · zoom, centrada en el área útil); el resultado queda en su +0x10 (en rojo en «Display Size» si no se pudo). Falso si no
		/// está en la lista o no cabe. FUN_0047a4f3 (SetDisplayMode, la superficie visible y la trasera) es la ventana de Godot a ese tamaño.</summary>
		public static bool Fijar(Window ventana, short w, short h)
		{
			if (w == Ancho && h == Alto)
				return true;
			var m = Lista.FirstOrDefault(x => x.Ancho == w && x.Alto == h);
			if (m == null)
				return false;
			m.Disponible = Cabe(w, h);
			if (!m.Disponible)
				return false;
			var primero = Ancho == 0;
			(Ancho, Alto) = (w, h);
			// NOTA DEL REMAKE (decisión del proyecto): el modo es la resolución interna, como un monitor a esa
			// resolución; la ventana conserva el tamaño que le dé el jugador y la imagen se escala para llenarla. Solo al arrancar toma el tamaño del modo.
			if (primero)
				TamanoDelModo(ventana);

			GD.Print($"[video] modo {w}x{h} · ventana {(ventana != null && !SinVentana ? ventana.Size.ToString() : "sin ventana")}");
			return true;
		}

		/// <summary>En ventana, la ventana del tamaño del modo (en píxeles físicos), centrada en el área útil contando la barra de título.</summary>
		static void TamanoDelModo(Window ventana)
		{
			if (SinVentana || ventana == null || ventana.Mode != Window.ModeEnum.Windowed || Ancho == 0)
				return;
			var tam = new Vector2I((int)(Ancho * Zoom * UnidadesPorPixel()), (int)(Alto * Zoom * UnidadesPorPixel()));
			var util = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
			var deco = Decoracion();
			ventana.Size = tam;
			ventana.Position = util.Position + (util.Size - tam - deco) / 2 + new Vector2I(0, deco.Y);
		}

		/// <summary>NOTA DEL REMAKE (el exe solo corría a pantalla completa): pantalla completa (la imagen del modo escalada a la pantalla, ratón encerrado)
		/// o ventana del tamaño del modo. La lista de modos se rehace (a pantalla completa caben los de la pantalla entera) y, si el modo vigente ya no
		/// cabe, se fija el mayor que quepa. Devuelve si cambió el modo.</summary>
		public static bool CambiarPantallaCompleta(Window ventana, bool completa)
		{
			if (SinVentana || ventana == null)
				return false;
			ventana.Mode = completa ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
			lista = null;
			var cambio = false;
			if (Ancho != 0 && !Cabe(Ancho, Alto) && Lista.LastOrDefault() is { } mayor)
			{
				(Ancho, Alto) = (0, 0);
				cambio = Fijar(ventana, mayor.Ancho, mayor.Alto);
			}
			else
				TamanoDelModo(ventana);
			Raton(ventana);
			GD.Print($"[video] {(completa ? "pantalla completa" : "ventana")} · modo {Ancho}x{Alto} · ventana {ventana.Size}");
			return cambio;
		}

		/// <summary>Al arrancar, la de <see cref="OpenArsenal.Godot.Juego.OpcionesRemake.PantallaCompleta"/>, antes de fijar el primer modo.</summary>
		public static void ModoDeVentanaInicial(Window ventana)
		{
			if (!SinVentana && ventana != null && OpenArsenal.Godot.Juego.OpcionesRemake.PantallaCompleta)
				ventana.Mode = Window.ModeEnum.Fullscreen;
		}

		/// <summary>La partida dibuja a la resolución del modo y la imagen llena la ventana (sin modo fijado, a la resolución de la ventana).</summary>
		public static void EscalarPartida(Window ventana)
		{
			if (ventana == null)
				return;
			if (Ancho == 0)
			{
				ventana.ContentScaleMode = Window.ContentScaleModeEnum.Disabled;
				ventana.ContentScaleSize = Vector2I.Zero;
				return;
			}

			ventana.ContentScaleSize = new Vector2I(Ancho, Alto);
			ventana.ContentScaleMode = Window.ContentScaleModeEnum.Viewport;
			ventana.ContentScaleAspect = Window.ContentScaleAspectEnum.Keep;
			ventana.ContentScaleStretch = Window.ContentScaleStretchEnum.Fractional;
		}

		/// <summary>Diagnóstico: el tamaño y la posición de la ventana en cada cambio de pantalla (menú ↔ partida).</summary>
		public static void RegistrarVentana(string fase, Window ventana)
		{
			if (ventana != null)
				GD.Print($"[ventana] {fase} · tamaño {ventana.Size.X}x{ventana.Size.Y} · posición {ventana.Position.X},{ventana.Position.Y} · escala del contenido {ventana.ContentScaleMode} {ventana.ContentScaleSize.X}x{ventana.ContentScaleSize.Y}");
		}

		static ImageTexture cursorTransparente;

		static void SoltarCursor()
		{
			Input.SetCustomMouseCursor(null);
			cursorTransparente?.Dispose();
			cursorTransparente = null;
		}

		/// <summary>El puntero del sistema: en pantalla completa encerrado y oculto, como en el exe; en ventana (NOTA DEL REMAKE) libre, con un cursor
		/// transparente solo sobre el juego (que dibuja el suyo): el modo «oculto» de Godot en macOS lo esconde en toda la pantalla. En macOS el
		/// encierro de Godot (CONFINED) mueve el cursor él mismo con deltas y CGWarpMouseCursorPosition y lo desvía: ahí el puntero queda libre y
		/// transparente y <see cref="ConfinadorRaton"/> lo regresa al borde cuando sale.</summary>
		public static void Raton(Window ventana)
		{
			var completa = ventana != null && ventana.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
			if (completa && !System.OperatingSystem.IsMacOS())
			{
				Input.MouseMode = Input.MouseModeEnum.ConfinedHidden;
				return;
			}

			if (cursorTransparente == null)
			{
				cursorTransparente = ImageTexture.CreateFromImage(Image.CreateEmpty(1, 1, false, Image.Format.Rgba8));
				ventana.GetTree().Root.TreeExiting += SoltarCursor;   // al cerrar, antes que el servidor de dibujo: si no, queda una textura sin soltar
			}

			Input.SetCustomMouseCursor(cursorTransparente);
			Input.MouseMode = Input.MouseModeEnum.Visible;
			if (completa && ventana.GetNodeOrNull<ConfinadorRaton>(nameof(ConfinadorRaton)) == null)
				ventana.AddChild(new ConfinadorRaton { Name = nameof(ConfinadorRaton) });
		}

		/// <summary>El ratón no sale de la ventana: el encierro de Godot o, en macOS a pantalla completa, el del <see cref="ConfinadorRaton"/>.</summary>
		public static bool RatonEncerrado => Input.MouseMode is Input.MouseModeEnum.Confined or Input.MouseModeEnum.ConfinedHidden
		                                     || System.OperatingSystem.IsMacOS() && PantallaCompleta;
	}
}
