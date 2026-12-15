using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>Ejército inicial de los campamentos de la CPU al empezar una partida con rangos (FUN_0044f772 con DAT_004c835a &amp; 0x80 →
		/// FUN_0044f203; el del humano lo despliega FUN_0044f117 desde su perfil, <see cref="DesplegarVeteranos"/>). Para cada campamento presente y de la CPU, su ejército del
		/// rango del jefe (FUN_004653ba: tabla 0x4c3b4c, Datos.EjercitoRango) se reparte por la espiral 0x4c9978 (posiciones 0–0x3c0) alrededor
		/// de la celda de su HQ (0x4c83d4 + dueño·0x20): cada celda con tile de tierra (0x4c8d58) y sin ocupante (FUN_00455e57: ni objeto ni
		/// reserva) recibe la siguiente unidad (Logica.Unidades.EjercitoInicial.Repartir): alta 0x268 con el dueño en los dos campos y rumbo
		/// 0xc, nombre nuevo de la base de su nación (FUN_0044331a), nivel ofensivo si es armada (0x8c) y defensivo, el XP de esos niveles
		/// (0x37c = FUN_00419ada, Experiencia.FijarNiveles), id (0xc8) y entra segunda a la lista de tierra.</summary>
		public void DesplegarEjercito()
		{
			for (var d = 0; d < 8; d++)
			{
				if (!presente[d] || !cpu[d])
					continue;
				var r = rangoJefe[d];
				var tipos = Datos.EjercitoRango.Tipos[r];
				int hx = ciudadPos[d] & 0xff, hy = ciudadPos[d] >> 8 & 0xff;
				var lugares = Logica.Unidades.EjercitoInicial.Repartir(System.Array.ConvertAll(tipos, t => (int)t),
					k => CeldaDeEspiral(hx, hy, k), (x, y) => Mundo.Pasable(1, x, y), (x, y) => Ocupacion.Libre(x | y << 8));
				foreach (var (tipo, x, y) in lugares)
					CrearDesplegada(tipo, d, x, y, Datos.EjercitoRango.NivelDef[r], Unidad.Armada(tipo) ? Datos.EjercitoRango.NivelOf[r] : 0,
						() => Nombres != null ? Nombres.Sacar(baseNombres[d], Azar) : 0);
			}
		}

		/// <summary>Celda k de la espiral 0x4c9978 alrededor de (hx, hy) como la calcula el exe (FUN_0043111c / FUN_00431140): una sola envoltura por eje
		/// (&lt; 0 suma el tamaño, ≥ tamaño lo resta) y el byte bajo. Con un HQ ausente (0xFFFF → 255, 255) deja celdas ≥ tamaño sin envolver, que los lectores
		/// de tile y ocupación (FUN_00430c86, FUN_00455e57) envuelven otra vez.</summary>
		static int UnaEnvoltura(int v, int tam) => (v < 0 ? v + tam : v >= tam ? v - tam : v) & 0xff;

		(int X, int Y) CeldaDeEspiral(int hx, int hy, int k) =>
			(UnaEnvoltura(hx + Logica.Terreno.Espiral.Celdas[k].X, Mundo.Ancho), UnaEnvoltura(hy + Logica.Terreno.Espiral.Celdas[k].Y, Mundo.Alto));

		/// <summary>Alta de una unidad del ejército inicial o de los veteranos: 0x268 con el dueño en los dos campos y rumbo 0xc, niveles
		/// ofensivo (+0x1e) y defensivo (+0x51) con su XP (0x37c = FUN_00419ada), id (0xc8) y segunda en la lista de tierra.</summary>
		void CrearDesplegada(int tipo, int d, int x, int y, int nivelDef, int nivelOf, System.Func<int> nombre)
		{
			var celda = x | y << 8;
			Ver(x, y, tipo, d, true);   // la 0x190(1) al final del 0x268 (FUN_0042c37a): explora si su dueño es aliado del local
			var m = new Movil(Mundo, Ocupacion, tipo, x, y, 0xc, Datos.Unidades.CostoCombustible[tipo], Ocupacion.Libre(celda)) { Dueno = d };
			m.EnGuerra = otro => EnGuerra(m.Dueno, otro.Dueno);
			var camion = tipo == 1 ? NuevoCamion(m) : null;   // el Truck corre como camión (su despacho FUN_00473011)
			var u = camion?.Cuerpo ?? new Unidad(tipo, m);
			(u.Dueno, u.DuenoOriginal, u.Vida, u.Sprite) = (d, d, Datos.Unidades.VidaMax[tipo], Datos.Unidades.Sprite[tipo]);
			u.FijarTorreta(0xc);
			if (camion == null)
				Cablear(u);
			u.Nombre = nombre();
			u.Xp.FijarNiveles(nivelDef, nivelOf);
			m.IdObjeto = u.Id = SiguienteId++;
			if (camion != null)
				camion.Id = u.Id;
			Unidades.Add(u);
			Tierra.Insert(System.Math.Min(1, Tierra.Count), EnLista(u));
			Objetos[u.Id] = m;
		}

		/// <summary>Los veteranos del jugador local que FUN_0044f117 mandó con el comando 0x19 (FUN_0044d69d) y que la sesión local recibe al
		/// empezar el ciclo siguiente: [tipo, dueño, nivel ofensivo, nivel defensivo, nombre, celda].</summary>
		public readonly System.Collections.Generic.List<int[]> VeteranosPendientes = new();

		/// <summary>FUN_0044f117 (con rangos, en la partida local DAT_004d3428 &amp; 0x10, con la lista de veteranos del perfil DAT_004d40cc): por
		/// la espiral 0x4c9978 (posiciones 0–0x3c0) alrededor de la celda del HQ del local (0x4c83d4 + local·0x20), cada celda con tile de
		/// tierra (0x4c8d58) y sin ocupante (FUN_00455e57) manda el siguiente veterano (tipo +0, nivel ofensivo +1, defensivo +2, nombre +4) y
		/// la espiral sigue de la celda siguiente; termina al acabarse la lista.</summary>
		public void DesplegarVeteranos(System.Collections.Generic.IReadOnlyList<(byte Tipo, byte NivelOf, byte NivelDef, ushort Nombre)> veteranos)
		{
			if (veteranos == null || veteranos.Count == 0)
				return;
			var l = Local;
			int hx = ciudadPos[l] & 0xff, hy = ciudadPos[l] >> 8 & 0xff, k = 0;
			for (var i = 0; i < 0x3c1 && k < veteranos.Count; i++)
			{
				var (x, y) = CeldaDeEspiral(hx, hy, i);
				if (!Mundo.Pasable(1, x, y) || !Ocupacion.Libre(x | y << 8))
					continue;
				var v = veteranos[k++];
				VeteranosPendientes.Add(new int[] { v.Tipo, l, v.NivelOf, v.NivelDef, v.Nombre, x | y << 8 });
			}
		}

		/// <summary>FUN_0044d6e9 (receptor del comando 0x19) sobre cada veterano pendiente, en orden: con tile de tierra y la celda libre, la
		/// unidad (FUN_00417936) con su dueño, celda y rumbo 0xc, los niveles, su XP y su nombre: el suyo si está en la lista de la base de
		/// nombres del dueño (registro +5) y se quita de la bolsa (FUN_00443356); si es 0 o queda fuera, uno nuevo (FUN_0044331a).</summary>
		public void RecibirVeteranos()
		{
			if (VeteranosPendientes.Count == 0)
				return;
			var l = VeteranosPendientes.ToArray();
			VeteranosPendientes.Clear();
			foreach (var v in l)
			{
				int x = v[5] & 0xff, y = v[5] >> 8 & 0xff, d = v[1];
				if (!Mundo.Pasable(1, x, y) || !Ocupacion.Libre(v[5]))
					continue;
				CrearDesplegada(v[0], d, x, y, v[3], v[2], () =>
				{
					var nombre = v[4];
					if (Nombres == null)
						return nombre;
					var b = baseNombres[d];
					if (nombre == 0 || nombre >= Nombres.Total(b))
						return Nombres.Sacar(b, Azar);
					Nombres.Reservar(b, nombre);
					return nombre;
				});
			}
		}
	}
}
