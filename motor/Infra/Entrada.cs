using System;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Procedimiento de ventana del exe (FUN_0047b1ff): lo que deja el sistema para el ratón (botones DAT_004cae90 y posición
	/// DAT_004cae92/94, que lee FUN_00446d99) y a quién pasa las teclas. Solo WM_MOUSEMOVE mueve la posición; los botones salen de las
	/// banderas MK_ del wParam en los mensajes de botón (izquierdo, derecho, medio → bits 1, 2, 4).</summary>
	public sealed class Ventana
	{
		public ushort Botones;      // DAT_004cae90
		public short X, Y;          // DAT_004cae92 / DAT_004cae94

		/// <summary>WM_KEYDOWN / WM_SYSKEYDOWN (FUN_0042bae1) con la tecla virtual en 16 bits.</summary>
		public Action<ushort> TeclaAbajo;

		/// <summary>WM_KEYUP / WM_SYSKEYUP (FUN_0042bf1a).</summary>
		public Action<ushort> TeclaArriba;

		/// <summary>WM_ACTIVATEAPP al activarse: FUN_0047a669 (restaurar la superficie) y luego FUN_0042bfcf (modificadores).</summary>
		public Action Restaurar, Modificadores;

		/// <summary>WM_SETCURSOR: SetCursor(NULL).</summary>
		public Action OcultarCursor;

		/// <summary>Procesa un mensaje; devuelve false cuando el exe responde 0 sin pasar a DefWindowProc (WM_DESTROY, WM_CLOSE, WM_QUIT,
		/// WM_ACTIVATEAPP y 0x400).</summary>
		public bool Mensaje(uint msg, uint wParam, uint lParam)
		{
			if (msg > 0x104)
			{
				if (msg < 0x206)
				{
					if (msg < 0x204)
					{
						if (msg == 0x105)
						{
							TeclaArriba?.Invoke((ushort)wParam);
							return true;
						}

						if (msg == 0x200)
						{
							X = (short)lParam;
							Y = (short)(lParam >> 16);
							return true;
						}

						if (msg < 0x201 || msg > 0x202)
							return true;
					}
				}
				else
				{
					if (msg < 0x207)
						return true;
					if (msg > 0x208)
						return msg != 0x400;
				}

				Botones = (ushort)((Botones & ~7) | (wParam & 3) | ((wParam & 0x10) != 0 ? 4u : 0u));
				return true;
			}

			switch (msg)
			{
				case 0x100:
				case 0x104:
					TeclaAbajo?.Invoke((ushort)wParam);
					return true;
				case 2:
				case 0x10:
				case 0x12:
					return false;
				case 0x1c:
					if (wParam != 0)
					{
						Restaurar?.Invoke();
						Modificadores?.Invoke();
					}

					return false;
				case 0x20:
					OcultarCursor?.Invoke();
					return true;
				case 0x101:
					TeclaArriba?.Invoke((ushort)wParam);
					return true;
				default:
					return true;
			}
		}
	}
}
