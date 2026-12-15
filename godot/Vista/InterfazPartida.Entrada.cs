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
	/// <summary>La entrada de la partida (FUN_0047a2c9): las teclas del exe (FUN_00479f67) y el borde de la pantalla (FUN_0041ea1a).</summary>
	public partial class InterfazPartida
	{
		/// <summary>La entrada de la partida (FUN_0047a2c9): la tecla del cuadro, los modificadores (DAT_004c93f8) y lo que llama cada tecla de
		/// FUN_00479f67.</summary>
		sealed class EntradaBorde : IEntradaPartida
		{
			public InterfazPartida J;
			public int Estado { get => J.ui.Tecla; set => J.ui.Tecla = (ushort)value; }   // DAT_004bb36c: la misma global que lee el cuadro de texto con foco
			public uint Banderas => J.ui.Teclado?.Banderas ?? 0;
			public ushort OpcionesPartida { get; set; }
			public bool TeclaEditor() => false;
			public void Llamar(uint funcion, int argumento = 0)
			{
				switch (funcion)
				{
					case 0x004220a2: J.g.Elegir(argumento); break;     // 0–9: el grupo
					case 0x00422145: J.g.Disolver(argumento); break;   // alt + 0–9
					case 0x004222ee: J.g.Asignar(argumento); break;    // control + 0–9
					case 0x00474df5: J.datosPantalla?.CambiarVelocidad(argumento != 0); break;   // + / −
					case 0x0044dc71: J.AlternarPausa(); break;   // P / Pausa: la orden de red 1 que la partida local ejecuta al momento (FUN_0044dc82)
					case 0x004777f2: J.CambiarModo(640, 480); break;     // F9–F12: FUN_004777f2, FUN_00477804, FUN_00477816 y FUN_00477828 llaman a FUN_0047aef9 con su modo
					case 0x00477804: J.CambiarModo(800, 600); break;
					case 0x00477816: J.CambiarModo(1024, 768); break;
					case 0x00477828: J.CambiarModo(1280, 1024); break;
					case 0x0044e20e: Charla.Abrir(J.ui, this, J.bufferCharla, J.EnviarCharla); break;   // Enter: la caja del mensaje
					default: J.datosPantalla?.Accion(funcion)?.Invoke(null); break;   // M (0x00474e27), tabulador (0x00474ecf), F1 (0x00475e0e), Escape (0x00475822)
				}
			}
		}

		readonly EntradaBorde entradaBorde;
		readonly byte[] bufferCharla = new byte[0x28];   // DAT_004d3390

		/// <summary>FUN_0044e167 → comando 0x24 → FUN_0044e1b1 (la sesión local lo ejecuta al momento; con la lista de mensajes 0x23 de la partida
		/// abierta): el texto (a lo más 0x27 caracteres) entra a la lista con el color del jugador (FUN_0046bb72, tono 10; FUN_00443064) y suena 0x46.</summary>
		void EnviarCharla()
		{
			var n = System.Array.IndexOf(bufferCharla, (byte)0);
			if (n <= 0)
				return;
			var texto = System.Text.Encoding.Latin1.GetString(bufferCharla, 0, System.Math.Min(n, 0x27));
			var color = ui.ColorJugador?.Invoke((byte)partida.Local, 10) ?? ui.Blanco;
			Hud.AgregarMensaje(ui, texto, color, 0xffff);
			ui.Mezclador?.Reproducir(0x46);
		}

		CapturaPantalla captura;

		/// <summary>NOTA DEL REMAKE (decisión del proyecto): con el panel de cantidades abierto, el 1–9 del teclado numérico elige la cantidad; sin él, el grupo, como
		/// en el exe. Verdadero si la tomó.</summary>
		bool CantidadPorNumpad(int n)
		{
			if (menu.Actual == null || g.Enfocada is not ObjetoPartida { ConCantidad: true } w || w.Dueno != cp.Local)
				return false;
			w.PonerCantidad(n);
			return true;
		}

		/// <summary>FUN_0042ba4f + FUN_0047a2c9 (la parte de las teclas): la siguiente tecla de la cola es la del cuadro y, sin foco de teclado,
		/// la toman las teclas de la partida (FUN_00479f67). El paneo con flechas lo hace la cámara de Principal.</summary>
		void TeclasDeLaPartida()
		{
			if (Editor || vistaPartida == null || SoloCursor)
				return;
			if (ui.Teclado == null) { ui.Teclado = new Teclado(ui); Juego.BloqueosTeclado.Aplicar(ui.Teclado); }
			ui.Teclado.Tomar();
			if (cuadro == 30 && Juego.BanderasPruebas.Tiene("captura_pantalla"))   // pruebas: Control + F1 al cuadro 30
				ui.Teclado.Capturas++;
			if (ui.Teclado.Capturas > 0)   // Control + 0x111 (FUN_0042ba4f → FUN_0045cc0d)
			{
				ui.Teclado.Capturas = 0;
				(captura ??= AddChildRet(new CapturaPantalla())).Tomar(ui, 0xffff);
			}
			entradaBorde.Estado = ui.Tecla;
			if (entradaBorde.Estado != 0x100 && ui.Foco == null && (EntradaPartida.Teclas(entradaBorde) || Panear() || (ui.BuscarId(0x88) as ClockPanel)?.Atajo(ui.Tecla) == true))
				entradaBorde.Estado = 0x100;
		}

		/// <summary>FUN_0041eb79 (la tecla que FUN_0047a2c9 no tomó en FUN_00479f67): las flechas mueven la cámara 24 px, 48 con mayúsculas.</summary>
		bool Panear()
		{
			if (CentroCamara == null || partida == null)
				return false;
			var v = GetViewport().GetVisibleRect().Size;
			var cam = camaraBorde;   // FUN_0044393f, FUN_00443951, FUN_00443963 y FUN_00443975 ponen los límites de la pantalla (DAT_004ca484/86/88 = ancho − 1 y alto − 1): son el viewport
			(cam.Ancho, cam.Alto, cam.AnchoMundo, cam.AltoMundo) = ((int)v.X, (int)v.Y, partida.Mundo.Ancho * 24, partida.Mundo.Alto * 24);
			var c = CentroCamara();
			cam.Centrar((short)c.X, (short)c.Y);
			if (!EntradaPartida.Panear(cam, entradaBorde))
				return false;
			MoverCamara?.Invoke(new Vector2(cam.CentroX, cam.CentroY));
			return true;
		}
		bool ratonVisto;   // el ratón ya entró en la ventana (sin un movimiento, la posición 0,0 no es una esquina)

		/// <summary>FUN_0041ea1a (el borde de la entrada de la partida, FUN_0047a2c9): el ratón a menos de 2 px de un borde pone la flecha de su dirección
		/// (cursores 26–33) y desplaza la cámara con los escalones del exe.</summary>
		void BordeDeLaVista()
		{
			if (CentroCamara == null || partida == null || !ratonVisto || SoloCursor)
				return;
			// NOTA DEL REMAKE (decisión del proyecto): en ventana el ratón sale libre y, fuera de la ventana, la vista no se desplaza
			if (!ratonDentro)
			{
				SoltarFlechaDelBorde();
				return;
			}

			// el área donde se dibuja la partida es el viewport (la pantalla lógica del exe), no la ventana: el ratón se mide en ella y, fuera de ella (las
			// franjas de una ventana con otra proporción), cuenta como el borde más cercano, igual que el ratón del exe, que no sale de la pantalla
			var v = GetViewport().GetVisibleRect().Size;
			var cam = camaraBorde;
			(cam.Ancho, cam.Alto, cam.AnchoMundo, cam.AltoMundo) = ((int)v.X, (int)v.Y, partida.Mundo.Ancho * 24, partida.Mundo.Alto * 24);
			var c = CentroCamara();
			var (cx, cy) = ((short)c.X, (short)c.Y);
			cam.Centrar(cx, cy);
			var (anchoAnt, altoAnt, animar) = (ui.AnchoPantalla, ui.AltoPantalla, ui.Animar);
			(ui.AnchoPantalla, ui.AltoPantalla, ui.Animar) = ((short)v.X, (short)v.Y, ui.AnimarPaneles);
			// NOTA DEL REMAKE: con el ratón confinado, macOS no lo deja llegar a las últimas columnas de la ventana (medido: 2556 de 2560); lo que queda a
			// menos de 4 px del borde derecho o del de abajo cuenta como el último píxel, que es donde el exe lo deja en pantalla completa
			float rx = raton.X >= v.X - 4 ? v.X - 1 : raton.X, ry = raton.Y >= v.Y - 4 ? v.Y - 1 : raton.Y;
			var (uiX, uiY) = (ui.Raton.X, ui.Raton.Y);   // el ratón de los widgets (píxeles de la interfaz): el borde mide en píxeles del mapa y se lo devuelve
			(ui.Raton.X, ui.Raton.Y) = ((short)Mathf.Clamp(rx, 0, v.X - 1), (short)Mathf.Clamp(ry, 0, v.Y - 1));
			EntradaPartida.Borde(ui, cam, entradaBorde);
			(ui.AnchoPantalla, ui.AltoPantalla, ui.Animar) = (anchoAnt, altoAnt, animar);
			(ui.Raton.X, ui.Raton.Y) = (uiX, uiY);
			if ((entradaBorde.OpcionesPartida & 1) != 0)
				entradaBorde.OpcionesPartida = (ushort)(entradaBorde.OpcionesPartida & 0xfffe | 2);   // FUN_0047a2c9: la flecha del borde manda mientras el ratón siga en él
			else
				SoltarFlechaDelBorde();
			if (cam.CentroX != cx || cam.CentroY != cy)
			{
				if (!bordeAvisado)
					GD.Print($"[borde] ratón {ui.Raton.X},{ui.Raton.Y} en {v.X}×{v.Y}: cursor {ui.Raton.Cursor}, la cámara va de {cx},{cy} a {cam.CentroX},{cam.CentroY}");
				bordeAvisado = true;
				MoverCamara?.Invoke(new Vector2(cam.CentroX, cam.CentroY));
			}
		}

		/// <summary>El final de FUN_0047a2c9: al salir del borde, el widget bajo el ratón vuelve a poner su cursor (vslot 0x88).</summary>
		void SoltarFlechaDelBorde()
		{
			if ((entradaBorde.OpcionesPartida & 2) == 0)
				return;
			entradaBorde.OpcionesPartida &= 0xfffd;
			ui.Bajo?.CursorPorEstilo();
		}

		bool bordeAvisado;
		bool ratonDentro = true;   // el ratón está sobre la ventana y esta tiene el foco: sin eso, la última posición cerca de un borde no sigue desplazando

		public override void _Notification(int what)
		{
			// con el ratón confinado el sistema avisa «el ratón salió» al tocar el último píxel de la ventana (el borde derecho en macOS) aunque no pueda salir: no
			// cuenta (el exe siempre recibe el ratón); solo la pérdida de foco lo suelta
			var confinado = ModosVideo.RatonEncerrado;
			if ((what == NotificationWMMouseExit && !confinado) || what == NotificationWMWindowFocusOut || what == NotificationApplicationFocusOut)
				ratonDentro = false;
			else if (what == NotificationWMMouseEnter || what == NotificationWMWindowFocusIn || what == NotificationApplicationFocusIn)
				ratonDentro = true;
			if ((what == NotificationApplicationFocusIn || what == NotificationWMWindowFocusIn) && ui.Teclado != null)
				Juego.BloqueosTeclado.Aplicar(ui.Teclado);   // WM_ACTIVATEAPP: FUN_0042bfcf
		}
	}
}
