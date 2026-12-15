using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// EL SUBMARINO Y EL TIRO A BLANCOS EN EL AGUA: puntería por clase, elección de blanco, inmersión, torpedo y las unidades sumergidas.
	public sealed partial class Partida
	{
		// ── SUBMARINO ──────────────────────────────────────────────────────────────────────────────────────────────────────────────

		const int ArmaTorpedo = 0x15;

		/// <summary>vslot 0x30: ¿barco? (unidades 19–27; ni el sumergido 44 ni los edificios).</summary>
		static bool EsBarco(object o) => EsUnidad(o) && Tipo(o) is >= 19 and <= 27;

		/// <summary>vslot 0x168 del submarino = FUN_004700c4: la LÍNEA por agua (FUN_0045b735 con el conjunto de los barcos DAT_004c8c58, de su
		/// celda a la del blanco con las diferencias envueltas) y la distancia en celdas (FUN_0043121b) entre 1 y el alcance del torpedo.</summary>
		bool ATiroSubmarino(Unidad u, object b)
		{
			if (b == null)
				return false;
			int a = u.Movil.Celda, c = CeldaDe(b), ax = a & 0xff, ay = a >> 8;
			var linea = Logica.Terreno.Linea.Despejada(ax, ay, DeltaPx(ax, c & 0xff, Mundo.Ancho), DeltaPx(ay, c >> 8, Mundo.Alto),
				(x, y) => Mundo.Pasable(19, x, y));
			if (!linea)
				return false;
			var d = (byte)Mundo.Distancia(c & 0xff, c >> 8, ax, ay);
			return d != 0 && d <= Datos.Armas.Alcance[ArmaTorpedo];
		}

		/// <summary>El torpedo de proa (0x33c = FUN_0041a123 con el arma 0x15, el rumbo dado, la boca de la tabla +0x2a y la recarga +0x72).</summary>
		void DispararTorpedo(Unidad u, object blanco, int rumbo)
		{
			if ((short)u.RecargaTorpedo != 0)
				return;
			var boca = Datos.Unidades.Boca[u.Tipo];
			Proyectil33c(u, ArmaTorpedo, u.Movil.Px, u.Movil.Py, Px(blanco), rumbo, boca[0], boca[1], boca[2]);
			var r = Datos.Armas.Registro[ArmaTorpedo];
			u.RecargaTorpedo = (short)(r[0xc] | r[0xd] << 8);
		}

		/// <summary>El barrido del submarino (0x328 = FUN_00470569, con la cuenta ya en 50 y "quiere bajar" apagado): candidatos (0x14c); si hay,
		/// su elección (0x154 = FUN_0047036d) y, mejorado (+0x30 &amp; 0x8000), el torpedo de proa (0x4a4 = FUN_0047026d); sin "quiere bajar", el
		/// sonar (0x4a0 = FUN_0047012e). El ping es presentación.</summary>
		internal void BarrerSubmarino(Unidad u)
		{
			var c = Candidatos(u);
			if (c.Count != 0)
			{
				ElegirSubmarino(u, c);
				if (((int)u.Movil.Banderas & 0x8000) != 0)
					BlancoDeProa(u, c);
			}

			if (((int)u.Movil.Banderas & 0x20000000) == 0)
				foreach (var o in Sumergidos)   // FUN_0047012e: el primer sumergido enemigo (0xe0) a ≤ la visión del 21 (0x49c = FUN_004700a3, DAT_004b98d9)
					if (o is IOcupante oc && EnGuerra(u.Dueno, oc.Dueno)
					    && (byte)Mundo.Distancia(CeldaDe(o) & 0xff, CeldaDe(o) >> 8, u.Movil.Celda & 0xff, u.Movil.Celda >> 8) <= Datos.Unidades.Vision[21])
					{
						u.Movil.Banderas |= (Movil.Estado)0x20000000;
						break;
					}
		}

		// 0x150 = FUN_004550ec(rol, &tope): el blanco del rol, salvo que esté más lejos que el tope (lo suelta); si está armado, el tope pasa a
		// su distancia
		object Conservar(Unidad u, int rol, ref short tope)
		{
			if (u.Trabajos.Enlace<object>(rol) is not { } b)
				return null;
			var d = (short)DistanciaPx(u, b);
			if (tope < d)
			{
				u.Trabajos.Desenlazar(rol);
				return null;
			}

			if (EsUnidad(b) && Unidad.Armada(Tipo(b)))
				tope = d;
			return b;
		}

		/// <summary>ELECCIÓN del submarino (0x154 = FUN_0047036d): conserva sus blancos (0x150: rol 0 con tope alcance del torpedo · 24 + 12, los
		/// roles 5, 0x17 y 0x18 con 360) y recorre los candidatos (distancia FUN_004313d7): los que no son "comunes" (0x28) van al 0x17 si
		/// vuelan (0x38) o al 0x18 si están sumergidos (0x3c), el más cercano; de los comunes, el armado se avista (FUN_00422fa2) y va al 5 si
		/// está más cerca (uno sin armar solo si el 5 no está armado; cada uno pone "quiere bajar") y, si es barco (0x30) entre 24 px y el tope,
		/// al 0 con la misma regla; los topes bajan solo con los armados. El 0 hallado va también al 5.</summary>
		void ElegirSubmarino(Unidad u, List<object> c)
		{
			bool Armado(object o) => EsUnidad(o) && Unidad.Armada(Tipo(o));
			short t0 = (short)(Datos.Armas.Alcance[ArmaTorpedo] * 0x18 + 0xc), t5 = 0x168, t17 = 0x168, t18 = 0x168;
			var e0 = Conservar(u, 0, ref t0);
			var e5 = Conservar(u, 5, ref t5);
			var e17 = Conservar(u, 0x17, ref t17);
			var e18 = Conservar(u, 0x18, ref t18);
			foreach (var o in c)
			{
				var d = (short)DistanciaPx(u, o);
				if (EsUnidad(o) && Tipo(o) >= 44)   // no común (0x28)
				{
					if (Tipo(o) >= 45)
					{
						if (d < t17)
							(t17, e17) = (d, o);
					}
					else if (d < t18)
						(t18, e18) = (d, o);
					continue;
				}

				var armado = Armado(o);
				if (armado)
					AvistarObjeto(u.Dueno, o);
				if (d < t5 && (armado || e5 == null || !Armado(e5)))
				{
					u.Movil.Banderas |= (Movil.Estado)0x20000000;
					e5 = o;
					if (armado)
						t5 = d;
				}

				if (EsBarco(o) && d < t0 && d > 0x17 && (armado || e0 == null || !Armado(e0)))
				{
					e0 = o;
					if (armado)
						t0 = d;
				}
			}

			if (e0 != null)
			{
				u.Trabajos.Enlazar(0, e0);
				e5 = e0;
			}

			if (e5 != null)
				u.Trabajos.Enlazar(5, e5);
			if (e17 != null)
				u.Trabajos.Enlazar(0x17, e17);
			if (e18 != null)
				u.Trabajos.Enlazar(0x18, e18);
		}

		/// <summary>TORPEDO DE PROA del mejorado (0x4a4 = FUN_0047026d): entre los candidatos barcos (0x30) a más de 24 px y menos que el
		/// alcance del torpedo · 24 + 1, con el rumbo hacia ellos igual al de la tabla DAT_004ba3ec por el rumbo del casco, el último hallado
		/// (uno sin armar no reemplaza a uno armado; un armado baja el tope a su distancia) va al enlace 1.</summary>
		void BlancoDeProa(Unidad u, List<object> c)
		{
			bool Armado(object o) => EsUnidad(o) && Unidad.Armada(Tipo(o));
			var tope = (short)(Datos.Armas.Alcance[ArmaTorpedo] * 0x18 + 1);
			object sel = null;
			foreach (var o in c)
			{
				var d = (short)DistanciaPx(u, o);
				if (!EsBarco(o) || d >= tope || d <= 0x17 || RumboA(u, o) != Datos.Barcos.ReposoLanzador[u.Movil.Rumbo])
					continue;
				if (!Armado(o) && sel != null && Armado(sel))
					continue;
				sel = o;
				if (Armado(o))
					tope = d;
			}

			if (sel != null)
				u.Trabajos.Enlazar(1, sel);
		}

		/// <summary>0x498 = FUN_0046fe6f: el submarino CAMBIA DE OBJETO. A flote (21) → uno nuevo de tipo 44 (FUN_00417936(0x2c)): su celda de la
		/// rejilla de tierra queda vacía (FUN_00455e85(…, 0)), entra segundo a la lista de sumergidos y, si su blanco del enlace 0 es un
		/// sumergido (0x3c), el viejo lo suelta. Sumergido (44) → uno de tipo 21: ocupa su celda en la rejilla y entra segundo a la lista de
		/// tierra (su 0x14 es el dibujo). El nuevo copia id, posición, sprite, rumbos, dueños, palabras, vida, nombre, XP, combustible,
		/// recargas, pila, variables y enlaces, la celda (+0x34), meta +0x48 = la siguiente (+0x5c), el destino y el paso; +0x69 = 0, contador
		/// +0x70 = 5, la recarga del torpedo +0x72, sin lista de puntos, banderas = las viejas &amp; 0x742ffeff. FUN_0047389d pasa la selección y
		/// los grupos de control del jugador (presentación) y el miembro del grupo de la IA (el mismo id). El viejo se queda sin pila, variables
		/// ni enlaces y va a la cola de bajas (0x248, +0x30 |= 4): al salir del juego, los demás sueltan sus enlaces a él (no se pasan al nuevo).</summary>
		void CambiarSubmarino(Unidad viejo)
		{
			var m0 = viejo.Movil;
			var tipo = viejo.Tipo == 21 ? 44 : 21;
			var m = new Movil(Mundo, Ocupacion, tipo, m0.Celda & 0xff, m0.Celda >> 8, ocupar: false) { Dueno = viejo.Dueno };
			m.CopiarDe(m0);
			m.Banderas = (Movil.Estado)((int)m0.Banderas & 0x742ffeff);
			var dueno = viejo.Dueno;
			m.EnGuerra = otro => EnGuerra(dueno, otro.Dueno);
			if (viejo.Tipo == 21)
			{
				Ocupacion.Vaciar(m0.Celda);
				if (viejo.Trabajos.Enlace<object>(0) is { } e0 && EsUnidad(e0) && Tipo(e0) == 44)
					viejo.Trabajos.Desenlazar(0);
			}

			var u = new Unidad(tipo, m)
			{
				Id = viejo.Id, Dueno = viejo.Dueno, DuenoOriginal = viejo.DuenoOriginal, Vida = viejo.Vida, Sprite = viejo.Sprite, Nombre = viejo.Nombre,
				Recarga = viejo.Recarga, CuentaBarrido = viejo.CuentaBarrido, Torreta = 5, RecargaTorpedo = viejo.RecargaTorpedo,
			};
			u.Xp.Restaurar(viejo.Xp.NivelDef, viejo.Xp.XpDef, viejo.Xp.NivelOf, viejo.Xp.XpOf);
			m.IdObjeto = u.Id;
			u.Trabajos.Importar(viejo.Trabajos.Pila(), viejo.Trabajos.Variables(), viejo.Trabajos.Enlaces());
			viejo.Trabajos.Importar(System.Array.Empty<int>(), System.Array.Empty<(int, int)>(), System.Array.Empty<(int, object)>());
			Cablear(u);
			Unidades.Add(u);
			Objetos[u.Id] = m;
			if (tipo == 44)
			{
				m.SumergidoEn = SumergidoConMeta;
				Sumergidos.Insert(System.Math.Min(1, Sumergidos.Count), m);
				if (dueno == Local)
					SonarEn(0x32, m0.Celda);   // al sumergirse, del local: el sonido 0x32 en su celda
			}
			else
			{
				Ocupacion.Poner(m.Celda, m);
				Tierra.Insert(System.Math.Min(1, Tierra.Count), u);
			}

			m0.Banderas |= (Movil.Estado)4;
			if (!Cola.Contains(viejo))
				Cola.Add(viejo);
		}

		/// <summary>El movimiento sumergido (44) de un Movil restaurado de una partida guardada.</summary>
		internal void ArmarSumergido(Movil m) => m.SumergidoEn = SumergidoConMeta;

		/// <summary>FUN_00470f1e para el movimiento del sumergido: el de esa celda y su meta (+0x48).</summary>
		(IOcupante, int)? SumergidoConMeta(int celda)
		{
			var (x, y) = Mundo.Envolver(celda & 0xff, celda >> 8);
			var o = SumergidoEn(x | y << 8);
			return o switch
			{
				Movil mv => (mv, mv.Meta),
				Quieto q => (q, CuerpoDe(q)?.Movil.Meta ?? (archivoQuietos.TryGetValue(q.Id, out var a) ? a.U48 : 0)),
				_ => null,
			};
		}

		/// <summary>Bucle de objetos (FUN_0041c084) sobre la lista de SUMERGIDOS: corren los submarinos creados en la partida (los del archivo,
		/// Quietos, no corren).</summary>
		void TickSumergidos()
		{
			foreach (var o in Sumergidos.ToArray())
				if (o is Movil mv && UnidadDe(mv) is { } u)
					u.Tick();
		}

		/// <summary>FUN_00470f1e: el primer sumergido de su lista en esa celda.</summary>
		object SumergidoEn(int celda) => Sumergidos.FirstOrDefault(o => CeldaDe(o) == celda);

		/// <summary>FUN_0041a9f8: rumbo de 16 hacia el blanco por el delta toroidal en píxeles (0xff si coinciden).</summary>
		int RumboA(Unidad u, object b)
		{
			var (bx, by) = Px(b);
			return Logica.Unidades.Rumbo.DesdeDelta(DeltaPx(u.Movil.Px, bx, Mundo.Ancho * 24), DeltaPx(u.Movil.Py, by, Mundo.Alto * 24));
		}
	}
}
