namespace OpenArsenal.Motor.Unidades
{
	// Trabajos de movimiento del despacho de GroundObj (FUN_0042f855), comunes al camión y a las demás unidades de tierra.
	public static class GroundObj
	{
		/// <summary>GoDest (vslot 0x394 = FUN_0042d00b): sigue la ruta; si no puede, aborta; al llegar, saca el trabajo.</summary>
		public static void GoDest(Movil m, Trabajos t, System.Action abortar)
		{
			var r = m.Seguir();
			if (r == Movil.Seguimiento.Fallo)
				abortar();
			else if (r == Movil.Seguimiento.Llego)
				t.Sacar();
		}

		/// <summary>CloseDst (vslot 0x3f4 = FUN_0042d039): sigue la ruta; si no puede o llegó, saca el trabajo.</summary>
		public static void CloseDst(Movil m, Trabajos t)
		{
			if (m.Seguir() <= Movil.Seguimiento.Llego)
				t.Sacar();
		}

		/// <summary>CloseGoal (trabajo 0x47, vslot 0x404 = FUN_0042d1a6): con la meta (+0x5e) a más de la var 0x18 de su celda, GoDest
		/// (0x394); si no, para (0x39c) y saca el trabajo.</summary>
		public static void CloseGoal(Movil m, Trabajos t, System.Action abortar)
		{
			var d = (byte)m.Mundo.Distancia(m.Celda & 0xff, m.Celda >> 8, m.Destino & 0xff, m.Destino >> 8);
			if ((ushort)t.Leer(0x18) < d)
				GoDest(m, t, abortar);
			else
			{
				m.Detener();
				t.Sacar();
			}
		}

		/// <summary>GoGoal (vslot 0x400 = FUN_0042d174, variable 2) / GoBack (vslot 0x3fc = FUN_0042d142, variable 4): destino (+0x5e) = la
		/// variable, el trabajo pasa a GoDest y se borra la variable.</summary>
		public static void IrA(Movil m, Trabajos t, int variable)
		{
			m.Destino = Intercambiar(t.Leer(variable));
			t.Reemplazar(Trabajos.GoDest);
			t.Borrar(variable);
		}

		/// <summary>FUN_00471b00 / FUN_00471ae9: intercambia los dos bytes de una celda (la forma en que se guarda en las variables).</summary>
		public static int Intercambiar(int v) => (v & 0xff) << 8 | (v >> 8) & 0xff;
	}
}
