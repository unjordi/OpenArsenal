using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// ACCIONES DEL EDIFICIO DE TECLAS DEL EDITOR sobre la partida (FUN_0047a06d): destruir los edificios del jugador local e intercambiar dos jugadores.
	public sealed partial class Partida
	{
		/// <summary>FUN_00411215 (tecla del editor): cada objeto de la lista de edificios del jugador local (DAT_004c835c) recibe su 0x244(0): los
		/// edificios 0–12 se destruyen sin explotar y el campamento y los grupos (13 y 14: FUN_0042674c → 0x248) salen del juego.</summary>
		public void EditorDestruirEdificiosDelLocal()
		{
			foreach (var e in Edificios.ToList())
				if (e.Dueno == JugadorLocalEfectivo)
					DestruirSinExplotar(e);
		}

		void DestruirSinExplotar(Edificio e)
		{
			if (e.Tipo >= 13)
				SalirDelJuegoGrupo(e);
			else
				Destruir(e, false);
		}

		/// <summary>FUN_00409c73(13, dueño, dueño, x, y): el campamento (FUN_00422fce: base de edificio y su lista +0x4c vacía), id (0xc8), alta
		/// 0x280 = FUN_0042323d (+0x48 = 0, celda, dueños; registra el campamento del dueño, DAT_004c9354 → su lista de avistados), 0x284 vacío,
		/// y al frente de la lista de edificios.</summary>
		Edificio CrearCampamento(int dueno, int x, int y)
		{
			var id = SiguienteId++;
			var q = new Quieto { Id = id, EsUnidad = false, Dueno = dueno, BanderasObjeto = 0, Tipo = 13 };
			var c = new Edificio(13, x, y) { Id = id, Dueno = dueno, DuenoOriginal = dueno, Objeto = q, Encargo = 0 };
			Objetos[id] = q;
			EdificiosPorId[id] = c;
			if (dueno < 8)
				Avistados[dueno] = new List<uint>();
			Edificios.Insert(0, c);
			return c;
		}

		/// <summary>FUN_00411274 (tecla del editor, jugadores a y b distintos y menores que 8): cada edificio de la lista de uno de los dos (en
		/// el orden de la lista) se destruye sin explotar (0x244(0)) y se crea otro igual (FUN_00409c73) en su celda y con el otro dueño, con
		/// su +0x48 = el tipo del arma montada que tenía (0x164: el ocupante de la celda del búnker o la rotonda) o 0xff; luego las unidades de
		/// tierra de a pasan a b y las de b a a.</summary>
		public void EditorIntercambiarJugadores(int a, int b)
		{
			if (a == b || a is < 0 or >= 8 || b is < 0 or >= 8)
				return;
			// la lista de tierra del exe (DAT_004c8d08: tierra y mar, sin los aviones en vuelo, los sumergidos ni los que están adentro) tal como está
			// al empezar: lo que se crea durante el intercambio (las unidades de regalo) aún no entra en ella
			var unidadesAntes = Unidades.Where(u => !Adentro.Contains(u) && !Sumergidos.Contains(u.Movil)).Select(u => u.Movil)
				.Concat(Camiones.Select(c => c.Movil)).Distinct().ToList();
			var quietosAntes = Tierra.OfType<Quieto>().ToList();
			var cambiadas = new HashSet<Movil>();
			foreach (var e in Edificios.Where(x => x.Dueno == a || x.Dueno == b).ToList())
			{
				var nuevo = e.Dueno == a ? b : a;
				var (tipo, x, y) = (e.Tipo, e.X, e.Y);
				var arma = 0xff;
				if (tipo is 6 or 8)
				{
					var esquina = Mundo.Envolver(x, y);
					if (Ocupacion.En(esquina.X | esquina.Y << 8) is { } o && o != e.Objeto)
						arma = o is Quieto q ? q.Tipo : UnidadDe(o)?.Tipo ?? 0xff;
				}

				DestruirSinExplotar(e);
				var creado = tipo switch
				{
					13 => CrearCampamento(nuevo, x, y),
					14 => CrearGrupo(nuevo, nuevo, x, y),
					_ => CrearEdificio(tipo, nuevo, nuevo, x, y),
				};
				creado.Encargo = arma;
			}

			// las unidades de regalo (los aviones posados también) ya están en la lista de tierra del exe y también cambian
			foreach (var u in Unidades.Where(x => !unidadesAntes.Contains(x.Movil) && !Adentro.Contains(x) && !Sumergidos.Contains(x.Movil)))
				unidadesAntes.Add(u.Movil);
			foreach (var m in unidadesAntes)
				if (cambiadas.Add(m))
				{
					var d = Cambiado(m.Dueno, a, b);
					m.Dueno = d;
					m.EnGuerra = otro => EnGuerra(m.Dueno, otro.Dueno);   // la relación de guerra se evalúa con el dueño de ahora
					if (UnidadDe(m) is { } um)
						um.Dueno = d;
				}

			foreach (var q in quietosAntes)
			{
				q.Dueno = Cambiado(q.Dueno, a, b);
				if (cuerpos.TryGetValue(q, out var cq))   // la unidad del archivo que corre sin registro propio: su cuerpo lleva el mismo dueño
				{
					cq.Dueno = q.Dueno;
					cq.Movil.Dueno = q.Dueno;
					cq.Movil.EnGuerra = otro => EnGuerra(cq.Movil.Dueno, otro.Dueno);
				}
			}
		}

		static int Cambiado(int dueno, int a, int b) => dueno == a ? b : dueno == b ? a : dueno;
	}
}
