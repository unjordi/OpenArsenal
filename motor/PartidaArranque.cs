using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	/// <summary>Lo que FUN_0044f772 lee del perfil del jugador local (los globales del .apf cargado).</summary>
	public sealed class PerfilDePartida
	{
		public string Nombre = "";                   // DAT_004d4062 → registro +0x15
		public byte Comandante, BaseNombres;         // DAT_004d40aa / DAT_004d40ab → +4 / +5
		public byte Color;                           // DAT_004d40a8 → +2
		public sbyte Generosidad, Valentia, Lealtad; // DAT_004d40b8 / b9 / ba
		public byte Rango, Ideologia;                // DAT_004d40ac / DAT_004d40ad → +0x49 / +0x4a
	}

	public sealed partial class Partida
	{
		/// <summary>0x4c835b &amp; 2: la partida empezó con la opción DAT_004ca120 &amp; 8 (FUN_0044f772).</summary>
		public bool PartidaReanudada;

		/// <summary>FUN_0044f772, al empezar a jugar la partida: FUN_0044f712 (<see cref="ArrancarPartida"/>; lo demás es la cola de órdenes
		/// de red), el color de cada campamento = su índice y, en el editor (DAT_004d6678 &amp; 8), revela el mapa (FUN_00431008) y nada más.
		/// Si no, el registro del jugador local toma el perfil: nombre, comandante y base de nombres; su color el del perfil y el campamento
		/// de ese índice el del local; la personalidad (FUN_0045d8a0, <see cref="AplicarPersonalidad"/>); rango e ideología; el umbral de
		/// reparación (DAT_004d3649, +0x3f); la velocidad (FUN_0044dad1 con DAT_004d35fd); los nombres de las unidades (FUN_0044f0e2). Con la
		/// opción DAT_004ca120 &amp; 8, <see cref="PartidaReanudada"/>; sin ella, la niebla (FUN_0043108e), la diplomacia (FUN_004118f1) y, con
		/// rangos (DAT_004c835a &amp; 0x80), el ejército de las CPU (FUN_0044f203) y los veteranos del local (FUN_0044f117, que llegan con el
		/// comando 0x19 al ciclo siguiente). Las tablas de
		/// color de la paleta (FUN_0046bb23 / FUN_0046baf4) son presentación.</summary>
		public void EmpezarPartida(PerfilDePartida perfil, int velocidad, byte umbralReparacionLocal, bool editor, bool reanudada, bool conRangos,
			System.Collections.Generic.IReadOnlyList<(byte Tipo, byte NivelOf, byte NivelDef, ushort Nombre)> veteranos = null)
		{
			ArrancarPartida();
			for (var j = 0; j < 8; j++)
				color[j] = (byte)j;
			if (editor)
			{
				Revelar();
				return;
			}

			var l = Local;
			Diplo.FijarIdentidad(l, perfil.Nombre, perfil.Comandante, perfil.BaseNombres);
			(comandante[l], baseNombres[l]) = (perfil.Comandante, perfil.BaseNombres);
			color[l] = perfil.Color;
			color[perfil.Color & 7] = (byte)l;
			(PerfilGenerosidad, PerfilValentia, PerfilLealtad) = (perfil.Generosidad, perfil.Valentia, perfil.Lealtad);
			AplicarPersonalidad();
			rangoJefe[l] = perfil.Rango;
			Diplo.FijarRango(l, perfil.Rango);
			Diplo.FijarNacionIdeologia(l, nacion[l], perfil.Ideologia);
			umbralReparacion[l] = umbralReparacionLocal;
			FijarVelocidad(velocidad);
			NombresAlEmpezar();
			if (reanudada)
			{
				PartidaReanudada = true;
				return;
			}

			ReiniciarNiebla();
			ReiniciarDiplomacia();
			if (conRangos)
			{
				DesplegarEjercito();
				DesplegarVeteranos(veteranos);
			}
		}

		/// <summary>El registro de jugador de j que fija FUN_0044f772: color (+2), comandante (+4), base de nombres (+5), lealtad (+0x3c),
		/// cautela (+0x3d), altruismo (+0x3e), umbral de reparación (+0x3f), rango (+0x49) e ideología (+0x4a).</summary>
		public int[] RegistroDeJugador(int j) => new int[]
		{
			color[j], comandante[j], baseNombres[j], Diplo.Lealtad(j), Diplo.Cautela(j), altruismo[j], umbralReparacion[j], rangoJefe[j],
			Diplo.Ideologia(j),
		};

		/// <summary>El nombre (+0x28) de cada objeto de las listas de tierra, vuelo, sumergidos y adentro, en su orden.</summary>
		public System.Collections.Generic.IEnumerable<int> NombresDeLasListas() =>
			Tierra.Concat(Vuelo).Concat(Sumergidos).Concat(Adentro).Select(o => o switch
			{
				Quieto q => archivoQuietos.TryGetValue(q.Id, out var aq) ? aq.Nombre : 0,
				Avion a => a.Nombre,
				_ => UnidadDe(o)?.Nombre ?? 0,
			});

		/// <summary>FUN_0044f0e2: rearma las bolsas de nombres (FUN_004432ef) y, por las listas de tierra, vuelo, sumergidos y adentro en su
		/// orden (FUN_0044f05a), cada objeto sin nombre (defensas) queda en 0, el que está en la lista de la base de su dueño (+5) la conserva
		/// y la quita de la bolsa (FUN_00443356), y el de fuera sortea uno nuevo (FUN_0044331a).</summary>
		public void RearmarNombres() => NombresAlEmpezar();

		void NombresAlEmpezar()
		{
			if (Nombres == null)
				return;
			RearmarBolsasNombres();
			foreach (var o in Tierra.Concat(Vuelo).Concat(Sumergidos).Concat(Adentro).ToList())
			{
				if (o is Quieto q)
				{
					if (q.Dueno < 8 && archivoQuietos.TryGetValue(q.Id, out var aq))
					{
						var n = Nombres.AlCargar(baseNombres[q.Dueno], aq.Nombre, Unidad.SinNombre(q.Tipo), Azar);
						aq.Nombre = (ushort)n;
						if (cuerpos.TryGetValue(q, out var cq))
							cq.Nombre = n;
					}
					continue;
				}

				if (o is Avion a)
				{
					if (a.Dueno < 8)
						a.Nombre = Nombres.AlCargar(baseNombres[a.Dueno], a.Nombre, false, Azar);
					continue;
				}

				if (UnidadDe(o) is { Dueno: < 8 } u)
					u.Nombre = Nombres.AlCargar(baseNombres[u.Dueno], u.Nombre, Unidad.SinNombre(u.Tipo), Azar);
			}
		}
	}
}
