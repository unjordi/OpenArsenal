using System.Collections.Generic;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Procedimiento de ventana del exe (FUN_0047b1ff) con valores del exe (prueba_adf.py, escrituras: wndproc, caso 0 de la semilla 16).
	public class EntradaTests
	{
		[Fact]
		public void ComoElExe()
		{
			var v = new Ventana { Botones = 55459, X = -10189, Y = 5638 };
			var ll = new List<string>();
			v.TeclaArriba = t => ll.Add($"arriba{t}");
			v.TeclaAbajo = t => ll.Add($"abajo{t}");
			v.OcultarCursor = () => ll.Add("cursor");
			(uint Msg, uint W, uint L, bool Def, ushort B, short X, short Y, string Ll)[] casos =
			{
				(3, 1602315166, 663612841, true, 55459, -10189, 5638, ""),
				(0x104, 0x10041, 0, true, 55459, -10189, 5638, "abajo65"),                // WM_SYSKEYDOWN (Alt + tecla): la tecla baja, en 16 bits
				(0x105, 1358961603, 282316607, true, 55459, -10189, 5638, "arriba7107"),   // WM_SYSKEYUP: la tecla en 16 bits
				(0x20a, 3649841989, 2111113548, true, 55459, -10189, 5638, ""),           // la rueda no toca nada
				(0x203, 1, 1585912035, true, 55459, -10189, 5638, ""),                    // doble clic: tampoco
				(0x205, 19, 304480904, true, 55463, -10189, 5638, ""),                    // botón: MK_ izq., der. y medio → 7; la posición no
				(0x106, 0, 3621577459, true, 55463, -10189, 5638, ""),
				(0x400, 4294901777, 1097258600, false, 55463, -10189, 5638, ""),
				(0x20, 3, 2256590034, true, 55463, -10189, 5638, "cursor"),
				(0x12, 4294901777, 1748017740, false, 55463, -10189, 5638, ""),
				(0x200, 3136408014, 1116161083, true, 55463, 17467, 17031, ""),           // WM_MOUSEMOVE: solo la posición
			};
			foreach (var c in casos)
			{
				ll.Clear();
				Assert.Equal(c.Def, v.Mensaje(c.Msg, c.W, c.L));
				Assert.Equal((c.B, c.X, c.Y, c.Ll), (v.Botones, v.X, v.Y, string.Join("+", ll)));
			}
		}
	}
}
