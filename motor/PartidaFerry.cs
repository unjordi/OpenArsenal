using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// FERRY DE LA CPU, lo de la partida (Unidades/Ferry.cs tiene lo de la unidad y el transporte).
	public sealed partial class Partida
	{
		/// <summary>FASE 8 de la IA del campamento <paramref name="dueno"/> (FUN_00426528; la llama su 0x1a8 = FUN_00426757, que el Motor no
		/// corre: la invoca quien maneja la partida). Solo CPU (0xe8). Recorre la lista de tierra: del dueño, los transportes (clase 0x11 =
		/// tipos 25 y 28) listos (0x1a0 = FUN_00467668) o en ferry (+0x33 &amp; 8) con carga &lt; 4 (0x108), y las unidades de tierra (0x2c:
		/// tipos 0–18 y 29–43) que esperan transporte (+0x33 &amp; 8). A cada unidad, en orden: sin variables 5 y 6 aborta (0x1ac); si no, su
		/// muelle es la 5 (si su trabajo es 0x2f) o la 6 y busca, en orden, el transporte en ferry cuyo muelle (variable 1) es ése — lo toma
		/// tal cual — o el listo con el menor costo por mar (FUN_0045c488 con la locomoción 0x19 hasta el frente del muelle, tope 100 y luego
		/// el costo hallado), al que le da la misión (FUN_0046736c). Con transporte: la unidad saca su trabajo, +0x33 &amp;= ~8 y aborda
		/// (0x3e0). FRONTERA: objetos del archivo que no corren (Quietos) en esas listas.</summary>
		public void FaseTransporte(int dueno)
		{
			if (dueno is < 0 or >= 8 || !cpu[dueno])
				return;
			var unidades = new List<object>();
			var transportes = new List<object>();
			foreach (var o in Tierra.ToArray())
			{
				var u = UnidadDe(o);
				var q = u == null ? o as Quieto : null;
				if (u == null && q == null || (u?.Dueno ?? q.Dueno) != dueno)
					continue;
				var b30 = u != null ? (int)u.Movil.Banderas : q.BanderasObjeto;
				var tipo = u?.Tipo ?? q.Tipo;
				if (tipo is 25 or 28)
				{
					if ((ListoFerry(o) || (b30 & 0x08000000) != 0) && CargaFerry(o) < 4)
						transportes.Add(u ?? (object)q);
				}
				else if ((tipo is <= 18 or (>= 29 and <= 43)) && (b30 & 0x08000000) != 0)
					unidades.Add(u ?? (object)q);
			}

			foreach (var x in unidades)
			{
				if (Agente(x) is not { } u)
				{
					FronteraCombate++;   // una unidad del archivo sin cuerpo espera transporte
					continue;
				}

				Entrar(x, u);
				if (!u.Trabajos.TryLeer(5, out var v5) || !u.Trabajos.TryLeer(6, out var v6))
				{
					u.Abortar();
					Salir(x, u);
					continue;
				}

				var sube = u.Trabajos.Actual == 0x2f;
				var c = sube ? v5 : v6;
				var celda = GroundObj.Intercambiar(c);
				object elegido = null;
				var tope = 100;
				var enFerry = false;
				foreach (var t in transportes)
				{
					if (!ListoFerry(t))
					{
						if ((BanderasDe30(t) & 0x08000000) != 0 && (short)TrabajosDe(t)?.Leer(1) == (short)c)
						{
							elegido = t;
							enFerry = true;
							break;
						}
					}
					else if (Mundo.CostoRuta(0x19, CeldaDe(t), Muelle(celda), tope, out var costo))
					{
						tope = costo;
						elegido = t;
					}
				}

				if (elegido != null && Agente(elegido) is not { } tr0)
				{
					FronteraCombate++;   // el transporte elegido es del archivo y no tiene cuerpo
					Salir(x, u);
					continue;
				}

				if (elegido != null)
				{
					var tr = Agente(elegido);
					if (!enFerry)
					{
						Entrar(elegido, tr);
						tr.MisionFerry(v5, v6, sube);
						Salir(elegido, tr);
					}

					u.Trabajos.Sacar();
					u.Movil.Banderas &= ~Movil.Estado.EsperaFerry;
					u.Abordar(celda, elegido);
				}

				Salir(x, u);
			}
		}

		/// <summary>Quien corre la fase sobre el objeto: la unidad que corre o, para un Quieto del archivo, su cuerpo (el registro restaurado,
		/// con +0x30 tomado del Quieto mientras dura y devuelto al terminar: <see cref="Entrar"/> / <see cref="Salir"/>).</summary>
		Unidad Agente(object o) => UnidadDe(o) ?? (o is Quieto q ? CuerpoDe(q) : null);

		static void Entrar(object o, Unidad u)
		{
			if (o is Quieto q)
				u.Movil.Banderas = (Movil.Estado)q.BanderasObjeto;
		}

		static void Salir(object o, Unidad u)
		{
			if (o is Quieto q)
				q.BanderasObjeto = (int)u.Movil.Banderas;
		}

		int BanderasDe30(object o) => (UnidadDe(o) ?? (o is Movil mv ? Adentro.Find(x => x.Movil == mv) : null)) is { } u ? (int)u.Movil.Banderas :   // el de adentro también es un objeto del exe
			 o is Quieto q ? q.BanderasObjeto
			: o is Unidades.Edificio e ? (int)e.Banderas : o is Avion a ? (int)a.Banderas : 0;

		Trabajos TrabajosDe(object o) => Agente(o)?.Trabajos;

		// 0x1a0 del transporte = FUN_00467668: +0x30 sin 0x804004, vacío (0x40) y sin trabajo o con +0x31 & 0x10
		bool ListoFerry(object o)
		{
			var b = BanderasDe30(o);
			return (b & 0x804004) == 0 && (b & 0x40) != 0 && ((TrabajosDe(o)?.Actual ?? 0) == 0 || (b & 0x1000) != 0);
		}

		// vslot 0x108 = FUN_004190b4: las de adentro enlazadas (rol 7) + el contador de sus palabras (0xf4(0xf))
		int CargaFerry(object o) =>
			Adentro.Count(a => a.Trabajos.Enlace<object>(7) is { } e && (Equals(e, o) || IdDe(o) != 0 && IdDe(e) == IdDe(o)))   // el mismo objeto del exe: su unidad, su Movil o la que apunta el archivo
			+ (Agente(o) is { } u ? u.Movil.Palabras.Anterior & 0xf : 0);

		/// <summary>vslot 0x2ac = FUN_00419100(transporte, 4): enlace 7 = el transporte; con +0x31 &amp; 8 lo contamina (0x17c); +0x30 &amp;=
		/// 0xffacbbfe y |= 0x80, suelta los enlaces 5 y 0, entra a la lista de adentro; el transporte deja de estar vacío (+0x30 &amp;= ~0x40),
		/// baja su contador (0x104) y, con 4 o más adentro, queda lleno (+0x30 |= 0x20); la unidad va a la cola (FUN_004560c6 la saca de
		/// tierra). Luego el 0x198 del transporte (su panel).</summary>
		void SubirATransporte(Unidad u, Unidad t)
		{
			u.Trabajos.Enlazar(7, t);
			if (((int)u.Movil.Banderas & 0x800) != 0)
				Contaminar(t);
			u.Movil.Banderas = (Movil.Estado)((int)u.Movil.Banderas & unchecked((int)0xffacbbfe) | 0x80);
			u.Trabajos.Desenlazar(5);
			u.Trabajos.Desenlazar(0);
			Adentro.Insert(System.Math.Min(1, Adentro.Count), u);   // FUN_004438e5 con el cursor en el primero: entra segunda
			t.Movil.Banderas &= ~(Movil.Estado)0x40;
			t.Movil.Palabras.Bajar();
			if (Adentro.Count(a => a.Trabajos.Enlace<object>(7) is { } e && (e == t || e == t.Movil)) >= 4)   // el enlace del archivo apunta al Movil
				t.Movil.Banderas |= (Movil.Estado)0x20;
			RearmarObjeto(t);   // 0x198
			if (!Cola.Contains(u))
				Cola.Add(u);
		}

		/// <summary>FUN_0042dc77 desde un transporte (la descarga FUN_00466ebe): sale de adentro a tierra reponiendo combustible (como de un
		/// edificio), enlace 7 = el transporte, sus palabras con la puerta 0x40 y empieza a salir hacia <paramref name="destino"/>.</summary>
		void BajarDeTransporte(Unidad u, Unidad t, int destino, int rumbo)
		{
			var m = u.Movil;
			if (Adentro.Remove(u))
			{
				m.Banderas &= ~(Movil.Estado)0x180;
				var falta = (ushort)(Datos.Unidades.CostoCombustible[u.Tipo] - m.Combustible);
				if ((uint)Combustible[u.Dueno & 7] >= falta)
				{
					m.Combustible = (ushort)(m.Combustible + falta);
					((IPartidaFabrica)this).Cobrar(u.Dueno, Logica.Economia.Recurso.Combustible, falta);
				}
				else
				{
					Falta(u.Dueno, Logica.Economia.Recurso.Combustible);
					if (m.Combustible < 100)
						m.Combustible = 100;
				}
				Tierra.Insert(System.Math.Min(1, Tierra.Count), EnLista(u));
			}

			u.Trabajos.Enlazar(7, t);
			t.Movil.Palabras.Poner(0x40);
			m.SalirHacia(t.Movil, destino, rumbo);
			u.FijarTorreta(rumbo);
			ArmarFinSalida(u);
		}

		/// <summary>FUN_00466b65(muelle, frente): vale si el muelle está libre (0 o reserva) o su ocupante se puede mover (+0x30 sin 0x4100) y
		/// el frente está libre o su ocupante no es enemigo (0xe0) ni está inmóvil.</summary>
		bool DesembarcoValido(Unidad t, int muelle, int frente)
		{
			var a = Ocupacion.En(muelle);
			if (a != null && (BanderasDe30(a) & 0x4100) != 0)
				return false;
			var b = Ocupacion.En(frente);
			return b == null || !EnGuerra(t.Dueno, b is Unidades.Edificio e ? e.Dueno : ((IOcupante)b).Dueno) && (BanderasDe30(b) & 0x4100) == 0;
		}

		void CablearFerry(Unidad u)
		{
			u.PrimeroAdentro = t => Adentro.Find(a => a.Trabajos.Enlace<object>(7) is { } e && (e == t || e == t.Movil));   // FUN_00419028 (el enlace del archivo apunta al Movil)
			u.TransporteDe = Agente;
			u.CargaDe = t => CargaFerry(t);
			u.SubirATransporte = SubirATransporte;
			u.BajarDeTransporte = BajarDeTransporte;
			u.DesembarcoValido = DesembarcoValido;
			u.RutasNavales = d => d is >= 0 and < 8 ? rutasNavales[d].Select(r => r.A).ToList() : new List<int>();
		}

		/// <summary>FUN_004337ff: ¿alguna ruta naval registrada del campamento <paramref name="j"/> (DAT_004c83d0 + j·0x20, nodos {A, B}) tiene su origen en la
		/// zona de <paramref name="a"/> a menos de 15 y su destino en la de <paramref name="b"/> a menos de 15?</summary>
		public bool RutaNavalCerca(int j, int a, int b)
		{
			foreach (var (ra, rb) in rutasNavales[j])
				if (Mundo.Zonas.Misma(a & 0xff, a >> 8, ra & 0xff, ra >> 8) && (Mundo.Distancia(a & 0xff, a >> 8, ra & 0xff, ra >> 8) & 0xff) < 0xf
					&& Mundo.Zonas.Misma(b & 0xff, b >> 8, rb & 0xff, rb >> 8) && (Mundo.Distancia(b & 0xff, b >> 8, rb & 0xff, rb >> 8) & 0xff) < 0xf)
					return true;
			return false;
		}
	}
}
