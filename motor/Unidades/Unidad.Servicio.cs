using System;
using System.Collections.Generic;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Servicio: ir al edificio que atiende (reparación, combustible), entrar y recibir.
	public sealed partial class Unidad
	{
		/// <summary>vslot 0xac: el tipo de edificio que la atiende (FUN_0047bafd = 1, la fábrica; FUN_00419d20 = 3, el astillero; Datos.Vslots.UnidadAtiende,
		/// medida por tipo en el exe: 255 = ninguno).</summary>
		static int EdificioDeServicio(int tipo) => Datos.Vslots.UnidadAtiende[tipo];

		/// <summary>Lo que el servicio pide a la partida: el edificio más cercano del tipo (FUN_0040e645), la ruta (FUN_0045c3f7: misma zona y
		/// costo de ruta &lt; 255), dejar el grupo (0x25c), ir al punto de reunión (0x3e4) y entrar al edificio (FUN_0042da50 con +0x4e = 0).</summary>
		public System.Func<int, int, int, int, int, Edificio> BuscarEdificio = (_, _, _, _, _) => null;
		public System.Func<int, int, bool> RutaHasta = (_, _) => false;
		public System.Action DejarGrupo = () => { };
		public System.Action IrAReunion = () => { };
		public System.Action<Edificio> EntrarAlEdificio = _ => { };

		// 0x454 = FUN_0042e787: sin reparación ni mejora pendiente, falso. Edificio = el del enlace 4 si es del tipo que la atiende y hay ruta a
		// su punto de salida (0xc4); si no, el más cercano (FUN_0040e645 desde +0x5c, tope 0xff). Aborta (0x1ac) y va a él (FUN_0042e6e2) o,
		// sin edificio, 0x490 (sin portar: frontera); verdadero.
		internal bool IrAServicio()
		{
			if (!NecesitaReparar() && !PuedeMejorar())
				return false;
			var mundo = Movil.Mundo;
			var tipo = EdificioDeServicio(Tipo);
			Edificio b = null;
			if (Trabajos.Enlace<object>(4) is Edificio e4 && RutaHasta(Movil.Celda, e4.PuntoSalida(mundo)) && e4.Tipo == tipo)
				b = e4;
			b ??= BuscarEdificio(Tipo, tipo, Movil.Siguiente, 0xff, Dueno);
			Abortar();
			if (b == null)
				VolverABase();
			else
				IrAReparar(b);
			return true;
		}

		// FUN_0042e6e2: deja el grupo (0x25c), +0x30 |= 2, destino (+0x5e) = el punto de salida del edificio (0xc4), enlace 4 = el edificio y
		// apila AlignRep (0x44), GoRepair (0x41), IniRepai (0x40) y GoDest (1)
		void IrAReparar(Edificio b)
		{
			DejarGrupo();
			Movil.Banderas |= (Movil.Estado)2;
			Movil.Destino = b.PuntoSalida(Movil.Mundo);
			Trabajos.Enlazar(4, b);
			foreach (var t in TrabajosCombate.TrabajosReparar)
				Trabajos.Empujar(t);
		}

		static void SubirContador(Edificio b)   // vslot 0x100 = FUN_00454822
		{
			var w = new EstadoObjeto { Actual = b.Palabra20, Anterior = b.Palabra22 };
			w.Subir();
			(b.Palabra20, b.Palabra22) = (w.Actual, w.Anterior);
		}

		static void PalabrasDe(Edificio b, bool poner, ushort bit)   // 0xf8 poner / 0xfc quitar
		{
			var w = new EstadoObjeto { Actual = b.Palabra20, Anterior = b.Palabra22 };
			if (poner)
				w.Poner(bit);
			else
				w.Quitar(bit);
			(b.Palabra20, b.Palabra22) = (w.Actual, w.Anterior);
		}

		// IniRepai (trabajo 0x40, FUN_0042e63e): +0x33 |= 2; con la vida bajo la máxima (0x16c(1)) o la mejora pendiente y el edificio del
		// enlace 4: el edificio +0x33 |= 4 y, si tiene libre el servicio (+0x30 &amp; 0x8000000), lo ocupa (lo quita), sube su contador,
		// +0x33 &amp;= ~2, destino = su punto de salida y saca el trabajo. Si no: aborta y va al punto de reunión (0x3e4).
		void IniRepai()
		{
			Movil.Banderas |= Movil.Estado.Ocioso;
			if ((Vida < VidaMax || PuedeMejorar()) && Trabajos.Enlace<object>(4) is Edificio b)
			{
				b.Banderas33 |= 4;
				if ((b.Banderas & 0x8000000) == 0)
					return;
				b.Banderas &= ~0x8000000u;
				SubirContador(b);
				Movil.Banderas &= ~Movil.Estado.Ocioso;
				Movil.Destino = b.PuntoSalida(Movil.Mundo);
				Trabajos.Sacar();
				return;
			}

			Abortar();
			IrAReunion();
		}

		// GoRepair (trabajo 0x41, FUN_0042e563): sin el edificio del enlace 4, aborta; con él, sube su contador y sigue la ruta; al llegar, saca
		// el trabajo y apunta a su celda interior (0xc0)
		void GoRepair()
		{
			if (Trabajos.Enlace<object>(4) is not Edificio b)
			{
				Abortar();
				return;
			}

			SubirContador(b);
			if (Movil.Seguir() != Movil.Seguimiento.Llego)
				return;
			Trabajos.Sacar();
			Movil.ApuntarA(b.Salida(Movil.Mundo));
		}

		// AlignRep (trabajo 0x44, FUN_0042e4ca): sin el edificio, aborta; con él, sube su contador y, ya alineada (sin +0x32 &amp; 2), pasa a la
		// celda interior, aborta, +0x30 |= 0x402 (entrando) y enlace 7 = el edificio (FUN_00473824: SalirDeLaSeleccion)
		void AlignRep()
		{
			if (Trabajos.Enlace<object>(4) is not Edificio b)
			{
				Abortar();
				return;
			}

			SubirContador(b);
			if ((Movil.Banderas & Movil.Estado.Girando) != 0)
				return;
			Movil.PasarALaMeta();
			Abortar();
			SalirDeLaSeleccion(this);
			Movil.Banderas |= (Movil.Estado)0x402;
			Trabajos.Enlazar(7, b);
		}

		// FUN_0042da50 (tick con +0x30 &amp; 0x400): sin el edificio del enlace 7, frontera (0x244: muere); con él sube su contador; con +0x4e
		// en 0, quita la bandera 0x20 de sus palabras y entra (Fabrica.Entrar; el Transport 0x12 y entrar a una unidad, sin portar); si no,
		// avanza un paso y le pone la 0x20
		void EntrarTick()
		{
			if (Trabajos.Enlace<object>(7) is { } e7 && TransporteDe(e7) is { } t)   // el enlace del archivo apunta al Movil del transporte
			{
				EntrarTickTransporte(t);   // abordaje del ferry (Ferry.cs)
				return;
			}

			if (Trabajos.Enlace<object>(7) is not Edificio b)
			{
				AFrontera(0x244);
				return;
			}

			SubirContador(b);
			if (Movil.EsperaGiro == 0)
			{
				PalabrasDe(b, false, 0x20);
				if (Tipo == 0x12)
					AFrontera(0x248);
				else
					EntrarAlEdificio(b);
				return;
			}

			Movil.PasoDeEntrada();
			PalabrasDe(b, true, 0x20);
		}

		/// <summary>Lo del jeep que da la partida: el combustible del campamento del dueño (0x118(2) → 0x114), la refinería (FUN_0042e126: la
		/// del enlace 9 en su zona o la propia más cercana a &lt; 50 de ruta, que pasa al enlace 9), ir a ella (FUN_0042dfd7), lo que hay en el
		/// índice i de la espiral alrededor de su celda (rejilla de ocupación, sin reservas), ¿enemigo? (0xe0), el avistamiento del campamento
		/// (FUN_00422fa2) y el azar del exe (FUN_00471b0f).</summary>
		public System.Func<int> CombustibleDelCampamento = () => 0;
		public System.Func<Unidad, Edificio> BuscarRefineria = _ => null;
		public System.Action<Unidad, Edificio> IrARefineria = (_, _) => { };

		/// <summary>El trabajo 0x28 (vslot 0x444 = FUN_0042e069): repostar en la refinería del enlace 9; lo da la partida.</summary>
		public System.Action<Unidad> RepostarEnRefineria = _ => { };
		public System.Func<Unidad, int, object> EnEspiral = (_, _) => null;
		public System.Func<object, bool> Enemigo = _ => false;
		public System.Action<object> Avistar = _ => { };
		public Logica.IAzar Azar;

		/// <summary>vslot 0x2d0 = FUN_0041943c (igual en todas las unidades): quita +0x30 &amp; 0x4000 (sin combustible) y suma
		/// <paramref name="cantidad"/> al combustible +0x52 si queda por debajo de la capacidad (+8 de la tabla); si no, lo deja en ella.</summary>
		internal void Repostar(ushort cantidad)
		{
			Movil.Banderas &= ~Movil.Estado.SinCombustible;
			var cap = Datos.Unidades.CostoCombustible[Tipo];
			Movil.Combustible = (uint)(ushort)Movil.Combustible + cantidad < cap ? (ushort)(Movil.Combustible + cantidad) : cap;
		}

		// vslot 0x9c = FUN_00419369: combustible +0x52 &lt; la mitad de la capacidad (+8 de la tabla)
		bool PocoCombustible() => CamionCisterna.Necesita(Movil.Combustible, Datos.Unidades.CostoCombustible[Tipo]);
	}
}
