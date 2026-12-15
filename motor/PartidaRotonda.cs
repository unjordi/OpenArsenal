using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LA ROTONDA, EL BÚNKER Y SUS ARMAS MONTADAS: arranque, elección, entrega, carga del lanzador y el apuntado de la rotonda.
	public sealed partial class Partida
	{
		/// <summary>vslot 0x338 de la rotonda = FUN_00416768(rumbo): la parte 0x7f (0x220: veces 0, en (−11, −9) relativa, capa 2, dueño) con el
		/// rumbo en +0x22/+0x23 y rearmada con 0 veces y Siempre (FUN_004460e9 → FUN_00446073).</summary>
		void ParteRotonda(Unidades.Edificio b, int rumbo)
		{
			Efectos.Efecto.Crear(b.Partes, 0x7f, 0, -11, -9, 2, Efectos.Efecto.Relativo, (byte)b.Dueno, Mundo.Ancho * 24, Mundo.Alto * 24);
			var parte = b.Partes.Find(x => x.Tipo == 0x7f);   // 0x224 = FUN_00455c33: la primera con ese tipo
			parte.Ini = parte.Fin = (byte)rumbo;
			parte.Armar(0, Efectos.Efecto.Siempre);
		}

		/// <summary>vslot 0x304 de la rotonda = FUN_0041665e: +0x33 &amp;= ~0x40; con una unidad (su arma) en la esquina, nada. Si no: la CPU
		/// (0xe8 = FUN_004547b5: registro +1) elige (0x258 = FUN_0041663f → FUN_00416602: del plan de base de su campamento original, la entrada
		/// de su tipo y su celda) y, si no puede producirlo (FUN_0040ae3a), el encargo queda en 0xff; con encargo, la variable 0xc, pasos (10 y 9,
		/// 0x230), lo pagado en 0 y solo el trabajo 0x21; +0x33 |= 0x10.</summary>
		bool IPartidaFabrica.ArrancarRotonda(Unidades.Edificio e)
		{
			e.Banderas33 &= 0xbf;
			var esquina = Ocupacion.En(e.X | e.Y << 8);
			if (esquina != null && EsUnidad(esquina))
				return true;
			if (e.Dueno < 8 && cpu[e.Dueno])
			{
				e.Encargo = EleccionRotonda(e);
				if (!PuedeProducir(e.Dueno, e.Encargo))
				{
					e.Encargo = 0xff;
					return true;
				}
			}

			if (e.Encargo == 0xff)
				return true;
			var t = e.Trabajos;
			t.Fijar(0xc, (byte)e.Encargo);
			var pasos = Datos.Unidades.Pasos[e.Encargo];
			FijarPasos(t, e.Dueno, pasos);   // 0x230 = FUN_00455c98
			t.Fijar(0x10, 0);
			t.Fijar(0xf, 0);
			t.Fijar(0x11, 0);
			t.Empujar(OpenArsenal.Motor.Unidades.Fabrica.Producir);
			e.Banderas33 |= 0x10;
			return true;
		}

		// FUN_00416602(campamento original, tipo, celda): en el plan del campamento, la primera entrada de ese tipo de edificio en esa celda da
		// la unidad; si no hay, 0xff
		int EleccionRotonda(Unidades.Edificio e)
		{
			var j = e.DuenoOriginal;
			if (j is < 0 or >= 8)
				return 0xff;
			foreach (var (tipo, variante, pos) in planes[j] ?? new())
				if (tipo == e.Tipo && pos == (e.X | e.Y << 8))
					return variante;
			return 0xff;
		}

		// FUN_0040ae3a: con encargo, la tecnología requerida (0x138 = FUN_00454a97: +0x2f de la tabla, 0xff = ninguna) investigada y los tres
		// registros del dueño por ENCIMA del costo (metal, combustible, finanzas)
		bool PuedeProducir(int dueno, int tipo)
		{
			if (tipo == 0xff || dueno is < 0 or >= 8)
				return false;
			var tec = Datos.Unidades.Tecnologia[tipo];
			if (tec != 0xff && !((IPartidaFabrica)this).Investigado(dueno, tec))
				return false;
			return (uint)Metal[dueno] > Datos.Unidades.CostoMetal[tipo] && (uint)Combustible[dueno] > Datos.Unidades.CostoCombustible[tipo]
				&& (uint)Finanzas[dueno] > Datos.Unidades.CostoFinanzas[tipo];
		}

		/// <summary>vslot 0x2e4 de la rotonda = FUN_0041688d: rumbo = el de la unidad de su esquina, que sale del juego (0x248) devolviéndole
		/// sus celdas (0x330(ella)); si no hay, el de su parte 0x7f (+0x22), que se quita (0x228). Crea el arma del encargo en la celda 0xc0
		/// con ese rumbo (FUN_0041adfe → 0x268 = FUN_0041696d), el aviso del tipo es presentación, encargo 0xff y vacía sus variables (0x1f0).</summary>
		bool IPartidaFabrica.EntregarEnRotonda(Unidades.Edificio e)
		{
			if (!Unidad.Defensa(e.Encargo))
				return false;   // FUN_0041adfe con otro tipo: su alta es la de tierra, fuera de la rotonda (sin portar)
			var rumbo = 0;
			var esquina = Ocupacion.En(e.X | e.Y << 8);
			if (esquina != null && EsUnidad(esquina))
			{
				rumbo = esquina switch { Quieto q => q.Rumbo, Movil m => m.Rumbo, _ => 0 };
				SalirDelJuego(esquina);
				Reasignar(e, OcupanteDe(e));
			}
			else if (e.Partes.Find(x => x.Tipo == 0x7f) is { } parte)
			{
				rumbo = parte.Ini;
				e.Partes.RemoveAll(x => x.Tipo == 0x7f);   // 0x228 = FUN_00455c4d
			}

			CrearArmaMontada(e.Encargo, e.Dueno, e.DuenoOriginal, e.Salida(Mundo), rumbo);
			AvisarCerca(Datos.Unidades.AvisoDisponible[e.Encargo], e.Dueno, 5, e.X | e.Y << 8);   // "disponible", FUN_00442f90 en su celda +0x34
			e.Encargo = 0xff;
			e.Trabajos.BorrarVariables();
			return true;
		}

		/// <summary>vslot 0x2e4 del búnker = FUN_004164ec: 0x2a0 (FUN_004165a6: el arma montada de su celda, 0x164, sale del juego y el
		/// búnker recupera sus celdas, 0x330(él)); rumbo al azar de 16 (FUN_00471b0f); crea el encargo EN la celda del búnker (+0x34) con ese
		/// rumbo (FUN_0041adfe → 0x268 = FUN_0041696d); el aviso "disponible" del tipo (FUN_00442f90), encargo 0xff y vacía sus variables (0x1f0).</summary>
		bool IPartidaFabrica.EntregarEnBunker(Unidades.Edificio e)
		{
			if (!Unidad.Defensa(e.Encargo))
				return false;   // FUN_0041adfe con otro tipo: su alta es la de tierra, fuera del búnker (sin portar)
			var esquina = Ocupacion.En(e.X | e.Y << 8);
			if (esquina != null && EsUnidad(esquina))
			{
				SalirDelJuego(esquina);
				Reasignar(e, OcupanteDe(e));
			}

			var rumbo = Azar.Siguiente(0x10);
			CrearArmaMontada(e.Encargo, e.Dueno, e.DuenoOriginal, e.X | e.Y << 8, rumbo);
			AvisarCerca(Datos.Unidades.AvisoDisponible[e.Encargo], e.Dueno, 5, e.X | e.Y << 8);   // "disponible", FUN_00442f90
			e.Encargo = 0xff;
			e.Trabajos.BorrarVariables();
			return true;
		}

		/// <summary>FUN_00472ca4 a tiro: el proyectil del arma del carro (0xb0) desde él hacia el lanzador CON EL LANZADOR DE ATACANTE (así el
		/// impacto 0x2a/0x2b/0x2c lo arma: ClaseImpacto.Aviso), la recarga +0x54 del lanzador a 0x32 y TskAbort del carro; luego el relevo:
		/// un Cart (FUN_00417936(0x12)) con todo lo del carro desde +8 (memcpy: id, celda, rumbo, trabajos, enlaces, XP…) y vida 1; el carro
		/// pierde sus enlaces (+0x40 = 0), se detiene (0x39c), el Cart toma su celda (FUN_00455e85), entra a tierra con el cursor en el primero
		/// (FUN_004438e5: segundo) y el carro sale del juego (0x248). La selección (FUN_0047389d) y el dibujo 0x14 son presentación.</summary>
		void CargarLanzador(Unidad u, Unidad b)
		{
			var arma = Datos.Unidades.Arma[u.Tipo];
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), u.Movil.Px, u.Movil.Py, b.Movil.Px, b.Movil.Py,
				Azar, EfectoProyectil, Mundo.Ancho * 24, Mundo.Alto * 24);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma, Atacante = b });
			b.Recarga = 0x32;
			u.Abortar();

			var viejo = u.Movil;
			var m = new Movil(Mundo, Ocupacion, 0x12, viejo.Celda & 0xff, viejo.Celda >> 8, viejo.Rumbo, 0, false) { Dueno = viejo.Dueno };
			m.Importar(viejo.Exportar(), viejo.Puntos.ToArray());
			m.IdObjeto = viejo.IdObjeto;
			m.EnGuerra = viejo.EnGuerra;
			var c = new Unidad(0x12, m)
			{
				Dueno = u.Dueno, DuenoOriginal = u.DuenoOriginal, Vida = 1, Sprite = u.Sprite, Nombre = u.Nombre, Torreta = u.Torreta,
				Recarga = u.Recarga, EsperaTorreta = u.EsperaTorreta, CuentaBarrido = u.CuentaBarrido, Id = u.Id,
			};
			c.Xp.Restaurar(u.Xp.NivelDef, u.Xp.XpDef, u.Xp.NivelOf, u.Xp.XpOf);
			c.Xp.Mejorada = u.Xp.Mejorada;
			var (pila, vars) = (u.Trabajos.Pila().ToArray(), u.Trabajos.Variables().ToArray());
			c.Trabajos.Importar(pila, vars, u.Trabajos.Enlaces().ToArray());
			u.Trabajos.Importar(pila, vars, System.Array.Empty<(int, object)>());
			Cablear(c);
			viejo.Detener();
			Ocupacion.Poner(m.Celda, m);
			Unidades.Add(c);
			Tierra.Insert(System.Math.Min(1, Tierra.Count), c);
			Objetos[c.Id] = m;
			SalirDelJuego(u);
		}

		/// <summary>Las listas de la fase 6 de la IA (FUN_00423f06) para el apuntado de la rotonda: en el orden de la lista de edificios
		/// (DAT_004c83a0), las rotondas (8) del dueño y los edificios de otros (0x64, verdadero en todos) con los que está en guerra
		/// (FUN_00411a22). Lo llama la fase 6 (Partida.Fase6 = FUN_00423f06).</summary>
		public void ApuntarRotonda(int dueno)
		{
			var vivos = Edificios.Where(e => (e.Banderas & 4) == 0).ToList();
			ApuntarRotonda(vivos.Where(e => e.Dueno == dueno && e.Tipo == 8).Cast<object>().ToList(),
				vivos.Where(e => e.Dueno != dueno && e.Tipo <= 10 && EnGuerra(dueno, e.Dueno)).Select(OcupanteDe).ToList());   // 0x64: tipos 0–10
		}

		/// <summary>APUNTADO DE LA ROTONDA = FUN_00423c25(rotondas, enemigos) (Logica.Campamento.Decisiones.ApuntarRotonda): las armas montadas
		/// (0x164) sin blanco en el enlace 0; blancos A = los avistados del campamento del dueño de la primera arma vivos (+0x30 &amp; 0x84 = 0),
		/// que no vuelan (0x38) y con 0x98 o 0xe4, y de los enemigos, por tipo (ClasificarBlancoRotonda): fábrica, astillero, aeródromo y tech a
		/// A; HQ, plataforma y mina nunca; los demás su arma montada a A o, sin ella, el edificio a B. En bucle (FUN_00423b32): el par (arma,
		/// blanco) a tiro (0x168) de menor distancia de celdas (FUN_0043121b &amp; 0xff, primero el menor estricto) MAYOR que 5, primero en A y
		/// luego en B; el arma toma el blanco en su enlace 0 (0x200) y sale; el blanco sale de A o, si no estaba, de B.</summary>
		public void ApuntarRotonda(IList<object> rotondas, IList<object> enemigos)
		{
			var armas = new List<object>();
			foreach (var r in rotondas)
				if (ArmaMontada(r) is { } arma && EnlaceDe(arma, 0) == null)
					armas.Add(arma);
			if (armas.Count == 0)
				return;
			var dueno = ((IPartidaFabrica)this).DuenoDe(armas[0]);
			var a = new List<object>();
			var b = new List<object>();
			if (Avistados.TryGetValue(dueno, out var ids))
				foreach (var id in ids)
					if (PorId(id) is var o && o is not uint && (Banderas30(o) & 0x84) == 0 && !Vuela(o) && (Ocupado98(o) || AliadoDeSuEnlace3(o)))
						a.Add(o);
			foreach (var e in enemigos)
			{
				var montada = ArmaMontada(e);
				switch (Logica.Campamento.Decisiones.ClasificarBlancoRotonda(Tipo(e), montada != null))
				{
					case Logica.Campamento.Decisiones.BlancoRotonda.A: a.Add(e); break;
					case Logica.Campamento.Decisiones.BlancoRotonda.ArmaMontadaA: a.Add(montada); break;
					case Logica.Campamento.Decisiones.BlancoRotonda.B: b.Add(e); break;
				}
			}

			for (;;)
			{
				var par = MejorParRotonda(armas, a) ?? MejorParRotonda(armas, b);
				if (par is not var (arma, blanco))
					break;
				EnlazarObjeto(arma, 0, blanco);
				armas.Remove(arma);
				if (!a.Remove(blanco))
					b.Remove(blanco);
			}
		}

		// FUN_00423b32: el primer par de menor distancia (entre los 0xbc: el centro de un edificio) estrictamente, > 5 y a tiro
		(object, object)? MejorParRotonda(List<object> armas, List<object> blancos)
		{
			(object, object)? mejor = null;
			var tope = 0x7fff;
			int Bc(object o) => o is Quieto { EsUnidad: false } q && EdificiosPorId.TryGetValue(q.Id, out var e) ? CentroDe(e) : CentroDe(o);   // 0xbc
			foreach (var x in armas)
			{
				var cx = Bc(x);
				foreach (var y in blancos)
				{
					if (!ATiroObjeto(x, y))
						continue;
					var cy = Bc(y);
					var d = Mundo.Distancia(cx & 0xff, cx >> 8, cy & 0xff, cy >> 8) & 0xff;
					if (d < tope && d > 5)
					{
						mejor = (x, y);
						tope = d;
					}
				}
			}

			return mejor;
		}

		// 0x164 del búnker/rotonda = FUN_004164ca: el objeto de su celda que no es él (las unidades: 0x164 = FUN_0040c22f, ninguno)
		object ArmaMontada(object o) =>
			(o is Quieto { EsUnidad: false } q && EdificiosPorId.TryGetValue(q.Id, out var eq) ? eq : o as Unidades.Edificio) is { Tipo: 6 or 8 } e
			&& Ocupacion.En(e.X | e.Y << 8) is { } x && EsUnidad(x) ? x : null;

		static int Banderas30(object o) => o switch
		{
			Quieto q => q.BanderasObjeto, Movil m => (int)m.Banderas, Unidad u => (int)u.Movil.Banderas, Unidades.Edificio e => (int)e.Banderas,
			Avion av => (int)av.Banderas, _ => 0x84,
		};

		// 0x38: verdadero en los aviones en vuelo (45–54); 0x98: unidades 0–38 y 44 = FUN_0042cf55 (+0x30 &amp; 0xc04100), defensas 39–43 y
		// edificios = 1, aviones en vuelo = 0 (vtables medidas)
		static bool Vuela(object o) => (EsUnidad(o) || o is Avion) && Tipo(o) is >= 45 and <= 54;

		static bool Ocupado98(object o) => !(EsUnidad(o) || o is Avion) || Tipo(o) switch
		{
			>= 39 and <= 43 => true,
			>= 45 and <= 54 => false,
			_ => (Banderas30(o) & 0xc04100) != 0,
		};

		// 0xe4 = FUN_0045476f: con enlace 3, ¿es aliado suyo (0xd8 = FUN_0045472d → FUN_004119d2, bit 0 de la diplomacia)?
		bool AliadoDeSuEnlace3(object o)
		{
			if (EnlaceDe(o, 3) is not { } x)
				return false;
			int d1 = ((IPartidaFabrica)this).DuenoDe(o), d2 = ((IPartidaFabrica)this).DuenoDe(x);
			return d1 < 8 && d2 < 8 && (diplomacia[d1 * 8 + d2] & 1) != 0;
		}

		// 0x168 = FUN_00419e62 de las unidades (a tiro con su arma; Partida.ATiro) con cualquier objeto del Motor detrás del arma
		bool ATiroObjeto(object arma, object b) => UnidadDe(arma) is { } u ? ATiro(u, b) : ATiroQuieto(arma, b);

		bool ATiroQuieto(object arma, object b)
		{
			var armaT = Unidad.Arma(Tipo(arma), Banderas30(arma));
			if (b == null || armaT == 0)
				return false;
			var medio = MedioBlanco(b);
			var (ax, ay) = Px(arma);
			var (bx, by) = Px(b);
			var d = System.Math.Max(System.Math.Abs(DeltaPx(ax, bx, Mundo.Ancho * 24)), System.Math.Abs(DeltaPx(ay, by, Mundo.Alto * 24)));
			return (d & 0xffff) - (short)medio <= (short)(Datos.Armas.Alcance[armaT] * 0x18);
		}

		// la parte del blanco que FUN_00419e62 resta a la distancia: 0xc en una unidad (0x24); en un edificio, su lado (tabla 0x4b7cd6 + tipo·0x40)
		// · 0xc − 0xc; el campamento (13) y el grupo (14) tienen lado 0 en esa tabla (medido) → −0xc
		static int MedioBlanco(object b) => EsUnidad(b) || b is Avion ? 0xc
			: (Tipo(b) is var t && t >= 0 && t < Datos.Edificios.Huella.Length ? Datos.Edificios.Huella[t] : 0) * 0xc - 0xc;
	}
}
