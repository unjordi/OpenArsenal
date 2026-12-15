using System;
using OpenArsenal.Logica.Economia;

namespace OpenArsenal.Motor.Unidades
{
	// CAMIÓN DE MINERAL (TruckObj, vtable 0x4a5dc4): su movimiento (Movil), su máquina de trabajos y la descarga. Por tick, como el bucle de
	// objetos del exe: pasar el recuento de sus palabras (vslot 0xf0), el tick del camión (vslot 0x380) y, si +0x30 & 0x684 es 0, el despacho del trabajo actual (vslot 0x1a8).
	public sealed class Camion : ITrabajosCamion
	{
		public const int RolMina = 8, RolFundicion = 10, Metal = 1, Carga = 1000;

		public readonly Movil Movil;
		public readonly Trabajos Trabajos = new();
		int baseSprite = 0x498;
		/// <summary>+0x14: el sprite base; es también el del cuerpo (Cuerpo.Sprite), que lo ven las listas de unidades.</summary>
		public int BaseSprite { get => baseSprite; set { baseSprite = value; if (Cuerpo != null) Cuerpo.Sprite = value; } }
		public uint Id;                                   // +0x2c

		/// <summary>vslot 0x124(recurso, cantidad): abono al campamento del dueño.</summary>
		public Action<int, int> Abonar;

		/// <summary>vslot 0x454 (ir a reparar) y vslot 0x448 (ir a repostar): devuelven si el camión se va a eso.</summary>
		public Func<bool> Servicio = () => false, Repostar = () => false;

		readonly Mundo mundo;

		public Camion(Mundo mundo, Ocupacion ocupacion, int x, int y, int rumbo = 0, int combustible = 0)
			: this(mundo, new Movil(mundo, ocupacion, 1, x, y, rumbo, combustible)) { }

		internal Camion(Mundo mundo, Movil movil)
		{
			this.mundo = mundo;
			Movil = movil;
			Cuerpo = new Unidad(1, movil, Trabajos) { Vida = Datos.Unidades.VidaMax[1], Sprite = baseSprite };
		}

		/// <summary>Lo que el camión tiene de unidad (vida, XP, dueño, golpe 0x178 = FUN_00419724 y muerte 0x244 = FUN_0042c17d): comparte su
		/// Movil y su pila de trabajos.</summary>
		public readonly Unidad Cuerpo;

		/// <summary>Camión leído de un escenario o partida: movimiento, base de sprite (+0x14), pila (de la cima al fondo en el archivo),
		/// variables y enlaces; <paramref name="porId"/> resuelve el id de objeto de cada enlace (sin resolver se guarda el id).</summary>
		public static Camion Restaurar(Mundo mundo, Ocupacion ocupacion, Archivos.Unidad u, Func<uint, object> porId)
		{
			var c = new Camion(mundo, Movil.Restaurar(mundo, ocupacion, u)) { BaseSprite = u.Sprite };
			(c.Cuerpo.Id, c.Cuerpo.Dueno, c.Cuerpo.DuenoOriginal, c.Cuerpo.Vida, c.Cuerpo.Sprite, c.Cuerpo.Nombre) =
				(u.Id, u.Dueno, u.DuenoOriginal, u.Vida, u.Sprite, u.Nombre);
			c.Cuerpo.Xp.Restaurar(u.NivelDef, u.XpDef, u.NivelOf, u.XpOf);
			c.Cuerpo.Recarga = u.U54;                       // +0x54 (la recarga del trabajo 0x28)
			for (var i = u.Trabajos.Count - 1; i >= 0; i--)
				c.Trabajos.Empujar(u.Trabajos[i]);
			foreach (var (clave, valor) in u.Variables)
				c.Trabajos.Fijar(clave, valor);
			foreach (var (rol, id) in u.Enlaces)
				c.Trabajos.Enlazar(rol, porId(id) ?? id);
			return c;
		}

		public Edificio Mina => Trabajos.Enlace<Edificio>(RolMina);
		public Edificio Fundicion => Trabajos.Enlace<Edificio>(RolFundicion);

		int B
		{
			get => (int)Movil.Banderas;
			set => Movil.Banderas = (Movil.Estado)value;
		}

		bool ITrabajosCamion.TieneMina => Mina != null;
		int ITrabajosCamion.Banderas30 { get => B; set => B = value; }
		int ITrabajosCamion.Campo14 { get => BaseSprite; set => BaseSprite = value; }
		int ITrabajosCamion.Campo4c { get => Movil.RumboDeseado; set => Movil.RumboDeseado = value; }
		void ITrabajosCamion.Reemplazar(int trabajo) => Trabajos.Reemplazar(trabajo);
		void ITrabajosCamion.Sacar() => Trabajos.Sacar();

		/// <summary>Liga el camión a su mina y su fundición y le pone Work (0x29) como trabajo.</summary>
		public void Explotar(Edificio mina, Edificio fundicion)
		{
			Trabajos.Enlazar(RolMina, mina);
			Trabajos.Enlazar(RolFundicion, fundicion);
			Trabajos.Reemplazar(Trabajos.Work);
		}

		public void Tick()
		{
			Movil.Palabras.PasarRecuento();               // vslot 0xf0
			Animar();
			if ((B & 0x684) == 0)
				Despachar();
		}

		// vslot 0x380 = FUN_00472e22: sin +0x30 & 8, el tick de tierra; con ella, la descarga: un cuadro (+0x4d) cada 3 ticks (+0x4e);
		// en el cuadro 3 abona 1000 de metal si sigue la fundición; tras el 7 quita la bandera, rumbo 10 y base de sprite 0x498.
		void Animar()
		{
			if ((B & 8) == 0)
			{
				Movil.Tick();
				return;
			}

			if (Movil.EsperaGiro != 0)
			{
				Movil.EsperaGiro--;
				return;
			}

			Movil.EsperaGiro = 2;
			if (Movil.Rumbo == 3 && Fundicion != null)
				Abonar?.Invoke(Metal, Carga);
			if (Movil.Rumbo == 7)
			{
				Movil.EsperaGiro = 0;
				B &= ~8;
				Movil.Rumbo = 10;
				BaseSprite = 0x498;
			}
			else
				Movil.Rumbo++;
		}

		// despacho del camión (FUN_00473011) y, para el resto, el de GroundObj (FUN_0042f855) en los trabajos que usa el ciclo
		void Despachar()
		{
			switch (Trabajos.Actual)
			{
				case Trabajos.Work: Trabajar(); break;
				case Trabajos.Exploit: TrabajosCamion.IrALaMina(this); break;   // 0x498 del Truck = FUN_00472ed7
				case Trabajos.Exploit2: TrabajosCamion.Paso49c(this); break;   // 0x49c = FUN_00472f09
				case Trabajos.Supply: TrabajosCamion.Paso4a0(this); break;   // 0x4a0 del Truck = FUN_00472f1b
				case Trabajos.Supply2:
					var espera = Movil.EsperaGiro;
					var rumbo = Movil.Rumbo;
					TrabajosCamion.LlegarAFundicion(this, Fundicion != null, ref espera, ref rumbo);   // 0x4a4 del Truck = FUN_00472f3c
					Movil.EsperaGiro = espera;
					Movil.Rumbo = rumbo;
					break;
				case Trabajos.GoDest: GroundObj.GoDest(Movil, Trabajos, Abortar); break;
				case 2: GroundObj.CloseDst(Movil, Trabajos); break;
				case Trabajos.GoGoal: GroundObj.IrA(Movil, Trabajos, 2); break;
				case Trabajos.GoBack: GroundObj.IrA(Movil, Trabajos, 4); break;
				case Trabajos.TskAbort: Abortar(); break;
				case Trabajos.NoJob: Ocio(); break;           // vslot 0x398 → 0x480
				default: Cuerpo.DespacharTrabajo(Trabajos.Actual); break;   // el resto de GroundObj (servicio, Wait, reunión…), por su cuerpo
			}
		}

		/// <summary>vslot 0x468 con el enlace 0x12 (FUN_0042f30e: seguir al grupo; lo da la partida).</summary>
		public Func<object, bool> Embarcar = _ => false;

		// ocio (vslot 0x480 = FUN_0042f72b): sin servicio pendiente ni embarque (0x470 → 0x46c), queda Ocioso (+0x33 |= 2)
		void Ocio()
		{
			if (Servicio() || EsperaEmbarque())
				return;
			B |= (int)Movil.Estado.Ocioso;
		}

		// vslot 0x46c = FUN_0042f661: quita 0x1000; cuenta la variable 8 (250 si no existe) hasta 0 y entonces, con enlace 0x12, prueba
		// embarcar (0x468) y copia su 0x1000
		bool EsperaEmbarque()
		{
			B &= ~0x1000;
			if (!Trabajos.TryLeer(8, out var cuenta))
				cuenta = 0xfa;
			if ((short)cuenta != 0)
			{
				Trabajos.Fijar(8, cuenta - 1);
				return false;
			}

			var enlace = Trabajos.Enlace<object>(0x12);
			if (enlace == null)
				return false;
			if (Embarcar(enlace))
				return true;
			if (enlace is Camion otro && ((int)otro.Movil.Banderas & 0x1000) != 0)
				B |= 0x1000;
			return false;
		}

		static int Intercambiar(int v) => GroundObj.Intercambiar(v);

		// Work (vslot 0x4a8 = FUN_00472f84): sin descarga en curso ni servicio pendiente, con mina y fundición arma la vuelta
		// (FUN_0042e1fe); sin alguna de las dos aborta.
		void Trabajar()
		{
			if ((B & 8) != 0 || Servicio() || Repostar())
				return;
			var mina = Mina;
			var fundicion = Fundicion;
			if (mina == null || fundicion == null)
			{
				Abortar();
				return;
			}

			var entradaMina = mina.Entrada(mundo);
			var entradaFundicion = fundicion.Entrada(mundo);
			Trabajos.Empujar(Trabajos.Supply);
			Trabajos.Fijar(4, Intercambiar(entradaFundicion));
			Trabajos.Empujar(Trabajos.GoBack);
			if ((B & 0x20) == 0)
			{
				Trabajos.Empujar(Trabajos.Exploit);
				Trabajos.Fijar(2, Intercambiar(entradaMina));
				Trabajos.Empujar(Trabajos.GoGoal);
			}
		}

		// TskAbort (vslot 0x1ac = FUN_0042f78d): detiene el movimiento (0x39c), quita las banderas 0x2, 0x1000 y 0x0e000000 y vacía
		// trabajos, variables y enlaces (FUN_00455d68)
		public void Abortar()
		{
			Movil.Detener();
			B &= unchecked((int)0xf1ffeffd);
			Trabajos.Reiniciar((B & 0x800) != 0);
		}
	}
}
