namespace OpenArsenal.Motor.Unidades
{
	// TANQUERO (19): su carga va en +0x70 (u16; aquí en Torreta, como el contador del submarino).
	public sealed partial class Unidad
	{
		/// <summary>Trabajos de GroundObj (FUN_0042f855) del reabastecimiento: 0x27 FuelAtak (0x43c = FUN_0042dfaf) sobre el enlace 3 y 0x4a
		/// AutoFuel (0x440 = FUN_0042df93) sobre sí misma.</summary>
		public const int TrabajoReabastecer = 0x27, TrabajoAutoabastecer = 0x4a;

		/// <summary>Índice máximo de la espiral del ocio del tanquero (u16 de DAT_004c9890 = 168: anillos 0–6).</summary>
		public const int EspiralTanquero = 168;

		/// <summary>Lo que el tanquero pide a la partida: cargar en la plataforma (0x2a = FUN_00466276), descargar en la refinería (0x2c =
		/// FUN_00466302), el paso de reabastecer (0x438 = FUN_0042de42) y si un objeto acepta que lo reabastezca (0xa0 = FUN_00454b1d, sin
		/// repartir él mismo 0x54, en su zona), con la palabra 0x200 puesta al aceptarlo (0x2c8).</summary>
		public System.Action<Unidad> CargarTanquero = _ => { }, DescargarTanquero = _ => { };
		public System.Func<Unidad, object, bool> PasoReabastecer = (_, _) => false;
		public System.Func<Unidad, object, bool> AceptaReabastecer = (_, _) => false;
		/// <summary>vslot 0xf8 del objeto (pone la palabra); falso si el objeto no la lleva en el Motor (frontera).</summary>
		public System.Func<object, ushort, bool> PonerPalabra = (_, _) => false;

		// 0x1a8 del tanquero = FUN_00466471: 0x29 trabajar (FUN_004663f8), 0x2a cargar (FUN_00466276), 0x2c descargar (FUN_00466302); lo
		// demás, el despacho de GroundObj (FUN_0042f855)
		void DespachoTanquero()
		{
			switch (Trabajos.Actual)
			{
				case Trabajos.Work: TrabajarTanquero(); return;
				case Trabajos.Exploit: CargarTanquero(this); return;
				case Trabajos.Supply: DescargarTanquero(this); return;
				case Trabajos.NoJob: Ocio(); return;   // 0x398
			}

			if (!DespacharTrabajo(Trabajos.Actual))
				AFrontera(0x1a8);
		}

		// FUN_004663f8: si no va a servicio (0x454), con la plataforma (enlace 8) y la refinería (enlace 10) arma el viaje con sus puntos de
		// agua (0xb8); sin alguna, TskAbort
		void TrabajarTanquero()
		{
			if (IrAServicio())
				return;
			if (Trabajos.Enlace<object>(8) is Edificio plataforma && Trabajos.Enlace<object>(10) is Edificio refineria)
				ArmarViajeTanquero(refineria.PuntoAgua(Movil.Mundo), plataforma.PuntoAgua(Movil.Mundo));
			else
				Abortar();
		}

		// FUN_0042e1fe(refinería, plataforma): sobre el trabajo actual empuja descargar (0x2c), var 4 = la refinería y GoBack; sin +0x30 &
		// 0x20, también cargar (0x2a), var 2 = la plataforma y GoGoal (las celdas, con los bytes intercambiados FUN_00471b00)
		void ArmarViajeTanquero(int refineria, int plataforma)
		{
			Trabajos.Empujar(Trabajos.Supply);
			Trabajos.Fijar(4, GroundObj.Intercambiar(refineria));
			Trabajos.Empujar(Trabajos.GoBack);
			if (((int)Movil.Banderas & 0x20) != 0)
				return;
			Trabajos.Empujar(Trabajos.Exploit);
			Trabajos.Fijar(2, GroundObj.Intercambiar(plataforma));
			Trabajos.Empujar(Trabajos.GoGoal);
		}

		// 0x498 del tanquero = FUN_0047308d: con el combustible del campamento (0x118(2)) bajo 5000, +0x4f = 0 y nada. Si no: le falta
		// combustible (0x9c) → +0x4f = 0 y AutoFuel. Con +0x4f en 0 recorre la espiral (índices 0…168) por la rejilla de ocupación: el primer
		// objeto que acepta ser reabastecido → +0x4f = 0, TskAbort (devuelve siempre verdadero) y la orden 0x2c8; sin hallarlo, +0x4f = 50.
		// Con +0x4f, la baja 1.
		bool OcioDelTanquero()
		{
			if ((uint)CombustibleDelCampamento() < 5000)
			{
				CuentaBarrido = 0;
				return false;
			}

			if (PocoCombustible())
			{
				CuentaBarrido = 0;
				Trabajos.Empujar(TrabajoAutoabastecer);
				return true;
			}

			if ((byte)CuentaBarrido != 0)
			{
				CuentaBarrido = (byte)(CuentaBarrido - 1);
				return false;
			}

			for (var i = 0; i <= EspiralTanquero; i++)
			{
				var o = EnEspiral(this, i);
				if (o == null || !AceptaReabastecer(this, o))
					continue;
				CuentaBarrido = 0;
				Abortar();
				OrdenReabastecer(o);
				return true;
			}

			CuentaBarrido = 0x32;
			return false;
		}

		// 0x2c8 = FUN_004193d3: el objeto recibe la palabra 0x200 (0xf8), enlace 3 = él y empuja FuelAtak (0x27)
		void OrdenReabastecer(object o)
		{
			if (!PonerPalabra(o, 0x200))
			{
				AFrontera(0x2c8);
				return;
			}

			Trabajos.Enlazar(3, o);
			Trabajos.Empujar(TrabajoReabastecer);
		}

		// 0x460 = FUN_0042d054(objeto): si su celda (0xbc) no es la meta (+0x5e): con la var 0x1d en 0 (o sin ella) la pone en 50, para
		// (0x39c) y la meta pasa a esa celda; la var 0x1d baja 1. Luego sigue la ruta (0x3dc = FUN_0042cf64): ¿distinto de 0?
		internal bool Acercarse(object o)
		{
			var c = CentroDe(o);
			if (Movil.Destino != c)
			{
				var n = Trabajos.Leer(0x1d);
				if ((short)n == 0)
				{
					n = 0x32;
					Movil.Detener();
					Movil.Destino = c;
				}

				Trabajos.Fijar(0x1d, n - 1);
			}

			return Movil.Seguir() != Movil.Seguimiento.Fallo;
		}
	}
}
