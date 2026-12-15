using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LOS CAMPAMENTOS: poder, nivel, puesto, victoria, casas, agravios y el mapa revelado.
	public sealed partial class Partida
	{
		// campamentos presentes: borra puesto, poder y cuentas; con +0x4c & 6 == 2 (sin unidades armadas ni bulldozer desde el recuento anterior)
		// cae, |= 4 (aviso al local con retardo 5: 0x11a si es él, si no 0x11b + color; si es el local: revela el mapa FUN_00431008, Fin y la cuenta de
		// la victoria en 0x1e); si no, |= 2; y borra su fila de agravios (FUN_00411a9a). Luego las listas de tierra, vuelo y sumergidos en su
		// orden, sin +0x30 & 4: poder += 0x10c, unidades + 1, con +0x30 & 0x800 el tóxico 0x184 (tierra y vuelo); en tierra el bulldozer (0x5c)
		// apaga 0x1 | 0x2 y la falta de su obra (var 0xb: 0 casa 0x40 · 2 fundición 0x100 · 5 refinería 0x80) y la unidad armada (0x8c) 0x2.
		void CampamentosYPoder()
		{
			for (var d = 0; d < 8; d++)
			{
				if (!presente[d])
					continue;
				Puesto[d] = Poder[d] = CuentaUnidades[d] = CuentaEdificios[d] = 0;
				if ((Registro504[d] & 6) == 2)
				{
					Registro504[d] |= 4;
					Avisar(d == Local ? 0x11a : color[d] + 0x11b, Local, 0, 0xffff, 5);
					if (d == Local)
					{
						Revelar();
						Fin = true;
						ContadorVictoria = 0x1e;
					}
				}
				else
					Registro504[d] |= 2;
				System.Array.Clear(Agravios, d * 8, 8);
			}

			foreach (var o in Tierra.ToArray())
			{
				var (tipo, dueno, banderas) = Datos30(o);
				if ((banderas & 4) != 0 || dueno >= 8)
					continue;
				Poder[dueno] += Fuerza(o);
				CuentaUnidades[dueno]++;
				if ((banderas & 0x800) != 0)
					ToxicoDe(o);
				if (tipo == 0)
				{
					Registro504[dueno] &= ~3u;
					var u = CuerpoODe(o);
					if (u != null && u.Trabajos.TryLeer(0xb, out var obra))
						Registro504[dueno] &= (short)obra switch { 0 => ~0x40u, 2 => ~0x100u, 5 => ~0x80u, _ => ~0u };
				}
				else if (Unidad.Armada(tipo))
					Registro504[dueno] &= ~2u;
			}

			foreach (var o in Vuelo.ToArray())
			{
				var (_, dueno, banderas) = Datos30(o);
				if ((banderas & 4) != 0 || dueno >= 8)
					continue;
				Poder[dueno] += Fuerza(o);
				CuentaUnidades[dueno]++;
				if ((banderas & 0x800) != 0)
					ToxicoDe(o);
			}

			foreach (var o in Sumergidos.ToArray())
			{
				var (_, dueno, banderas) = Datos30(o);
				if ((banderas & 4) != 0 || dueno >= 8)
					continue;
				Poder[dueno] += Fuerza(o);
				CuentaUnidades[dueno]++;
			}
		}

		// tipo, dueño (+0x1c) y +0x30 de un objeto de una lista de unidades
		(int Tipo, int Dueno, int Banderas) Datos30(object o) => o switch
		{
			Camion c => (1, c.Cuerpo.Dueno, (int)c.Movil.Banderas),
			Movil m when UnidadDe(m) is { } u => (u.Tipo, u.Dueno, (int)m.Banderas),
			Quieto q => (q.Tipo, q.Dueno, q.BanderasObjeto),
			Unidad u => (u.Tipo, u.Dueno, (int)u.Movil.Banderas),
			Avion a => (a.Tipo, a.Dueno, (int)a.Banderas),
			_ => (-1, 0xff, 4),
		};

		Unidad CuerpoODe(object o) => o is Quieto q ? CuerpoDe(q) : UnidadDe(o);

		void ToxicoDe(object o)
		{
			if (CuerpoODe(o) is { } u)
			{
				Entrar(o, u);   // la del archivo que no corre: con las banderas del Quieto, que recibe las de vuelta
				Toxico(u);
				Salir(o, u);
			}
			else
				FronteraCombate++;   // unidad del archivo de otra clase sin cuerpo en el Motor
		}

		/// <summary>vslot 0x10c: FUN_00419890 = fuego (+0x10 de la tabla) × vida / vida máxima, + ¼ con +0x30 &amp; 0x8000, + (niveles def + of) ×
		/// eso / 10; transporte, portaaviones y aerodeslizador (25, 26, 28) = FUN_00466542: 0 con +0x30 &amp; 0x40 (vacío); si no, la mitad de la
		/// suma de lo que llevan (la lista de adentro, por FUN_00419028/FUN_00419040: el enlace 7 se lee con 0x1f4 y, si falta, queda el de la
		/// anterior) más la propia. Un avión en vuelo, con su registro vivo; los edificios valen 0 (FUN_0040c22f).</summary>
		public int Fuerza(object o)
		{
			int tipo, vida, banderas, niveles;
			var u = o is Quieto q0 && !cuerpos.ContainsKey(q0) || o is Avion ? null : CuerpoODe(o);
			if (u != null)
				(tipo, vida, banderas, niveles) = (u.Tipo, u.Vida, Datos30(o).Banderas, u.Xp.NivelDef + u.Xp.NivelOf);
			else if (o is Avion av)
				(tipo, vida, banderas, niveles) = (av.Tipo, av.Vida, (int)av.Banderas, av.NivelDef + av.NivelOf);
			else if (o is Quieto q && archivoUnidades.TryGetValue(q.Id, out var a))
				(tipo, vida, banderas, niveles) = (a.Tipo, a.Vida, q.BanderasObjeto, a.NivelDef + a.NivelOf);
			else
				return 0;
			var b = (int)((uint)Datos.Unidades.Fuego[tipo] * (uint)(ushort)vida / Datos.Unidades.VidaMax[tipo]);
			if ((banderas & 0x8000) != 0)
				b += b >> 2;
			var propia = niveles * b / 10 + b;
			if (tipo is not (25 or 26 or 28))
				return propia;
			if ((banderas & 0x40) != 0)
				return 0;
			var carga = 0;
			object e7 = null;
			foreach (var x in Adentro)
			{
				if (x.Trabajos.Enlace<object>(7) is { } e)
					e7 = e;
				if (ReferenceEquals(e7, o) || (u != null && (ReferenceEquals(e7, u) || ReferenceEquals(e7, u.Movil))) || (o is Quieto qt && e7 is Quieto q7 && q7.Id == qt.Id))
					carga += Fuerza(x);
			}

			return carga / 2 + propia;
		}

		// CENSO DE LA CASA (FUN_00461377 con la var 0x14 en 0): 0x144 = FUN_00454ccf(centro 0xbc, anillo 6) suma la fuerza (0x10c) de cada
		// objeto de la rejilla de ocupación en las 169 celdas de la espiral 0x4c9978 (DAT_004c9848[6] = 168) por su dueño; de los dueños
		// aliados (FUN_004119d2, el propio incluido) cuenta la suma, de los que están en guerra (FUN_00411a22) la suma y el mayor (el primero,
		// o el que supera al de antes). Con enemigos y sin aliados, 0x2c0 = FUN_00461244: puntúa los civiles (FUN_00462d1d, FUN_004628d2) y la
		// casa pasa al mayor (FUN_0040aa97). El aviso del minimapa (~FUN_0047b19e) es presentación.
		void CensoCasa(Unidades.Edificio e, Casa casa)
		{
			var suma = new int[8];
			var (cx, cy) = (e.Centro(Mundo) & 0xff, e.Centro(Mundo) >> 8);
			for (var i = 0; i <= 168; i++)
			{
				var (x, y) = Mundo.Envolver(cx + Logica.Terreno.Espiral.Celdas[i].X, cy + Logica.Terreno.Espiral.Celdas[i].Y);
				if (Ocupacion.En(x | y << 8) is not { } o)
					continue;
				var f = Fuerza(o);
				var d = ((IPartidaFabrica)this).DuenoDe(o);
				if (f != 0 && d < 8)
					suma[d] += f;
			}

			int aliados = 0, enemigos = 0, mayor = 8;
			for (var b = 0; b < 8; b++)
			{
				if (suma[b] == 0)
					continue;
				if (e.Dueno < 8 && (diplomacia[e.Dueno * 8 + b] & 1) != 0)
					aliados += suma[b];
				else if (e.Dueno < 8 && (diplomacia[e.Dueno * 8 + b] & 2) != 0)
				{
					if (enemigos == 0 || suma[mayor] < suma[b])
						mayor = b;
					enemigos += suma[b];
				}
			}

			if (enemigos != 0 && aliados == 0)
			{
				int px = e.Objeto?.Px ?? 0, py = e.Objeto?.Py ?? 0;   // 0x2c0 = FUN_00461244: el dueño pierde sus civiles (8), el nuevo los gana (7)
				PuntuarObjeto(e.Dueno, px, py, 8, casa.Productor.Civiles);
				Puntuar(mayor, 7, casa.Productor.Civiles, Palabra(px, py), e.Dueno);
				CambiarDuenoEdificio(e, mayor);   // FUN_0040aa97
				casa.Objeto.Dueno = mayor;
				SonarEn(mayor < 8 ? Diplo.Ideologia(mayor) < 3 ? 0x49 : 0x48 : 0x47, e.Centro(Mundo));   // por la ideología (+0x4a) del nuevo dueño
			}
		}

		// 0x2bc = FUN_0040acc7: cada dueño < 8 distinto del suyo que tenga territorio bajo su huella suma un agravio [él][dueño] y contacto
		void AgraviosDeHuella(Unidades.Edificio e)
		{
			var vistos = new bool[8];
			for (var j = 0; j < e.Huella; j++)
				for (var i = 0; i < e.Huella; i++)
				{
					var d = Territorio.Capa(e.X + i, e.Y + j) & 0xff;
					if (d != e.Dueno && d < 8)
						vistos[d] = true;
				}

			for (var a = 0; a < 8; a++)
				if (vistos[a] && e.Dueno < 8)
				{
					Agravios[a * 8 + e.Dueno]++;
					Contacto[a * 8 + e.Dueno] = 1;
				}
		}

		/// <summary>FUN_00431008: revela el mapa (el Auto Player del editor).</summary>
		public void RevelarMapa() => Revelar();

		// FUN_00431008: toda celda de la rejilla &= 0xfff (explorada)
		void Revelar()
		{
			for (var i = 0; i < Mundo.Ancho * Mundo.Alto; i++)
				Mundo.PonerIndice(i, (ushort)(Mundo.Celdas[i] & 0xfff));
		}

		// FUN_0041108d (Logica.Puntuacion.Dificultad.Niveles; sus avisos 0x36e / 0x36d al local), FUN_00410ff6
		// (Dificultad.Puestos) y la victoria: con la cuenta DAT_004c83b1 en 0 vuelve a 5 y, si ya acababa, sigue (si el local ya no está
		// derrotado ni todos los activos son sus aliados, Fin se apaga) o termina (FUN_0044dfba); si no, con todos los activos aliados del local
		// (FUN_00410fbf: presentes sin +0x4c & 4 con el bit 0 de [local][b], la alianza) avisa 0x119, revela el mapa, Fin y la cuenta en 0x1e.
		void NivelPuestoYVictoria()
		{
			var antes = Nivel[Local];
			var niveles = Logica.Puntuacion.Dificultad.Niveles(Poder, (i, j) => (diplomacia[i * 8 + j] & 2) != 0);
			var ahora = niveles[Local];
			if (ahora is >= 0 and < 3 && ahora < antes)
				Avisar(0x36e, Local, 300, 0xffff, 0);   // el aviso de parar la producción
			else if (ahora == 6 && antes <= 5)
				Avisar(0x36d, Local, 300, 0xffff, 0);   // "You cannot win"
			System.Array.Copy(niveles, Nivel, 8);
			var puestos = Logica.Puntuacion.Dificultad.Puestos(Poder);
			System.Array.Copy(puestos, Puesto, 8);
			if (ContadorVictoria != 0)
			{
				ContadorVictoria--;
				return;
			}

			ContadorVictoria = 5;
			var local = Local;
			if (Fin)
			{
				if ((Registro504[local] & 4) == 0 && !TodosAliados(local))
					Fin = false;
				else
					Terminada = true;
				return;
			}

			if (TodosAliados(local))
			{
				Avisar(0x119, local, 0, 0xffff, 5);
				Revelar();
				Fin = true;
				ContadorVictoria = 0x1e;
			}
		}

		bool TodosAliados(int p)
		{
			for (var b = 0; b < 8; b++)
				if (presente[b] && (Registro504[b] & 4) == 0 && (diplomacia[p * 8 + b] & 1) == 0)
					return false;
			return true;
		}
	}
}
