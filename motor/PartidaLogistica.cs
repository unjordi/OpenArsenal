using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// FASE 3 DE LA IA = FUN_00424853 (ronda 3 del despachador ~FUN_00426757): logística de fundiciones y refinerías.
	public sealed partial class Partida
	{
		/// <summary>FUN_00424853 para el campamento de <paramref name="dueno"/>. Con finanzas (0x118(0)) &lt; 5000 y el registro 0x4c8504 &amp; 0x80
		/// (0x130 = FUN_00454a44, sin apagarlo) avisa 0xf6 (vida 0x28); con &amp; 0x100, 0xf5 (vida 0x3c) (~FUN_00442f50, sin lugar). De la lista de
		/// edificios, los suyos: fundiciones (2), refinerías (5) y grupos (14) con enlace 4 de subtipo 5 o 6. Con fundiciones o refinerías: les
		/// busca fuente (FUN_00424510); si quedan, los camiones (1) y petroleros (19) suyos de la lista de tierra, sin los ocupados
		/// (FUN_004244a6), la demanda de los grupos (FUN_004245be), el reparto (FUN_004246af) y los avisos al jugador local (FUN_004247e1:
		/// 0x200 → 0xf8 vida 100; 0x1000 → 0x360 vida 0x3c).</summary>
		public void FaseLogistica(int dueno)
		{
			if (dueno is < 0 or >= 8)
				return;
			if ((uint)Finanzas[dueno] < 5000)
			{
				if ((Registro504[dueno] & 0x80) != 0)
					Avisar(0xf6, dueno, 0x28, 0xffff, 0);
				if ((Registro504[dueno] & 0x100) != 0)
					Avisar(0xf5, dueno, 0x3c, 0xffff, 0);
			}

			List<Unidades.Edificio> fundiciones = new(), refinerias = new(), grupos6 = new(), grupos5 = new();
			foreach (var e in Edificios.ToArray())
			{
				if (e.Dueno != dueno)
					continue;
				if (e.Tipo == 2)
					fundiciones.Add(e);
				else if (e.Tipo == 5)
					refinerias.Add(e);
				else if (e.Tipo == 14 && e.Trabajos.Enlace<object>(4) != null)
				{
					if ((e.Encargo & 0xff) == 6)
						grupos6.Add(e);
					else if ((e.Encargo & 0xff) == 5)
						grupos5.Add(e);
				}
			}

			if (fundiciones.Count == 0 && refinerias.Count == 0)
				return;
			AsignarFuente(fundiciones, 1, 0xc, 0x32);
			AsignarFuente(refinerias, 0x13, 0xb, 0x32);
			if (fundiciones.Count == 0 && refinerias.Count == 0)
				return;
			List<object> camiones = new(), petroleros = new();
			foreach (var o in Tierra.ToArray())
				if (DuenoTierra(o) == dueno)
				{
					var t = TipoTierra(o);
					if (t == 1)
						camiones.Add(o);
					else if (t == 0x13)
						petroleros.Add(o);
				}

			QuitarOcupados(camiones);
			QuitarOcupados(petroleros);
			Demanda(grupos5, fundiciones, 2);
			Demanda(grupos6, refinerias, 0xb);
			RepartirAcarreo(camiones, fundiciones, 0x40);
			AvisoReabastecer(dueno, fundiciones.Cast<object>().ToList(), 0x200, 0xf8, 100);
			RepartirAcarreo(petroleros, refinerias, 0x60);
			AvisoReabastecer(dueno, refinerias.Cast<object>().ToList(), 0x1000, 0x360, 0x3c);
		}

		/// <summary>FUN_00424510: cada edificio sin enlace 8 busca su fuente (~FUN_0040e645 con la locomoción de la unidad, el tipo de fuente
		/// —mina 0xc, plataforma 0xb—, desde su salida 0xc4, tope 0x32, de nadie 0xff) y la enlaza; sin fuente sale del plan de su campamento
		/// original (FUN_0042442a) y de la lista. Con fuente, +0x49 = 0.</summary>
		void AsignarFuente(List<Unidades.Edificio> edificios, int tipoUnidad, int tipoFuente, int tope)
		{
			foreach (var e in edificios.ToArray())
			{
				var fuente = e.Trabajos.Enlace<Unidades.Edificio>(8);
				if (fuente == null)
				{
					fuente = BuscarEdificio(tipoUnidad, tipoFuente, e.PuntoSalida(Mundo), tope, 0xff);
					if (fuente == null)
						QuitarDelPlan(e);
					else
						e.Trabajos.Enlazar(8, fuente);
				}

				if (fuente == null)
					edificios.Remove(e);
				else
					e.Cantidad = 0;
			}
		}

		/// <summary>FUN_0042442a: la primera entrada del plan de construcción del campamento original (+0x1d) del tipo del edificio y en su
		/// celda (+0x34) sale del plan y el edificio se destruye (0x244(1)); si no está en el plan, nada.</summary>
		void QuitarDelPlan(Unidades.Edificio e)
		{
			var d = e.DuenoOriginal;
			if (d is < 0 or >= 8 || planes[d] == null)
				return;
			var i = planes[d].FindIndex(x => x.Tipo == e.Tipo && x.Pos == (e.X | e.Y << 8));
			if (i < 0)
				return;
			planes[d].RemoveAt(i);
			Destruir(e);
		}

		/// <summary>FUN_004244a6: los que no están libres (0x1a0 = FUN_00455926) salen; si tienen enlace 10 (su edificio), +0x49 de él suma 1.</summary>
		void QuitarOcupados(List<object> unidades)
		{
			foreach (var o in unidades.ToArray())
			{
				if (Ocioso1a0(o))
					continue;
				if (TrabajosIA(o)?.Enlace<Unidades.Edificio>(10) is { } e)
					e.Cantidad = (byte)(e.Cantidad + 1);
				unidades.Remove(o);
			}
		}

		// 2 + la distancia (~FUN_0043121b & 0xff) / 10 entre la salida 0xc4 del edificio y la de su fuente
		int Necesidad(Unidades.Edificio e, Unidades.Edificio fuente)
		{
			int a = e.PuntoSalida(Mundo), b = fuente.PuntoSalida(Mundo);
			return 2 + (byte)Mundo.Distancia(a & 0xff, a >> 8, b & 0xff, b >> 8) / 10;
		}

		/// <summary>FUN_004245be(grupos, edificios, clase): por grupo, la suma de Necesidad de los edificios cuya fuente es su enlace 4 va a la
		/// entrada de la clase de su cupo (FUN_00426de2: +1 y +2).</summary>
		void Demanda(List<Unidades.Edificio> grupos, List<Unidades.Edificio> edificios, int clase)
		{
			foreach (var g in grupos)
			{
				var f4 = g.Trabajos.Enlace<object>(4);
				var n = 0;
				foreach (var e in edificios)
					if (e.Trabajos.Enlace<Unidades.Edificio>(8) is { } f && f == f4)
						n += Necesidad(e, f);
				MarcarCupo(g, clase, (byte)n, (byte)n);
			}

			grupos.Clear();
		}

		// FUN_00426de2(grupo, clase, b2, b1): la entrada de esa clase del cupo +0x50 pone +1 = b1 y +2 = b2
		static void MarcarCupo(Unidades.Edificio g, int clase, byte b2, byte b1)
		{
			if (g.Cupo == null)
				return;
			for (var i = 0; i < 10; i++)
				if (g.Cupo[i * 4] == clase)
				{
					g.Cupo[i * 4 + 1] = b1;
					g.Cupo[i * 4 + 2] = b2;
					return;
				}
		}

		/// <summary>FUN_004246af(unidades, edificios, tope): salen los edificios con +0x49 ≥ su Necesidad (2 sin fuente); mientras queden de
		/// los dos, el par de FUN_004241c5 (ParBombero con el tope): con fuente, TskAbort (0x1ac, siempre 1) y 0x2bc = FUN_00418e6b (enlace 10
		/// = el edificio, 8 = su fuente, Work 0x29); los dos salen de sus listas.</summary>
		void RepartirAcarreo(List<object> unidades, List<Unidades.Edificio> edificios, int tope)
		{
			edificios.RemoveAll(e => e.Cantidad >= (e.Trabajos.Enlace<Unidades.Edificio>(8) is { } f ? Necesidad(e, f) : 2));
			var x = edificios.Cast<object>().ToList();
			while (unidades.Count != 0 && x.Count != 0 && ParBombero(unidades, x, tope) is var (u, o))
			{
				var e = (Unidades.Edificio)o;
				if (e.Trabajos.Enlace<Unidades.Edificio>(8) is { } fuente)
				{
					if (u is Camion c)
					{
						c.Abortar();
						c.Trabajos.Enlazar(10, e);
						c.Trabajos.Enlazar(8, fuente);
						c.Trabajos.Empujar(0x29);
					}
					else if (CuerpoTierra(u) is { } cu)
					{
						Entrar(u, cu);
						cu.Abortar();
						cu.Trabajos.Enlazar(10, e);
						cu.Trabajos.Enlazar(8, fuente);
						cu.Trabajos.Empujar(0x29);
						Salir(u, cu);
					}
					else
						FronteraDespacho++;
				}

				unidades.Remove(u);
				x.Remove(o);
			}

			edificios.RemoveAll(e => !x.Contains(e));
		}
	}
}
