using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace OpenArsenal.Godot
{
	// Sirve el juego al panel en vivo de VSCodium (extensión brecolGodot, protocolo en su README): WebSocket en 127.0.0.1:puerto,
	// un panel a la vez. Manda el saludo {tipo:'hola', ancho, alto, nombre} y luego cada cuadro como JPEG (a lo más `Ritmo` por
	// segundo, y solo si el panel ya vació el anterior); recibe ratón, rueda y teclado y los inyecta como entrada de Godot.
	// Godot solo dibuja mientras alguna de sus ventanas se ve (oculta, minimizada o fuera de pantalla deja de renderizar): el juego
	// se muda a un SubViewport de tamaño fijo y la ventana nativa queda chica en una esquina, con su vista previa.
	public partial class PanelEnVivo : Node
	{
		public const double Ritmo = 20;
		static readonly Vector2I Tamano = new(1152, 648), Ventana = new(288, 162);
		const int MaxPendiente = 128 * 1024, Bufer = 8 * 1024 * 1024;

		readonly int puerto;
		readonly TcpServer servidor = new();
		WebSocketPeer ws;
		SubViewport vista;
		bool saludado;
		double espera;

		public PanelEnVivo(int puerto) { this.puerto = puerto; }

		public override void _Ready()
		{
			var e = servidor.Listen((ushort)puerto, "127.0.0.1");
			GD.Print(e == Error.Ok ? $"[panel] escuchando en ws://127.0.0.1:{puerto}" : $"[panel] no pude escuchar en {puerto}: {e}");
			CallDeferred(MethodName.Mudar);
		}

		// los nodos del juego (hermanos de este) pasan a un SubViewport que se dibuja aunque la ventana sea chica
		void Mudar()
		{
			var juego = GetParent();
			vista = new SubViewport
			{
				Size = Tamano, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Disable3D = true,
				CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
			};
			foreach (var n in juego.GetChildren())
				if (n != this)
					n.Reparent(vista, false);
			AddChild(vista);
			var previa = new CanvasLayer();
			AddChild(previa);
			previa.AddChild(new TextureRect
			{
				Texture = vista.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, AnchorRight = 1, AnchorBottom = 1,
			});
			var ventana = GetWindow();
			ventana.Title = $"ARSENAL · en VSCodium (:{puerto})";
			ventana.Size = Ventana;
			var pantalla = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
			ventana.Position = pantalla.Position + pantalla.Size - Ventana - new Vector2I(8, 8);
		}

		public override void _Process(double delta)
		{
			if (servidor.IsConnectionAvailable())
			{
				ws?.Close();
				ws = new WebSocketPeer { OutboundBufferSize = Bufer };
				ws.AcceptStream(servidor.TakeConnection());
				saludado = false;
			}
			if (ws == null)
				return;
			ws.Poll();
			var estado = ws.GetReadyState();
			if (estado == WebSocketPeer.State.Closed)
			{
				ws = null;
				return;
			}
			if (estado != WebSocketPeer.State.Open)
				return;

			while (ws.GetAvailablePacketCount() > 0)
			{
				var p = ws.GetPacket();
				if (ws.WasStringPacket())
					Inyectar(p.GetStringFromUtf8());
			}

			if (vista == null)
				return;
			var img = vista.GetTexture().GetImage();
			if (!saludado)
			{
				ws.SendText(JsonSerializer.Serialize(new { tipo = "hola", ancho = img.GetWidth(), alto = img.GetHeight(), nombre = "ARSENAL" }));
				saludado = true;
			}
			espera -= delta;
			if (espera > 0 || ws.GetCurrentOutboundBufferedAmount() > MaxPendiente)
				return;
			espera = 1 / Ritmo;
			ws.Send(img.SaveJpgToBuffer(0.85f));
		}

		static Vector2 Posicion(JsonElement m) => new(m.GetProperty("x").GetInt32(), m.GetProperty("y").GetInt32());

		void Inyectar(string texto)
		{
			JsonElement m;
			try { m = JsonDocument.Parse(texto).RootElement; }
			catch (JsonException) { return; }
			switch (m.GetProperty("tipo").GetString())
			{
				case "raton":
					var b = m.GetProperty("boton").GetInt32();
					vista?.PushInput(new InputEventMouseButton
					{
						Position = Posicion(m), GlobalPosition = Posicion(m), ButtonIndex = (MouseButton)b,
						Pressed = m.GetProperty("pulsado").GetBoolean(),
					});
					break;
				case "mover":
					vista?.PushInput(new InputEventMouseMotion { Position = Posicion(m), GlobalPosition = Posicion(m) });
					break;
				case "rueda":
					var r = m.GetProperty("arriba").GetBoolean() ? MouseButton.WheelUp : MouseButton.WheelDown;
					vista?.PushInput(new InputEventMouseButton { Position = Posicion(m), GlobalPosition = Posicion(m), ButtonIndex = r, Pressed = true });
					vista?.PushInput(new InputEventMouseButton { Position = Posicion(m), GlobalPosition = Posicion(m), ButtonIndex = r, Pressed = false });
					break;
				case "tecla":
					var k = Tecla(m.GetProperty("codigo").GetString());
					if (k != Key.None)
						Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = m.GetProperty("pulsado").GetBoolean() });
					break;
			}
		}

		static readonly Dictionary<string, Key> Nombradas = new()
		{
			["ArrowLeft"] = Key.Left, ["ArrowRight"] = Key.Right, ["ArrowUp"] = Key.Up, ["ArrowDown"] = Key.Down,
			["Space"] = Key.Space, ["Enter"] = Key.Enter, ["Escape"] = Key.Escape, ["Tab"] = Key.Tab, ["Backspace"] = Key.Backspace,
			["ShiftLeft"] = Key.Shift, ["ShiftRight"] = Key.Shift, ["ControlLeft"] = Key.Ctrl, ["ControlRight"] = Key.Ctrl,
			["AltLeft"] = Key.Alt, ["AltRight"] = Key.Alt, ["MetaLeft"] = Key.Meta, ["MetaRight"] = Key.Meta,
			["Delete"] = Key.Delete, ["Home"] = Key.Home, ["End"] = Key.End, ["PageUp"] = Key.Pageup, ["PageDown"] = Key.Pagedown,
		};

		// KeyboardEvent.code del navegador → tecla de Godot (letras KeyA…KeyZ, dígitos Digit0…Digit9, F1…F12 y las nombradas)
		public static Key Tecla(string codigo)
		{
			if (string.IsNullOrEmpty(codigo))
				return Key.None;
			if (Nombradas.TryGetValue(codigo, out var k))
				return k;
			if (codigo.Length == 4 && codigo.StartsWith("Key") && codigo[3] is >= 'A' and <= 'Z')
				return Key.A + (codigo[3] - 'A');
			if (codigo.Length == 6 && codigo.StartsWith("Digit") && codigo[5] is >= '0' and <= '9')
				return Key.Key0 + (codigo[5] - '0');
			if (codigo.Length is 2 or 3 && codigo[0] == 'F' && int.TryParse(codigo[1..], out var f) && f is >= 1 and <= 12)
				return Key.F1 + (f - 1);
			return Key.None;
		}
	}
}
