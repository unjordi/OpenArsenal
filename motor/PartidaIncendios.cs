using System.Collections.Generic;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// FASE 5 de la IA = FUN_00424f44 (incendios y reparaciones con los bomberos).
	public sealed partial class Partida
	{
		/// <summary>Tipos del conjunto DAT_004c8c98 (~FUN_0041b3d6: los aviones 0x1d–0x26 y 0x2d–0x36): FUN_004241c5 los empareja por distancia
		/// Chebyshev en vez de costo de ruta.</summary>
		static bool PorDistancia(int tipo) => tipo is (>= 0x1d and <= 0x26) or (>= 0x2d and <= 0x36);

		/// <summary>FASE 5 = FUN_00424f44 para el campamento de <paramref name="dueno"/>. Arma A (bomberos 3/0x14 del dueño en la lista de
		/// tierra con 0x1a0 = FUN_004734d9), C (dañados, 0x16c(1): el enlace 8 de sus camiones 1 y tanqueros 0x13; los edificios aliados
		/// (0xd8) y el enlace 8 de sus fundiciones 2 y refinerías 5) y B (los de C que arden, +0x32 &amp; 0x180, que salen de C). Con B: los
		/// empareja con A (FUN_00424ec4) y, por cada uno del jugador local, los avisos 0x31b/0x31d/0x31c (HQ/plataforma/mina) y 0x361 (en
		/// tierra, con el registro &amp; 0x800) o 0x362 (en agua, 0x68, con &amp; 0x2000); sin A termina, si no vacía B. Con finanzas &gt; 4999:
		/// quita de A los que no están libres (FUN_00455926), de C los que ya atiende alguien (0xf4(0x400)) y los empareja (FUN_00424ec4).</summary>
		void FaseIncendios(int dueno)
		{
			var a = new List<object>();
			var b = new List<object>();
			var c = new List<object>();
			foreach (var o in Tierra)
			{
				if (DuenoTierra(o) != dueno)
					continue;
				var t = Tipo(o);
				if (t is 1 or 0x13)
				{
					if (TrabajosIA(o)?.Enlace<object>(8) is { } e8 && Danado(e8) && !c.Contains(e8))
						c.Add(e8);
				}
				else if (t is 3 or 0x14 && BomberoDisponible(o))
					a.Add(o);
			}

			foreach (var e in Edificios)
			{
				if (!(dueno < 8 && e.Dueno < 8 && (diplomacia[dueno * 8 + e.Dueno] & 1) != 0))
					continue;
				if (Danado(e))
					c.Add(e);
				if (e.Tipo is 2 or 5 && e.Trabajos.Enlace<object>(8) is { } e8 && Danado(e8) && !c.Contains(e8))
					c.Add(e8);
			}

			if (c.Count == 0)
				return;
			for (var i = 0; i < c.Count;)
			{
				if ((BanderasIA(c[i]) >> 16 & 0x180) == 0)
					i++;
				else
				{
					b.Add(c[i]);
					c.RemoveAt(i);
				}
			}

			if (b.Count != 0)
			{
				EmparejarBomberos(a, b);
				foreach (var o in b)
				{
					if (((IPartidaFabrica)this).DuenoDe(o) != Local)
						continue;
					var lugar = CentroIA(o);
					switch (Tipo(o))
					{
						case 10: Avisar(0x31b, dueno, 0x1e, lugar, 0); break;
						case 11: Avisar(0x31d, dueno, 0x1e, lugar, 0); break;
						case 12: Avisar(0x31c, dueno, 0x1e, lugar, 0); break;
					}

					if (!(o is Unidades.Edificio { Tipo: 3 or 5 or 11 }))   // 0x68: en agua (astillero, refinería y plataforma; medido)
					{
						if (Registro504Tiene(dueno, 0x800))
							Avisar(0x361, dueno, 0x28, lugar, 0);
					}
					else if (Registro504Tiene(dueno, 0x2000))
						Avisar(0x362, dueno, 0x3c, lugar, 0);
				}

				if (a.Count == 0)
					return;
				b.Clear();
			}

			if ((uint)Finanzas[dueno & 7] <= 4999 || a.Count == 0)
				return;
			a.RemoveAll(x => !BomberoLibre(x));
			if (a.Count == 0 || c.Count == 0)
				return;
			c.RemoveAll(x => (PalabraAnterior(x) & 0x400) != 0);
			if (c.Count != 0)
				EmparejarBomberos(a, c);
		}

		/// <summary>vslot 0x130 del campamento = FUN_00454a44(bits): dueño &lt; 8 y alguno de los bits en su registro 0x4c8504.</summary>
		bool Registro504Tiene(int dueno, uint bits) => dueno is >= 0 and < 8 && (Registro504[dueno] & bits) != 0;

		/// <summary>FUN_00424ec4(A, X): mientras queden en las dos y FUN_004241c5 dé un par, TskAbort del bombero (siempre verdadero) y la
		/// orden de apagar (0x2d8 = FUN_00419487) hacia el objeto; los dos salen de sus listas.</summary>
		void EmparejarBomberos(List<object> a, List<object> x)
		{
			while (a.Count != 0 && x.Count != 0 && ParBombero(a, x) is var (ba, bx))
			{
				var u = UnidadDe(ba) ?? (ba is Quieto { EsUnidad: true } q ? CuerpoDe(q) : null);
				if (u == null)
					FronteraDespacho++;
				else
				{
					u.Abortar();
					if (ba is Quieto qa)   // la unidad del archivo que no corre: su +0x30 como el del exe (0x39c y TskAbort)
						qa.BanderasObjeto = qa.BanderasObjeto & ~0x500000 & unchecked((int)0xf1ffeffd);
					PonerPalabra(bx, 0x400);
					u.Trabajos.Enlazar(3, bx);
					u.Trabajos.Empujar(Unidad.TrabajoApagar);
				}

				a.Remove(ba);
				x.Remove(bx);
			}
		}

		/// <summary>FUN_004241c5(A, X, tope; 0x1e en la fase 5): por cada unidad de A, en orden: fuera del conjunto de los aviones, el costo de ruta
		/// (~FUN_0045c488) desde su celda a la entrada 0xb4 del objeto (si su 0x2c: de tierra) o a su punto de agua 0xb8 (barcos), con el mejor
		/// hasta ahí de tope; en el conjunto, la distancia Chebyshev a su 0xbc. El primero menor que el mejor queda; menor que 2, termina.</summary>
		(object, object)? ParBombero(List<object> a, List<object> x, int tope = 0x1e)
		{
			object ma = null, mx = null;
			foreach (var ua in a)
			{
				var t = TipoTierra(ua);
				var celda = CeldaTierra(ua);
				foreach (var ox in x)
				{
					int costo;
					if (PorDistancia(t))
					{
						var cx = CentroIA(ox);
						costo = (byte)Mundo.Distancia(celda & 0xff, celda >> 8, cx & 0xff, cx >> 8);
						if ((short)costo >= (short)tope)
							continue;
					}
					else
					{
						var destino = ox is Unidades.Edificio e ? (EsBarcoTipo(t) ? e.PuntoAgua(Mundo) : e.Entrada(Mundo)) : CeldaDe(ox);
						if (!Mundo.CostoRuta(t, celda, destino, (short)tope, out costo))
							continue;
					}

					(ma, mx, tope) = (ua, ox, costo);
					if ((short)costo < 2)
						return (ma, mx);
				}
			}

			return ma == null ? null : (ma, mx);
		}

		/// <summary>0x1a0 del Fire Engine y del Fire Boat = FUN_004734d9: sin +0x30 &amp; 0x804004, y con la pila vacía o con su enlace 3
		/// ya apagado (+0x32 &amp; 0x180 en 0; sin enlace 3 o con el edificio aún ardiendo, no).</summary>
		bool BomberoDisponible(object o)
		{
			if ((BanderasIA(o) & 0x804004) != 0)
				return false;
			var t = TrabajosIA(o);
			if (t == null || t.Actual == Trabajos.NoJob)
				return true;
			return t.Enlace<object>(3) is { } e3 && (BanderasIA(e3) >> 16 & 0x180) == 0;
		}

		/// <summary>FUN_00455926: sin +0x30 &amp; 0x804004, y con la pila vacía o con +0x31 &amp; 0x10.</summary>
		bool BomberoLibre(object o)
		{
			var b = BanderasIA(o);
			if ((b & 0x804004) != 0)
				return false;
			var t = TrabajosIA(o);
			return t == null || t.Actual == Trabajos.NoJob || (b & 0x1000) != 0;
		}

		/// <summary>Pila, variables y enlaces del objeto: los de la unidad que corre, los del camión o los del cuerpo de la del archivo.</summary>
		Trabajos TrabajosIA(object o) => o switch
		{
			Camion c => c.Trabajos,
			Unidades.Edificio e => e.Trabajos,
			Quieto { EsUnidad: true } q => CuerpoDe(q)?.Trabajos,
			Quieto { EsUnidad: false } q when EdificiosPorId.TryGetValue(q.Id, out var e) => e.Trabajos,
			_ => Camiones.Find(c => c.Movil == o) is { } cm ? cm.Trabajos : UnidadDe(o)?.Trabajos,
		};

		/// <summary>+0x30 del objeto.</summary>
		int BanderasIA(object o) => ObjetoDeRejilla(o) switch
		{
			Unidades.Edificio e => (int)e.Banderas,
			Quieto q => q.BanderasObjeto,
			Camion c => (int)c.Movil.Banderas,
			Movil m => (int)m.Banderas,
			Unidad u => (int)u.Movil.Banderas,
			_ => 0,
		};

		/// <summary>vslot 0xf4 (FUN_004547dd): la palabra anterior (+0x22) del objeto.</summary>
		int PalabraAnterior(object o) => ObjetoDeRejilla(o) switch
		{
			Unidades.Edificio e => e.Palabra22,
			Quieto { EsUnidad: true } q => CuerpoDe(q)?.Movil.Palabras.Anterior ?? 0,
			Camion c => c.Movil.Palabras.Anterior,
			Movil m => m.Palabras.Anterior,
			Unidad u => u.Movil.Palabras.Anterior,
			_ => 0,
		};

		/// <summary>vslot 0xbc: el centro del edificio (~FUN_0040a36a) o la celda de la unidad.</summary>
		int CentroIA(object o) => ObjetoDeRejilla(o) is Unidades.Edificio e ? e.Centro(Mundo) : CeldaDe(o);
	}
}
