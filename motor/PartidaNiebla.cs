namespace OpenArsenal.Motor
{
	public partial class Partida
	{
		/// <summary>vslot 0x190 de las unidades (FUN_0041b03f) en su celda: con <paramref name="soloExplorar"/> en falso, <see cref="VerUnidad"/>
		/// con su visión (tabla de unidades +0x15); en verdadero, si su dueño es aliado del jugador local, <see cref="Explorar"/> con esa visión.</summary>
		public void Ver(int x, int y, int tipo, int dueno, bool soloExplorar)
		{
			var r = Datos.Unidades.Vision[tipo];
			if (!soloExplorar)
				VerUnidad(x, y, r, dueno);
			else if (dueno < 8 && JugadorLocalEfectivo is >= 0 and < 8 && (diplomacia[dueno * 8 + JugadorLocalEfectivo] & 1) != 0)
				Explorar(x, y, r);
		}

		/// <summary>FUN_0041af28(x, y, r, dueño) (vslot 0x190(0) de las unidades = FUN_0041b03f): en el anillo r de Datos.Niebla (tabla
		/// 0x4bb7cc / 0x4bb7fc), si el dueño es aliado del jugador local (FUN_004119d2: bit 0 de la matriz) cada celda sin explorar
		/// (rejilla &amp; 0xf000) queda explorada (&amp; 0xfff); y cada celda de territorio (DAT_004ca1c8 &amp; 0xff) de otro dueño &lt; 8 le da al
		/// dueño contacto con él (registro +0x40 + ese dueño = 1). Si exploró alguna, el borde del anillo r + 1 (FUN_00431447).</summary>
		public void VerUnidad(int x, int y, int r, int dueno)
		{
			if (r >= Datos.Niebla.Desde.Length || Datos.Niebla.Desde[r] > Datos.Niebla.Hasta[r])
				return;
			var local = JugadorLocalEfectivo;
			var aliado = dueno < 8 && local is >= 0 and < 8 && (diplomacia[dueno * 8 + local] & 1) != 0;
			var exploro = false;
			for (int i = Datos.Niebla.Desde[r]; i <= Datos.Niebla.Hasta[r]; i++)
			{
				int cx = (short)(x + Datos.Niebla.Pares[i].X), cy = (short)(y + Datos.Niebla.Pares[i].Y);
				if (aliado && (Mundo.Celda(cx, cy) & 0xf000) != 0)
				{
					Mundo.PonerCelda(cx, cy, Mundo.Celda(cx, cy) & 0xfff);
					exploro = true;
				}

				var t = Territorio.Capa(cx, cy) & 0xff;
				if (t != dueno && t < 8 && dueno < 8)
					Contacto[dueno * 8 + t] = 1;
			}

			if (exploro)
				BordeNiebla(x, y, r + 1);
		}

		/// <summary>FUN_00431447(x, y, r): en el anillo r cada celda sin explorar toma los bits de borde: 0xffff, y con el vecino N explorado
		/// = 0xefff, O &amp;= 0xdfff, S &amp;= 0xbfff, E &amp;= 0x7fff (rejilla &amp;= eso).</summary>
		void BordeNiebla(int x, int y, int r)
		{
			if (r >= Datos.Niebla.Desde.Length || Datos.Niebla.Desde[r] > Datos.Niebla.Hasta[r])
				return;
			for (int i = Datos.Niebla.Desde[r]; i <= Datos.Niebla.Hasta[r]; i++)
			{
				int cx = x + Datos.Niebla.Pares[i].X, cy = y + Datos.Niebla.Pares[i].Y;
				if ((Mundo.Celda(cx, cy) & 0xf000) == 0)
					continue;
				var m = 0xffff;
				if ((Mundo.Celda(cx, cy - 1) & 0xf000) == 0) m = 0xefff;
				if ((Mundo.Celda(cx - 1, cy) & 0xf000) == 0) m &= 0xdfff;
				if ((Mundo.Celda(cx, cy + 1) & 0xf000) == 0) m &= 0xbfff;
				if ((Mundo.Celda(cx + 1, cy) & 0xf000) == 0) m &= 0x7fff;
				Mundo.PonerCelda(cx, cy, Mundo.Celda(cx, cy) & m);
			}
		}
	}
}
