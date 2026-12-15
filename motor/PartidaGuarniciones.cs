using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// FASE 0 de la IA del campamento (guarniciones) = FUN_004259ae. Datos: Datos.Guarniciones (clase por tipo, cupos por categoría, armas
	// especiales), generados del exe por herramientas/tabla-guarniciones.py.
	public sealed partial class Partida
	{
		/// <summary>FASE 0 = FUN_004259ae (solo CPU, 0xe8). Lista de edificios (en su orden), del dueño: fundición (2) y refinería (5) aportan
		/// su enlace 8 (mina / plataforma) si no está ya; fábrica, astillero y aeródromo (1, 3, 4), la rotonda (8) cuyo plan es la V1 Ramp
		/// (0x258 = ~FUN_0041663f → ~FUN_00416602 = 0x2b) y el HQ (10) se guarnecen; los grupos (14) se vacían (FUN_00426c3c). Lista de tierra,
		/// del dueño: con grupo (enlace 0x12) vuelve a él (FUN_00426c75); si no, libre si 0x2d4 (FUN_0041938e: viva y sin reparación
		/// pendiente; las defensas 39–42 no); los lanzadores 14, 0x24 y 0x2b sin +0x32 &amp; 8 y los carros 15–17 listos (0x1a0) aparte.
		/// Vuelo, adentro y sumergidos: los que tienen grupo vuelven a él (FUN_004258a3). Cada edificio a guarnecer tiene su grupo
		/// (FUN_0042594c: el de su celda o uno nuevo). Reparto de libres en dos pasadas (FUN_0042572d, mínimo y alto) y las armas especiales
		/// (FUN_0042535c).</summary>
		public void FaseGuarniciones(int dueno)
		{
			if (dueno is < 0 or >= 8 || !cpu[dueno])
				return;
			var libres = new List<object>();
			var carros = new List<object>();
			var lanzadores = new List<object>();
			var guarnecer = new ListaConCursor<Unidades.Edificio>();
			var grupos = new List<Unidades.Edificio>();
			foreach (var e in Edificios.ToArray())
			{
				if (e.Dueno != dueno)
					continue;
				switch (e.Tipo)
				{
					case 2 or 5:
						if (e.Trabajos.Enlace<object>(8) is { } m && EdificioDe(m) is { } mina && !guarnecer.Buscar(mina))
							guarnecer.Insertar(mina);
						break;
					case 1 or 3 or 4 or 10:
						guarnecer.Insertar(e);
						break;
					case 8:
						if (((IPartidaBunker)this).PlanDefensa(e.DuenoOriginal, 8, e.X | e.Y << 8) == 0x2b)
							guarnecer.Insertar(e);
						break;
					case 14:
						grupos.Add(e);
						VaciarGrupo(e);
						break;
				}
			}

			foreach (var x in Tierra.ToArray())
			{
				var o = x is Camion cm ? cm.Cuerpo : x;
				if (DuenoGuarnicion(o) != dueno || Agente(o) is not { } u)
					continue;
				if (u.Trabajos.Enlace<object>(0x12) is Unidades.Edificio g)
					AsignarAGrupo(g, o);
				else if (LibreParaGuarnicion(o, u))
					libres.Add(o);
				var t = Tipo(o);
				if (t is 14 or 0x24 or 0x2b)
				{
					if ((BanderasDe30(o) & 0x80000) == 0)
						lanzadores.Add(o);
				}
				else if (t is >= 15 and <= 17 && ListoCarro(o, u))
					carros.Add(o);
			}

			foreach (var lista in new IEnumerable<object>[] { Vuelo, Adentro, Sumergidos })
				foreach (var x in lista.ToArray())
				{
					var o = x is Movil mv && UnidadDe(mv) is { } um ? um : x;
					if (DuenoGuarnicion(o) == dueno && TrabajosGuarnicion(o)?.Enlace<object>(0x12) is Unidades.Edificio g)
						AsignarAGrupo(g, o);
				}

			foreach (var b in guarnecer.Lista)
				GrupoDeEdificio(dueno, b, grupos);
			if (libres.Count != 0 && grupos.Count != 0)
			{
				RepartirGuarnicion(libres, grupos, false);
				if (libres.Count != 0 && grupos.Count != 0)
					RepartirGuarnicion(libres, grupos, true);
			}

			if (lanzadores.Count != 0)
				ArmasEspeciales(lanzadores, carros);
		}

		/// <summary>La lista de la fase 0 (local_18 de FUN_004259ae) con su cursor (+8): FUN_004438e5 inserta DESPUÉS del cursor (si está en el centinela, tras
		/// el último) y lo deja en el nodo nuevo; FUN_0040f696 (buscar) lo deja en el nodo hallado, o en el centinela si no está (con la lista vacía no lo toca):
		/// tras un hallazgo, la siguiente inserción cae a mitad de lista.</summary>
		sealed class ListaConCursor<T> where T : class
		{
			public readonly List<T> Lista = new();
			int cursor = -1;   // índice del nodo; -1 = el centinela

			public void Insertar(T x)
			{
				if (cursor < 0)
					cursor = Lista.Count - 1;   // en el centinela: tras el último
				Lista.Insert(cursor + 1, x);
				cursor++;
			}

			public bool Buscar(T x)
			{
				if (Lista.Count == 0)
					return false;
				var i = Lista.IndexOf(x);
				cursor = i;   // -1 (centinela) si no está
				return i >= 0;
			}
		}

		int DuenoGuarnicion(object o) => o switch { Quieto q => q.Dueno, Avion a => a.Dueno, Unidad u => u.Dueno, _ => DuenoDe(o) };

		Trabajos TrabajosGuarnicion(object o) => o is Avion a ? a.Trabajos : Agente(o)?.Trabajos;

		int B30Guarnicion(object o) => o is Avion a ? (int)a.Banderas : BanderasDe30(o);

		Unidades.Edificio EdificioDe(object o) => o as Unidades.Edificio ?? (o is Quieto q && EdificiosPorId.TryGetValue(q.Id, out var e) ? e : null);

		// vslot 0x2d4 = FUN_0041938e (unidades 0–38, 44–53): sin +0x30 & 4 y sin reparación pendiente (0x344 = FUN_004195cd); las defensas
		// 39–42 no (~FUN_004020eb) y la 43 sí (~FUN_00401f6e)
		bool LibreParaGuarnicion(object o, Unidad u)
		{
			var t = Tipo(o);
			if (t is >= 39 and <= 42)
				return false;
			if (t == 43)
				return true;
			if ((BanderasDe30(o) & 4) != 0)
				return false;
			var vida = o is Quieto q && archivoUnidades.TryGetValue(q.Id, out var a) && !cuerpos.ContainsKey(q) ? a.Vida : u.Vida;
			return !Logica.Unidades.Servicio.NecesitaReparacion(vida, Datos.Unidades.VidaMax[t], u.Dueno < 8 ? umbralReparacion[u.Dueno] : 0);
		}

		// vslot 0x1a0 de los carros 15–17 = FUN_00455926: +0x30 sin 0x804004 y sin trabajo o con +0x31 & 0x10
		bool ListoCarro(object o, Unidad u)
		{
			var b = BanderasDe30(o);
			return (b & 0x804004) == 0 && (u.Trabajos.Actual == Trabajos.NoJob || (b & 0x1000) != 0);
		}

		// FUN_00426c3c: los miembros actuales (byte +3 de cada entrada del cupo +0x50) a 0, la lista +0x4c vacía y la fuerza +0x86 = 0
		void VaciarGrupo(Unidades.Edificio g)
		{
			if (g.Cupo != null)
				for (var i = 0; i < 10; i++)
					g.Cupo[i * 4 + 3] = 0;
			if (Grupos.TryGetValue(g.Id, out var l))
				l.Clear();
			g.Fuerza86 = 0;
		}

		// FUN_00426c75(grupo, unidad): viva (+0x30 sin 4); con una entrada del cupo de su clase (0x254): +1 a sus miembros, enlace 0x12 = el
		// grupo, entra a su lista +0x4c y, con +0x30 & 0x4001000 y en la zona del punto 6 (+0x84), su fuerza (0x10c) suma a +0x86. Sin
		// entrada, suelta el enlace 0x12
		void AsignarAGrupo(Unidades.Edificio g, object o)
		{
			var b30 = B30Guarnicion(o);
			if ((b30 & 4) != 0 || TrabajosGuarnicion(o) is not { } tr)
				return;
			var clase = Datos.Unidades.Clase[Tipo(o)];
			for (var i = 0; i < 10 && g.Cupo != null; i++)
				if (g.Cupo[i * 4] == clase)
				{
					g.Cupo[i * 4 + 3]++;
					tr.Enlazar(0x12, g);
					if (!Grupos.TryGetValue(g.Id, out var l))
						Grupos[g.Id] = l = new List<uint>();
					l.Add(IdGuarnicion(o));
					if ((b30 & 0x4001000) == 0)
						return;
					var c = CeldaDe(o);
					if (Mundo.Zonas.Misma(c & 0xff, c >> 8, g.Puntos[6] & 0xff, g.Puntos[6] >> 8))
						g.Fuerza86 = (short)(g.Fuerza86 + Fuerza(o));
					return;
				}

			tr.Desenlazar(0x12);
		}

		static uint IdGuarnicion(object o) => o switch { Quieto q => q.Id, Unidad u => u.Id != 0 ? u.Id : u.Movil.IdObjeto, Movil m => m.IdObjeto, Avion a => a.Id, _ => 0 };

		internal int CentroObjeto(object o) => EdificioDe(o) is { } e ? e.Centro(Mundo) : CeldaDe(o);

		// FUN_0042594c → FUN_004258fa: el grupo de la lista con la celda (+0x34) del edificio y del dueño; si no hay, uno nuevo (FUN_00409c73
		// tipo 14 con el dueño original del edificio y su celda, FUN_00426b98) al final de la lista; si lo hay, su enlace 4 = el edificio
		void GrupoDeEdificio(int dueno, Unidades.Edificio b, List<Unidades.Edificio> grupos)
		{
			var g = grupos.Find(x => x.X == b.X && x.Y == b.Y && x.Dueno == dueno);
			if (g != null)
			{
				g.Trabajos.Enlazar(4, b);
				return;
			}

			g = CrearGrupo(dueno, b.DuenoOriginal, b.X, b.Y);
			IniciarGrupo(g, b);
			grupos.Add(g);
		}

		/// <summary>FUN_00409c73(14, dueño, dueño original, x, y): el grupo (constructor FUN_0042686f: cupo y puntos a 0, lista +0x4c vacía),
		/// id (0xc8), alta 0x280 = FUN_00426b48 (+0x86 = 0, celda, dueños y los 7 puntos = la celda), 0x284 vacío, y al frente de la lista de
		/// edificios (~FUN_0045c8a3).</summary>
		Unidades.Edificio CrearGrupo(int dueno, int duenoOriginal, int x, int y)
		{
			var id = SiguienteId++;
			var q = new Quieto { Id = id, EsUnidad = false, Dueno = dueno, BanderasObjeto = 0, Tipo = 14 };
			var g = new Unidades.Edificio(14, x, y) { Id = id, Dueno = dueno, DuenoOriginal = duenoOriginal, Objeto = q, Cupo = new byte[0x28] };
			for (var i = 0; i < 7; i++)
				g.Puntos[i] = (ushort)(x | y << 8);
			Objetos[id] = q;
			EdificiosPorId[id] = g;
			Grupos[id] = new List<uint>();
			Edificios.Insert(0, g);
			return g;
		}

		// FUN_00426b98(grupo, edificio): enlace 4 = el edificio, categoría +0x48 = su 0x254, cupo +0x50 = la tabla de esa categoría, punto 1
		// (+0x7a) = su 0xb8 y punto 0 (+0x78) = su 0xb4; puntos 4, 5 y 6 = el 0 si el grupo es de tierra (0x2c = FUN_00426b37: categoría no 3
		// ni 6), si no el 1; puntos 2 y 3 = el 0
		void IniciarGrupo(Unidades.Edificio g, Unidades.Edificio b)
		{
			g.Trabajos.Enlazar(4, b);
			var cat = CategoriaGuarnicion(b.Tipo);
			g.Encargo = cat;
			System.Array.Copy(Datos.Guarniciones.Cupo[cat], g.Cupo, 0x28);
			g.Puntos[1] = (ushort)b.PuntoAgua(Mundo);
			g.Puntos[0] = (ushort)b.Entrada(Mundo);
			var v = cat is not (3 or 6) ? g.Puntos[0] : g.Puntos[1];
			g.Puntos[6] = g.Puntos[4] = g.Puntos[5] = v;
			g.Puntos[2] = g.Puntos[3] = g.Puntos[0];
		}

		/// <summary>vslot 0x254 de los edificios (Datos.Vslots.EdificioCategoria, medida en el exe).</summary>
		static int CategoriaGuarnicion(int tipo) => Datos.Vslots.EdificioCategoria[tipo];

		// FUN_00426e10(grupo, clase, pasada): la entrada del cupo de esa clase (la lista acaba en la primera clase 0): pasada 0 o +0x33 & 4 →
		// mínimo (byte +2) − miembros (+3); si no, alto (+1) − miembros; sin entrada, 0
		static int Falta(Unidades.Edificio g, int clase, bool alta)
		{
			if (g.Cupo == null)
				return 0;
			for (var i = 0; i < 10; i++)
			{
				var c = g.Cupo[i * 4];
				if (c == 0)
					return 0;
				if (c != clase)
					continue;
				var tope = !alta || (g.Banderas33 & 4) != 0 ? g.Cupo[i * 4 + 2] : g.Cupo[i * 4 + 1];
				return tope - g.Cupo[i * 4 + 3];
			}

			return 0;
		}

		// FUN_0042572d(libres, grupos, pasada): por clase 1 … 0x24: las libres de esa clase y los grupos a los que les falta (FUN_00426e10 >
		// 0); mientras FUN_0042550d dé un par (tope 0x40), la asigna (FUN_00426c75) y saca la unidad de las libres y el grupo de los de esa
		// clase
		void RepartirGuarnicion(List<object> libres, List<Unidades.Edificio> grupos, bool alta)
		{
			for (var clase = 1; clase < 0x25; clase++)
			{
				var x = libres.Where(o => Datos.Unidades.Clase[Tipo(o)] == clase).ToList();
				if (x.Count == 0)
					continue;
				var y = grupos.Where(g => (short)Falta(g, clase, alta) > 0).ToList();
				while (MejorParGuarnicion(x, y, alta) is var (u, g) && u != null)
				{
					AsignarAGrupo(g, u);
					libres.Remove(u);
					x.Remove(u);
					y.Remove(g);
				}
			}
		}

		// FUN_0042550d: el par (unidad, grupo) de menor costo. Unidad que no es avión (conjunto 0x4c8c98: 0x1d–0x26 y 0x2d–0x36) ni defensa
		// (0x40): costo de ruta (~FUN_0045c488, tope 0x40) de su celda al punto 0 (0xb4 = FUN_004289a3, de tierra 0x2c) o al 1 (0xb8 =
		// FUN_004289b1) del grupo; si no, la distancia (~FUN_0043121b) al centro del grupo (0xbc = FUN_00426ad7: el 0xbc de su enlace 4 o su celda). Costo mínimo 0x14, dividido
		// entre lo que le falta al grupo (si no es 0); gana el estrictamente menor desde 0x7fff
		(object, Unidades.Edificio) MejorParGuarnicion(List<object> x, List<Unidades.Edificio> y, bool alta)
		{
			if (x.Count == 0 || y.Count == 0)
				return (null, null);
			int mejor = 0x7fff;
			(object, Unidades.Edificio) par = (null, null);
			foreach (var u in x)
			{
				var t = Tipo(u);
				var clase = Datos.Unidades.Clase[t];
				var celda = CeldaDe(u);
				var porRuta = t is not ((>= 0x1d and <= 0x26) or (>= 0x2d and <= 0x36)) && t is not (>= 39 and <= 43);
				var tierra = t is (<= 18) or (>= 29 and <= 43);
				foreach (var g in y)
				{
					int costo;
					if (porRuta)
					{
						if (!Mundo.CostoRuta(t, celda, tierra ? g.Puntos[0] : g.Puntos[1], 0x40, out costo))
							continue;
					}
					else
					{
						var c = CentroDeGrupo(g);
						costo = (byte)Mundo.Distancia(celda & 0xff, celda >> 8, c & 0xff, c >> 8);
					}

					var falta = (short)Falta(g, clase, alta);
					if ((short)costo < 0x14)
						costo = 0x14;
					if (falta != 0)
						costo = (short)costo / falta;
					if ((short)costo < (short)mejor)
					{
						par = (u, g);
						mejor = costo;
					}
				}
			}

			return par;
		}

		// 0xbc del grupo = FUN_00426ad7: con enlace 4, el 0xbc de ese objeto (el centro del edificio, ~FUN_0040a36a); si no, su celda
		int CentroDeGrupo(Unidades.Edificio g) =>
			g.Trabajos.Enlace<object>(4) is { } b && EdificioDe(b) is { } e ? e.Centro(Mundo) : g.Trabajos.Enlace<object>(4) is { } o ? CeldaDe(o) : g.X | g.Y << 8;

		// FUN_0042535c(lanzadores, carros): por cada entrada de la tabla DAT_004bad80 {tipo del lanzador, clase del carro, mínimo, alto}: los
		// lanzadores de ese tipo (los que tienen grupo marcan en su cupo la entrada de esa clase con FUN_00426de2: +0x52 = mínimo, +0x51 =
		// alto) y los carros de esa clase; mientras haya de los dos, el par más cercano a tiro por ruta (FUN_00424346, tope 0x1e): el carro
		// aborta (0x1ac, devuelve 1) y lo carga (0x2e0 = FUN_0041951d: enlace 3 = el lanzador, trabajo 0x45); salen de sus listas
		void ArmasEspeciales(List<object> lanzadores, List<object> carros)
		{
			var tabla = Datos.Guarniciones.Especiales;
			for (var k = 0; k < 3; k++)
			{
				int tipo = tabla[k * 4], clase = tabla[k * 4 + 1], minimo = tabla[k * 4 + 2], alto = tabla[k * 4 + 3];
				var l = new List<object>();
				foreach (var o in lanzadores)
					if (Tipo(o) == tipo)
					{
						l.Add(o);
						if (Agente(o)?.Trabajos.Enlace<object>(0x12) is Unidades.Edificio g && g.Cupo != null)
							for (var i = 0; i < 10; i++)
								if (g.Cupo[i * 4] == clase)
								{
									g.Cupo[i * 4 + 1] = (byte)alto;
									g.Cupo[i * 4 + 2] = (byte)minimo;
									break;
								}
					}

				if (l.Count == 0)
					continue;
				var c = carros.Where(o => Datos.Unidades.Clase[Tipo(o)] == clase).ToList();
				while (l.Count != 0 && c.Count != 0)
				{
					var (carro, lanzador) = CarroMasCercano(c, l, 0x1e);
					if (lanzador == null)
						break;
					if (Agente(carro) is { } u)
					{
						Entrar(carro, u);
						u.Abortar();
						u.Trabajos.Enlazar(3, lanzador);
						u.Trabajos.Empujar(0x45);
						Salir(carro, u);
					}

					c.Remove(carro);
					l.Remove(lanzador);
				}
			}
		}

		// FUN_00424346(carros, lanzadores, tope): para cada carro y lanzador, a tiro por ruta (~FUN_0045c580 con el arma del carro, 0xb0); el
		// primero con costo, y luego cada uno con costo &lt; el mejor (el tope pasa a ser ese costo); con costo &lt; 2, ese mismo
		(object, object) CarroMasCercano(List<object> carros, List<object> lanzadores, int tope)
		{
			(object, object) par = (null, null);
			foreach (var c in carros)
			{
				var t = Tipo(c);
				var arma = Agente(c)?.ArmaActual ?? Datos.Unidades.Arma[t];
				foreach (var l in lanzadores)
					if (Mundo.ATiroPorRutaConCosto(t, CeldaDe(c), CeldaDe(l), Datos.Armas.Alcance[arma], tope, out var costo))
					{
						par = (c, l);
						tope = costo;
						if ((short)costo < 2)
							return par;
					}
			}

			return par;
		}
	}
}
