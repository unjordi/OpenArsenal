using System.Collections.Generic;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// FASE 2 DE LA IA DEL CAMPAMENTO (FUN_0042602f): obras y retomar el HQ.
	public sealed partial class Partida
	{
		/// <summary>FASE 2 de la IA del campamento <paramref name="dueno"/> = FUN_0042602f (la corre el despachador FUN_00426757). Avisos al
		/// dueño: con el registro +0x4c &amp; 1, 0xfa (vida 0x3c); con &amp; 0x40 y finanzas &lt; 10000, 0xf7 (vida 0x1e, retardo 5). Solo CPU
		/// (0xe8): de la lista de tierra, los bulldozers del dueño (0xa8 = 0) libres (0x1a0 = FUN_004107e4). Mientras queden y las finanzas
		/// sean ≥ 1000: toma el grupo de los que tienen el mismo campamento original (+0x1d) que el primero; si el primer HQ de la lista de
		/// edificios con ese campamento original (FUN_00425fdd) está en guerra con el dueño (FUN_00411a22) y sin fuerza enemiga a 8 de su
		/// entrada (0x13c), el del grupo con menor costo de ruta hasta ella (FUN_0045c488, locomoción 0, tope 0x32 que baja al hallado) lo
		/// toma (0x1ac + FUN_0042e42b). Con los que quedan: las candidatas del plan de ese campamento (FUN_00425ef7, presupuesto 2000 si las
		/// finanzas &lt; 10000, 5000 si &lt; 20000, si no las finanzas) sin fuerza enemiga a 8; a cada una, en orden, el de menor costo de
		/// ruta (tope 0x32) aborta (0x1ac) y la construye (0x498), y la candidata sale; luego, a cada candidata que quede, el primero con
		/// cruce por mar (FUN_0042d4f1, que deja las variables 5 y 6) aborta, la construye, recupera sus variables 5 y 6 y empuja SetFerry1
		/// (0x2f, sube por la 5) o SetFerry2 (0x30). Un bulldozer del archivo que no corre usa su cuerpo; sin cuerpo: FronteraDespacho.</summary>
		public void FaseObras(int dueno)
		{
			if (dueno is < 0 or >= 8)
				return;
			if ((Registro504[dueno] & 1) != 0)
				Avisar(0xfa, dueno, 0x3c, 0xffff, 0);
			if ((Registro504[dueno] & 0x40) != 0 && (uint)Finanzas[dueno] < 10000)
				Avisar(0xf7, dueno, 0x1e, 0xffff, 5);
			if (!cpu[dueno])
				return;

			var libres = new List<object>();
			foreach (var o in Tierra.ToArray())
			{
				var q = o as Quieto;
				var tipo = UnidadDe(o)?.Tipo ?? q?.Tipo ?? -1;
				if (tipo != 0 || (UnidadDe(o)?.Dueno ?? q.Dueno) != dueno)
					continue;
				if (Agente(o) is not { } u)
				{
					FronteraDespacho++;
					continue;
				}

				if (BulldozerLibre(o, u))
					libres.Add(o);
			}

			if (libres.Count == 0 || (uint)Finanzas[dueno] < 1000)
				return;
			var finanzas = (uint)Finanzas[dueno];
			while (libres.Count != 0)
			{
				var campamento = Agente(libres[0]).DuenoOriginal & 0xff;
				var grupo = libres.FindAll(o => (Agente(o).DuenoOriginal & 0xff) == campamento);
				libres.RemoveAll(o => (Agente(o).DuenoOriginal & 0xff) == campamento);

				var hq = Edificios.Find(e => e.Tipo == 10 && (e.DuenoOriginal & 0xff) == campamento);   // FUN_00425fdd
				if (hq != null && EnGuerra(dueno, hq.Dueno) && FuerzaEnemiga(dueno, hq.Entrada(Mundo), 8) == 0
					&& MasCercano(grupo, hq.Entrada(Mundo)) is { } toma)
				{
					Ordenar(toma, u => u.TomarHQ(hq));
					grupo.Remove(toma);
				}

				if (grupo.Count != 0)
				{
					var presupuesto = finanzas < 10000 ? 2000 : finanzas < 20000 ? 5000 : (int)finanzas;
					var plan = PlanCandidatas(dueno, campamento, presupuesto);
					plan.RemoveAll(e => FuerzaEnemiga(dueno, e.X | e.Y << 8, 8) != 0);
					if (plan.Count != 0)
						RepartirObras(grupo, plan);
				}

				finanzas = (uint)Finanzas[dueno];
				if (finanzas < 1000)
					return;
			}
		}

		// a cada candidata, en orden, el bulldozer con menor costo de ruta (la candidata sale); luego, a cada una de las que quedan, el primero
		// con cruce por mar
		void RepartirObras(List<object> grupo, List<(int Tipo, int X, int Y)> plan)
		{
			var i = 0;
			while (i < plan.Count && grupo.Count != 0)
			{
				var (tipo, x, y) = plan[i];
				if (MasCercano(grupo, x | y << 8) is { } b)
				{
					Ordenar(b, u =>
					{
						u.Abortar();
						u.OrdenObra(tipo, x, y);
					});
					grupo.Remove(b);
					plan.RemoveAt(i);
				}
				else
					i++;
			}

			foreach (var (tipo, x, y) in plan)
			{
				if (grupo.Count == 0)
					break;
				foreach (var b in grupo)
				{
					var u = Agente(b);
					if (MejorCruce(0, u.DuenoOriginal, CeldaDe(b), x | y << 8) is not { } c)
						continue;
					Ordenar(b, v =>
					{
						v.Abortar();
						v.OrdenObra(tipo, x, y);
						v.Trabajos.Fijar(5, GroundObj.Intercambiar(c.A));
						v.Trabajos.Fijar(6, GroundObj.Intercambiar(c.B));
						v.Trabajos.Empujar(c.Sentido ? 0x2f : 0x30);
					});
					grupo.Remove(b);
					break;
				}
			}
		}

		// FUN_0045c488(0, celda, destino, tope): el primero con el menor costo de ruta, tope 0x32 que baja al hallado
		object MasCercano(List<object> grupo, int destino)
		{
			object mejor = null;
			var tope = 0x32;
			foreach (var b in grupo)
				if (Mundo.CostoRuta(0, CeldaDe(b), destino, tope, out var costo))
				{
					tope = costo;
					mejor = b;
				}

			return mejor;
		}

		// la orden sobre el bulldozer: el que corre directo; el del archivo, su cuerpo con las banderas del Quieto y lo que su obra necesita
		void Ordenar(object o, System.Action<Unidad> orden)
		{
			var u = Agente(o);
			if (o is Quieto)
			{
				u.CobrarFinanzas = k => ((IPartidaFabrica)this).Cobrar(u.Dueno, Logica.Economia.Recurso.Finanzas, k);
				u.AbonarFinanzas = k => Abonar(u.Dueno, Logica.Economia.Recurso.Finanzas, k);
				u.EfectosObra = EfectosGlobales;
				u.AvisoObra = AvisarCerca;
			}

			Entrar(o, u);
			orden(u);
			Salir(o, u);
		}

		// 0x1a0 del bulldozer = FUN_004107e4: con grupo (enlace 0x12) con +0x33 &amp; 2 y en la zona de su punto 5 (+0x82, FUN_00431fce), no;
		// si no, FUN_00455926: +0x30 sin 0x804004 y sin trabajo (0x1b4) o con +0x31 &amp; 0x10
		bool BulldozerLibre(object o, Unidad u)
		{
			var c = CeldaDe(o);
			if (u.Trabajos.Enlace<object>(0x12) is Unidades.Edificio g && (g.Banderas33 & 2) != 0
				&& Mundo.Zonas.Misma(c & 0xff, c >> 8, g.Puntos[5] & 0xff, g.Puntos[5] >> 8))
				return false;
			var b = BanderasDe30(o);
			return (b & 0x804004) == 0 && (u.Trabajos.Actual == 0 || (b & 0x1000) != 0);
		}
	}
}
