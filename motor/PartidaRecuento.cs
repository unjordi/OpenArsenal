using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// EL RECUENTO PERIÓDICO: avistamientos, grupos de control y el conteo de objetos por campamento.
	public sealed partial class Partida
	{
		/// <summary>Miembros de cada grupo de la IA (lista +0x4c del objeto de tipo 14), por id del grupo.</summary>
		public readonly Dictionary<uint, List<uint>> Grupos = new();

		/// <summary>Avistamientos de cada campamento (lista +0x4c del objeto de tipo 13 de ese dueño): ids de las unidades enemigas vistas.</summary>
		public readonly Dictionary<int, List<uint>> Avistados = new();

		// FUN_00422fa2 → FUN_0042309b: si el dueño tiene campamento, la unidad atacante fuera de edificios y viva (+0x30 & 0x84 = 0) entra a la
		// lista si no estaba (FUN_0040f696 sin hallarla deja el cursor en el centinela: FUN_004438e5 la pone al final)
		/// <summary>FUN_00422fa2 con cualquier objeto (el jeep avista lo que encuentre): su id y su +0x30.</summary>
		internal void AvistarObjeto(int dueno, object o)
		{
			var (id, banderas) = o switch
			{
				Movil m => (m.IdObjeto, (int)m.Banderas),
				Quieto q => (q.Id, q.BanderasObjeto),
				Unidades.Edificio e => (e.Id, (int)e.Banderas),
				Unidad u => (u.Id, (int)u.Movil.Banderas),
				Avion av => (av.Id, (int)av.Banderas),   // el radar avista aviones en vuelo
				_ => (0u, 0x84),
			};
			if (Avistados.TryGetValue(dueno, out var l) && (banderas & 0x84) == 0 && !l.Contains(id))
				l.Add(id);
		}

		void Avistar(int dueno, IAtacante a)
		{
			if (Avistados.TryGetValue(dueno, out var l) && (a.Banderas30 & 0x84) == 0 && !l.Contains(a.Id))
				l.Add(a.Id);
		}

		// RECUENTO (FUN_0040eb66, cuerpo FUN_0040eb82, tras el bucle de objetos): cada 26 ticks pone los topes de los 8 campamentos en 5000 y
		// cada edificio con vslot 0x320 = FUN_0040a2ac (tipos 0–10; mina, plataforma, campamento y grupo no) suma su almacén al de su dueño,
		// hasta 999999; luego el libro, las 0x1a8 de los edificios en su lugar de la lista, el poder y la victoria.
		void Recuento()
		{
			if (ContadorRecuento != 0)
			{
				ContadorRecuento--;
				return;
			}

			ContadorRecuento = 0x19;
			for (var d = 0; d < 8; d++)
				TopeFinanzas[d] = TopeMetal[d] = TopeCombustible[d] = 5000;
			// el registro +0x4c al empezar: (r & ~0x4000) | 0x3fc1; sin la Ground Units investigable (0) apaga 0x1/0x200/0x400/0x800, sin la Navy
			// Units (2) 0x1000/0x2000 y sin la Fire Defense (4) 0x800/0x2000 (DAT_004d40f8)
			for (var d = 0; d < 8; d++)
			{
				var r = Registro504[d] & ~0x4000u | 0x3fc1;
				if ((investigable[d] & 1) == 0)
					r = r & 0xffff0000 | (ushort)((ushort)r & 0xf1fe);
				if ((investigable[d] >> 2 & 1) == 0)
					r &= ~0x3000u;
				if ((investigable[d] >> 4 & 1) == 0)
					r &= ~0x2800u;
				Registro504[d] = r;
			}

			// cada edificio de la lista (0x60: tipos 0–12): sus topes (0x320 = FUN_0040a2ac, tipos 0–10) y, con 0x134 (FUN_00454a67, dueño < 8),
			// apaga la falta que cubre: casa 0x40 · fábrica según +0x48 (0 → 0x1, 1 → 0x200, 2 → 0x400, 3 → 0x800) · fundición 0x100 · astillero
			// según +0x48 (0x13 → 0x1000, 0x14 → 0x2000) · refinería 0x80
			foreach (var e in Edificios.Where(e => e.Tipo <= 12))
			{
				var dueno = e.Dueno;
				if (e.Tipo <= 10 && dueno < 8)
				{
					TopeFinanzas[dueno] = System.Math.Min(TopeFinanzas[dueno] + Datos.Edificios.AlmacenFinanzas[e.Tipo], 999999);
					TopeMetal[dueno] = System.Math.Min(TopeMetal[dueno] + Datos.Edificios.AlmacenMetal[e.Tipo], 999999);
					TopeCombustible[dueno] = System.Math.Min(TopeCombustible[dueno] + Datos.Edificios.AlmacenCombustible[e.Tipo], 999999);
				}

				var bit = e.Tipo switch
				{
					0 => 0x40u,
					1 => (byte)e.Encargo switch { 0 => 1u, 1 => 0x200u, 2 => 0x400u, 3 => 0x800u, _ => 0u },
					2 => 0x100u,
					3 => (byte)e.Encargo switch { 0x13 => 0x1000u, 0x14 => 0x2000u, _ => 0u },
					5 => 0x80u,
					_ => 0u,
				};
				if (dueno < 8)
					Registro504[dueno] &= ~bit;
			}

			Diplo.Recuento();                    // FUN_004161c4 (la cola de diplomacia)
			RecuentoGruposDeControl?.Invoke();   // FUN_00422401 (los grupos de control del jugador)

			// cierre del libro cada 21 recuentos: tendencia = (ingreso − gasto)/100 (LibroRecursos.Cerrar) y sus avisos 0x363–0x365
			if (ContadorCierre != 0)
				ContadorCierre--;
			else
			{
				ContadorCierre = 0x14;
				for (var d = 0; d < 8; d++)
				{
					Libros[d].Cerrar(new Logica.Economia.CajaRecursos(Finanzas[d], Metal[d], Combustible[d]));
					// tendencia bajo −(stock / 1000): 0x363 finanzas (retardo 0), 0x364 combustible (5), 0x365 metal (10), vida 100
					if (Libros[d].Tendencia(Logica.Economia.Recurso.Finanzas) < Finanzas[d] / -1000)
						Avisar(0x363, d, 100, 0xffff, 0);
					if (Libros[d].Tendencia(Logica.Economia.Recurso.Combustible) < Combustible[d] / -1000)
						Avisar(0x364, d, 100, 0xffff, 5);
					if (Libros[d].Tendencia(Logica.Economia.Recurso.Metal) < Metal[d] / -1000)
						Avisar(0x365, d, 100, 0xffff, 10);
				}
			}

			CampamentosYPoder();

			// edificios en el orden del archivo, con +0x30 & 4 en 0: vslot 0xf0 (FUN_004547cf: +0x22 = +0x20, +0x20 = 0) y 0x1a8. Hoy la
			// 0x1a8 de las CASAS (FUN_00461377): var 0x14 hasta 0 → 10, +0x30 &= ~0x800 y abono de finanzas civiles (+0x49) × 50 (los
			// civiles suben hasta 20) con su censo de conversión (CensoCasa); mina, campamento, grupo y radar con sus perillas; la producción
			// (FUN_0040c178, Fabrica) y el aeródromo; y el fuego 0x324 (+0x32 & 0x180).
			// lista de ADENTRO (antes de los edificios), en su orden: con +0x30 & 2 la revisión 0x390 (FUN_004191f2), si no con 0x800 el tóxico
			// 0x184 (FUN_00454e7d); el bulldozer (0x5c) limpia el bit 1 del registro 0x4c8504 de su dueño (0x134 = FUN_00454a67)
			foreach (var u in Adentro.ToArray())
			{
				if (((int)u.Movil.Banderas & 2) != 0)
					Revisar(u);
				else if (((int)u.Movil.Banderas & 0x800) != 0)
					Toxico(u);
				if (u.Dueno < 8)
					CuentaUnidades[u.Dueno]++;
				if (u.Tipo == 0 && u.Dueno < 8)
					Registro504[u.Dueno] &= ~1u;
			}

			foreach (var e in Edificios.ToArray())   // lo que entra durante el bucle va al frente (tras el cursor del exe no se visita)
			{
				if (e.Tipo <= 10 && e.Dueno < 8)   // 0x64: tipos 0–10
				{
					Registro504[e.Dueno] &= ~2u;
					CuentaEdificios[e.Dueno]++;
					if ((e.Banderas & 0x400000) != 0)
						AgraviosDeHuella(e);   // 0x2bc = FUN_0040acc7
				}

				if ((e.Banderas & 4) != 0)
					continue;
				(e.Palabra22, e.Palabra20) = (e.Palabra20, 0);
				if (e.Tipo == 0 && casas.TryGetValue(e.Id, out var c))
				{
					if (c.Productor.Tick())
					{
						CensoCasa(e, c);
						c.Objeto.BanderasObjeto &= ~0x800;
						Abonar(c.Objeto.Dueno, Logica.Economia.Recurso.Finanzas, c.Productor.Entregar());
					}
				}
				else if (e.Tipo == 12)
					TickMina(e);
				// 0x1a8 de la plataforma (11) = FUN_0040deea: el sonido 0x35 en su punto 0xbc y, solo en el editor (DAT_004d6678 & 8), borrarla
				// si su huella no es toda del mismo tile; en la partida no cambia nada más
				else if (e.Tipo == 11)
					SonarEn(0x35, e.Centro(Mundo), 0x1c);
				else if (e.Tipo == 13 && DespachoEnRecuento)
					DespacharIA(e);   // 0x1a8 del campamento = FUN_00426757
				else if (e.Tipo == 14 && GruposEnRecuento)
					TickGrupo(e);           // 0x1a8 del grupo = FUN_004289bf
				else if (e.Tipo == 7 && RadarEnRecuento)
					RadarRecuento(e);       // 0x1a8 del radar = FUN_0040e3d7
				else if (Fabrica.Corre(e.Tipo))
				{
					var enFrontera = e.Frontera != 0;   // la 0x1a8 entera no corre desde el recuento siguiente al que llegó a la frontera
					Fabrica.Tick(e, this);
					if (e.Tipo == 4 && !enFrontera)
						Aerodromo(e);           // FUN_0040dd74 sigue tras FUN_0040c178 aunque la producción haya llegado a la frontera en esta llamada
				}
				if ((e.Banderas & 0x1800000) != 0)   // +0x32 & 0x180: el fuego (0x324 = FUN_0040bf01)
					e.Arder(efectosGolpeEdificio);
			}

			NivelPuestoYVictoria();
		}
	}
}
