using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LOS GOLPES: daño a unidades y edificios, sus efectos por clase, la muerte sumergida y el aviso de ataque.
	public sealed partial class Partida
	{
		/// <summary>Golpe directo (0x178) sin atacante a un objeto por su id (unidad del archivo, defensa, edificio), para las pruebas.</summary>
		public void GolpearObjeto(uint id, int danio) => Golpear(PorId(id), danio, null);

		/// <summary>Golpe directo a un edificio (0x178) sin atacante, para las pruebas de destrucción.</summary>
		public void GolpearEdificio(uint id, int danio) => Golpear(EdificiosPorId[id], danio, null);

		void Golpear(object o, int danio, IAtacante atacante)
		{
			if ((o is Quieto { EsUnidad: false } q && EdificiosPorId.TryGetValue(q.Id, out var ed) ? ed : o as Unidades.Edificio) is { } edificio)
			{
				edificio.Golpe(danio, atacante, efectosGolpeEdificio);
				return;
			}

			if (o is Avion av)
			{
				GolpeAvion(av, danio, atacante);   // 0x178 = FUN_00419724 del avión en vuelo que corre
				return;
			}

			if (UnidadDe(o) is not { } u)
			{
				if (o is Quieto { EsUnidad: true } qu && CuerpoDe(qu) is { } c)
				{
					c.Movil.Banderas = (Movil.Estado)qu.BanderasObjeto;   // +0x30 es uno solo: el del Quieto
					c.Golpe(danio, atacante, qu.Tipo >= 45 ? efectosGolpeVuelo : qu.Tipo is >= 39 and <= 43 ? efectosGolpeDefensa
						: qu.Tipo == 44 ? efectosGolpeSumergido : efectosGolpe);
					qu.BanderasObjeto = (int)c.Movil.Banderas;
					if (qu.Tipo is >= 39 and <= 43 && c.Trabajos.Enlace<object>(4) is { } base_)   // FUN_00416a84: el mismo golpe a su base (0x1f4(4) → 0x178)
						Golpear(base_, danio, atacante);
					return;
				}

				FronteraCombate++;   // unidad del archivo de otra clase (avión, barco, defensa): sin vida en el Motor
				return;
			}

			if (Unidad.Defensa(u.Tipo))   // FUN_00416a84: el golpe genérico con su muerte FUN_00416a1e y el mismo golpe a su base (enlace 4)
			{
				u.Golpe(danio, atacante, efectosGolpeDefensaMotor);
				if (u.Trabajos.Enlace<object>(4) is { } baseU)
					Golpear(baseU, danio, atacante);
				return;
			}

			u.Golpe(danio, atacante, u.Tipo == 44 ? efectosGolpeSumergido : efectosGolpe);   // el submarino sumergido que corre: su muerte FUN_00470a39
		}

		Unidad.EfectosGolpe efectosGolpeDefensaMotor => efectosGolpeDefensaMotorCache ??= new Unidad.EfectosGolpe
		{
			Guerra = (v, a) => EnGuerra(v.Dueno, a.Dueno),
			Voz = VozDe,
			Puntuacion = (v, a) => Puntuar(a.Dueno, 5, v.Tipo, Palabra(v.Movil?.Px ?? 0, v.Movil?.Py ?? 0), v.Dueno),   // FUN_004628d2(atacante, 5, tipo, +0x10, dueño)
			Morir = u => MuereArmaMontada(u, true),
		};

		Unidad.EfectosGolpe efectosGolpeDefensaMotorCache;

		Unidad.EfectosGolpe efectosGolpe => efectosGolpeCache ??= new Unidad.EfectosGolpe
		{
			Guerra = (v, a) => EnGuerra(v.Dueno, a.Dueno),
			Voz = VozDe,
			Puntuacion = (v, a) => Puntuar(a.Dueno, 5, v.Tipo, Palabra(v.Movil?.Px ?? 0, v.Movil?.Py ?? 0), v.Dueno),   // FUN_004628d2(atacante, 5, tipo, +0x10, dueño)
			Morir = Morir,
		};

		Unidad.EfectosGolpe efectosGolpeCache;

		// la defensa montada (39–43): el golpe genérico con su muerte 0x244 = FUN_00416a1e(1)
		Unidad.EfectosGolpe efectosGolpeDefensa => efectosGolpeDefensaCache ??= new Unidad.EfectosGolpe
		{
			Guerra = (v, a) => EnGuerra(v.Dueno, a.Dueno),
			Voz = VozDe,
			Puntuacion = (v, a) => Puntuar(a.Dueno, 5, v.Tipo, Palabra(v.Movil?.Px ?? 0, v.Movil?.Py ?? 0), v.Dueno),   // FUN_004628d2(atacante, 5, tipo, +0x10, dueño)
			Morir = u => MuereArmaMontada(deCuerpo[u], true),
		};

		Unidad.EfectosGolpe efectosGolpeDefensaCache;

		// el sumergido (44): el golpe genérico con su muerte 0x244 = FUN_00470a39(1)
		Unidad.EfectosGolpe efectosGolpeSumergido => efectosGolpeSumergidoCache ??= new Unidad.EfectosGolpe
		{
			Guerra = (v, a) => EnGuerra(v.Dueno, a.Dueno),
			Voz = VozDe,
			Puntuacion = (v, a) => Puntuar(a.Dueno, 5, v.Tipo, Palabra(v.Movil?.Px ?? 0, v.Movil?.Py ?? 0), v.Dueno),   // FUN_004628d2(atacante, 5, tipo, +0x10, dueño)
			Morir = MorirSumergido,
		};

		Unidad.EfectosGolpe efectosGolpeSumergidoCache;

		/// <summary>0x244 del sumergido = FUN_00470a39(1): el efecto diferido 0x24 (5 veces, capa 1, espera 2) en su punto y FUN_00418b98 (abortar,
		/// +0x30 |= 4, a la cola, aviso de la muerte de su tipo); no suelta celda ni reserva, sin 0x78, fragmentos ni cráter.</summary>
		void MorirSumergido(Unidad u) => MorirSumergido(u, true);

		void MorirSumergido(Unidad u, bool explota)
		{
			var m = u.Movil;
			if (explota)
				Efectos.Efecto.CrearDiferido(EfectosGlobales, 0x24, 5, (short)m.Px, (short)m.Py, 1, 0x40, 2, 0, Mundo.Ancho * 24, Mundo.Alto * 24);
			u.Abortar();
			m.Banderas |= (Movil.Estado)4;
			object enCola = deCuerpo.TryGetValue(u, out var q) ? q : u;
			if (!Cola.Contains(enCola))
				Cola.Add(enCola);
			if (explota)
				AvisoDeMuerte(u, m.Celda);   // FUN_00418b98(1): el aviso de la muerte de su tipo; con 0, sin aviso
			PuntuarBaja(u.Tipo, u.Dueno, m.Px, m.Py);   // FUN_00418b98 → FUN_00462d1d(2, tipo)
		}

		/// <summary>vslot 0x348 = FUN_0041963c (todas las unidades) al golpear en guerra: avisa al dueño de la víctima en su celda según la clase
		/// del ATACANTE: de tierra (0x2c: 0–18, 29–43) 0xf0 vida 30 · avión en vuelo (0x38: 45–53) 0xf2 vida 45 · submarino (0x3c: 44) 0xf3
		/// vida 35 · barco (0x30: 19–27) 0xf1 vida 40; el resto (28) nada. No avisa a una víctima en vuelo atacada por quien la puede
		/// alcanzar en el aire (0x48: 5, 22, 23, 40, 46–50, 53). Valores de las vslots medidos en el exe.</summary>
		/// <summary>FUN_00418b98 con aviso (param_1 ≠ 0): el aviso de la muerte de su tipo (tabla +0x3e; 0x31a si su vslot 0x78 es verdadera),
		/// vida 3, en la celda dada (+0x34). Para las muertes que pasan por FUN_00418b98 fuera de Morir (p. ej. el avión que se estrella).</summary>
		internal void AvisoDeMuerte(Unidad u, int celda) =>
			AvisarCerca(AvisoMuerte(u.Tipo, (uint)u.Movil.Banderas), u.Dueno, 3, celda);

		/// <summary>El aviso de FUN_00418b98 al morir: 0x31a si su vslot 0x78 es verdadera (<see cref="Unidad.BombaAtomica"/>), si no el de su tipo (+0x3e).</summary>
		public static int AvisoMuerte(int tipo, uint banderas) => Unidad.BombaAtomica(tipo, banderas) ? 0x31a : Datos.Avisos.Muerte[tipo];

		void ReporteAtaque(Unidad v, IAtacante a) => ReporteAtaque(v.Tipo, v.Dueno, v.Movil.Celda, a);

		void ReporteAtaque(int tipoV, int duenoV, int celdaV, IAtacante a)
		{
			if (tipoV is >= 45 and <= 53 && a.Tipo is 5 or 22 or 23 or 40 or (>= 46 and <= 50) or 53)
				return;
			var (id, vida) = a.Tipo switch
			{
				<= 18 or (>= 29 and <= 43) => (0xf0, 0x1e),
				>= 45 and <= 53 => (0xf2, 0x2d),
				44 => (0xf3, 0x23),
				>= 19 and <= 27 => (0xf1, 0x28),
				_ => (0, 0),
			};
			if (id != 0)
				AvisarCerca(id, duenoV, vida, celdaV);
		}

		Unidad.EfectosGolpe efectosGolpeVuelo => efectosGolpeVueloCache ??= new Unidad.EfectosGolpe
		{
			Guerra = (v, a) => EnGuerra(v.Dueno, a.Dueno),
			Voz = VozDe,
			Puntuacion = (v, a) => Puntuar(a.Dueno, 5, v.Tipo, Palabra(v.Movil?.Px ?? 0, v.Movil?.Py ?? 0), v.Dueno),   // FUN_004628d2(atacante, 5, tipo, +0x10, dueño)
			Morir = Derribar,
		};

		Unidad.EfectosGolpe efectosGolpeVueloCache;
	}
}
