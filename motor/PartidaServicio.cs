using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// EL SERVICIO DE LAS UNIDADES: refinería, tanquero, reabastecer, regar y repostar.
	public sealed partial class Partida
	{
		Generador.ListaCursor<Unidades.Edificio> listaGlobal;

		/// <summary>La lista global de edificios (DAT_004c83a0) con su cursor (DAT_004c83a8), que comparten el generador y los buscadores que lo mueven.</summary>
		public Generador.ListaCursor<Unidades.Edificio> ListaGlobal => listaGlobal ??= new Generador.ListaCursor<Unidades.Edificio>(Edificios);

		/// <summary>FUN_0040e645: el último edificio del tipo y del dueño (en el orden de la lista) cuya entrada (vslot 0xb4; la de agua 0xb8
		/// para los barcos 0x13–0x1c) alcanza la unidad con costo de ruta bajo el tope; cada hallazgo baja el tope a su costo.</summary>
		public Unidades.Edificio BuscarEdificio(int tipoUnidad, int tipoEdificio, int origen, int tope, int dueno)
		{
			if (listaGlobal != null)
				listaGlobal.Cursor = listaGlobal.Count;   // recorre toda la lista global: el cursor DAT_004c83a8 queda en la cola
			Unidades.Edificio hallado = null;
			var agua = tipoUnidad is > 0x12 and < 0x1d;
			foreach (var e in Edificios)
			{
				if (e.Tipo != tipoEdificio || (byte)e.Dueno != (byte)dueno)
					continue;
				var punto = agua ? e.PuntoAgua(Mundo) : e.Entrada(Mundo);
				if (Mundo.CostoRuta(tipoUnidad, origen, punto, tope, out var costo))
				{
					hallado = e;
					tope = costo & 0xff;
				}
			}

			return hallado;
		}

		// vslot 0x448 = FUN_0042e194: con más combustible en el campamento que el tanque lleno del tipo y el tanque bajo un tercio, busca
		// refinería (FUN_0042e126: la del enlace 9 si está en su zona, si no la más cercana propia a < 50 de ruta, que pasa al enlace 9);
		// con ella se detiene (0x39c) y va (FUN_0042dfd7: destino = su entrada de tierra, enlace 9, trabajos 0x28 y GoDest).
		/// <summary>FUN_0042e126: la refinería del enlace 9 si está en su zona; si no, la propia más cercana a &lt; 50 de ruta (FUN_0040e645 con la
		/// locomoción de la unidad), que pasa al enlace 9.</summary>
		Unidades.Edificio BuscarRefineria(Unidad u)
		{
			var celda = u.Movil.Celda;
			var refineria = u.Trabajos.Enlace<Unidades.Edificio>(Logica.Unidades.TrabajosCombate.EnlaceRefineria);
			if (refineria == null || !Mundo.Zonas.Misma(celda & 0xff, celda >> 8, refineria.X, refineria.Y))
				refineria = BuscarEdificio(u.Tipo, 5, celda, 0x32, u.Dueno);
			if (refineria != null)
				u.Trabajos.Enlazar(Logica.Unidades.TrabajosCombate.EnlaceRefineria, refineria);
			return refineria;
		}

		/// <summary>FUN_0042dfd7: destino = la entrada de tierra de la refinería, enlace 9, trabajos 0x28 y GoDest.</summary>
		void IrARefineria(Unidad u, Unidades.Edificio refineria)
		{
			if (refineria == null)
				return;
			var (destino, apila) = Logica.Unidades.TrabajosCombate.IrARefineria(Unidad.DeTierra(u.Tipo), () => refineria.Entrada(Mundo), () => refineria.PuntoAgua(Mundo));
			u.Movil.Destino = destino;
			u.Trabajos.Enlazar(Logica.Unidades.TrabajosCombate.EnlaceRefineria, refineria);
			foreach (var t in apila)
				u.Trabajos.Empujar(t);
		}

		/// <summary>Trabajo 0x28 = vslot 0x444 = FUN_0042e069. Con la recarga +0x54 en 0: sin refinería en el enlace 9, con el tanque lleno (+0x52 =
		/// el de la tabla) o sin combustible del campamento para el costo del arma 0x30 (0x11c(2, costo): aviso 0xfc) saca el trabajo; si no, cobra el costo (0x128) y lanza un proyectil del arma 0x30 desde la refinería (+0x10/+0x12) hacia la
		/// unidad, con ella de atacante (al llegar, 0x2d0 le sube el combustible), y la recarga pasa a la del arma. Con recarga, la baja en 1.</summary>
		void RepostarEnRefineria(Unidad u)
		{
			const int arma = 0x30;
			if ((short)u.Recarga != 0)
			{
				u.Recarga = (short)(u.Recarga - 1);
				return;
			}

			var r = Datos.Armas.Registro[arma];
			var costo = r[8] | r[9] << 8;
			var refineria = u.Trabajos.Enlace<Unidades.Edificio>(Logica.Unidades.TrabajosCombate.EnlaceRefineria);
			if (refineria == null || (ushort)u.Movil.Combustible == Datos.Unidades.CostoCombustible[u.Tipo]
				|| FaltaCombustible(u.Dueno, costo))
			{
				u.Trabajos.Sacar();
				return;
			}

			((IPartidaFabrica)this).Cobrar(u.Dueno, Logica.Economia.Recurso.Combustible, costo);
			var (ox, oy) = Px(refineria.Objeto);
			var p = Logica.Unidades.Proyectil.Disparar(Datos.Armas.Proyectil(arma), ox, oy, u.Movil.Px, u.Movil.Py, Azar, EfectoProyectil,
				Mundo.Ancho * 24, Mundo.Alto * 24);
			Proyectiles.Insert(System.Math.Min(1, Proyectiles.Count), new Disparo { P = p, Arma = arma, Atacante = u });
			u.Recarga = (short)(r[0xc] | r[0xd] << 8);
		}

		/// <summary>Opción de partida 0x4c835b &amp; 8 (servicios a aliados): el tanquero y el camión de gas reabastecen también a los aliados.</summary>
		public bool ServiciosAliados;

		/// <summary>Espera entre cargas y descargas del tanquero: DAT_004bc98c (la recarga del arma 0x31).</summary>
		const int ArmaPetroleo = 0x31;

		/// <summary>0x2a del tanquero = FUN_00466276: con la espera +0x54 en 0: sin plataforma (enlace 8) o con la carga +0x70 + 1000 &gt;
		/// 7999, saca el trabajo; si no, carga += 1000 y un proyectil del arma 0x31, sin atacante, de la plataforma al tanquero, y la espera
		/// vuelve a la recarga del arma. Con espera, la baja 1.</summary>
		void CargarTanquero(Unidad u)
		{
			if ((short)u.Recarga != 0)
			{
				u.Recarga = (short)(u.Recarga - 1);
				return;
			}

			var plataforma = u.Trabajos.Enlace<object>(8);
			if (plataforma == null || 7999 < (ushort)u.Torreta + 1000)
			{
				u.Trabajos.Sacar();
				return;
			}

			u.Torreta = (ushort)(u.Torreta + 1000);
			var (ox, oy) = Px(plataforma);
			Lanzar(null, ArmaPetroleo, ox, oy, u.Movil.Px, u.Movil.Py);
			var r = Datos.Armas.Registro[ArmaPetroleo];
			u.Recarga = (short)(r[0xc] | r[0xd] << 8);
		}

		/// <summary>0x2c del tanquero = FUN_00466302: con la espera +0x54 en 0: sin refinería (enlace 10), TskAbort. Vacío (+0x70 = 0): si
		/// trae grupo (enlace 0x12) con +0x48 ≠ 6 sale de él (FUN_00426d0e); con combustible &gt; 1500 (la capacidad del tanquero − 500) saca
		/// el trabajo; si no, enlace 9 = la refinería y el trabajo pasa a repostar (0x28). Con carga: −1000, abona 1000 de combustible a su
		/// campamento (0x124) y un proyectil del arma 0x31, sin atacante, del tanquero a la refinería; la espera vuelve a la recarga del arma.
		/// Con espera, la baja 1.</summary>
		void DescargarTanquero(Unidad u)
		{
			if ((short)u.Recarga != 0)
			{
				u.Recarga = (short)(u.Recarga - 1);
				return;
			}

			var refineria = u.Trabajos.Enlace<object>(10);
			if (refineria == null)
			{
				u.Abortar();
				return;
			}

			if ((short)u.Torreta == 0)
			{
				if (u.Trabajos.Enlace<Unidades.Edificio>(0x12) is { } g && (byte)g.Encargo != 6)
					u.Movil.Banderas = (Movil.Estado)SalirDelGrupo(u.Trabajos, u.Id, (int)u.Movil.Banderas, u.Movil, u);
				if (Datos.Unidades.CostoCombustible[19] - 500 < (ushort)u.Movil.Combustible)
				{
					u.Trabajos.Sacar();
					return;
				}

				u.Trabajos.Enlazar(Logica.Unidades.TrabajosCombate.EnlaceRefineria, refineria);
				u.Trabajos.Reemplazar(0x28);
				return;
			}

			u.Torreta = (ushort)(u.Torreta - 1000);
			Abonar(u.Dueno, Logica.Economia.Recurso.Combustible, 1000);
			var (rx, ry) = Px(refineria);
			Lanzar(null, ArmaPetroleo, u.Movil.Px, u.Movil.Py, rx, ry);
			var r = Datos.Armas.Registro[ArmaPetroleo];
			u.Recarga = (short)(r[0xc] | r[0xd] << 8);
		}

		/// <summary>0x438 = FUN_0042de42(blanco): sin blanco o con su combustible igual a la capacidad de su tabla, falso. Sin combustible en el
		/// campamento para un tiro de su arma (0x11c: avisa 0xfc), falso. Si no: el blanco recibe la palabra 0x200; a menos de 3 celdas de su
		/// meta (+0x5c) queda inmóvil (FUN_0045480a); a tiro (0x168): con la recarga +0x54 la baja; si no, cobra el tiro y le dispara el
		/// proyectil con el BLANCO de atacante (el impacto le carga combustible, 0x2d0), y la recarga vuelve a la del arma; verdadero. Fuera de
		/// tiro, lo que dé acercarse (0x460).</summary>
		bool PasoReabastecer(Unidad u, object o)
		{
			var b = UnidadDe(o) ?? (o is Quieto { EsUnidad: true } q ? CuerpoDe(q) : null);   // la del archivo que no corre: su cuerpo
			if (o == null)
				return false;
			if (b == null)
			{
				u.AFrontera(0x438);
				return false;
			}

			if ((ushort)b.Movil.Combustible == Datos.Unidades.CostoCombustible[b.Tipo])
				return false;
			var arma = u.ArmaActual;
			var r = Datos.Armas.Registro[arma];
			var costo = r[8] | r[9] << 8;
			if (FaltaCombustible(u.Dueno, costo))
				return false;
			b.Movil.Palabras.Poner(0x200);
			var c = u.Movil.Celda;
			if ((byte)Mundo.Distancia(c & 0xff, c >> 8, b.Movil.Siguiente & 0xff, b.Movil.Siguiente >> 8) < 3)
			{
				b.Movil.Palabras.Poner(0x100);   // FUN_0045480a
				b.Movil.Banderas |= Movil.Estado.Inmovil;
			}

			if (!ATiro(u, o))
				return u.Acercarse(o);
			if ((short)u.Recarga != 0)
			{
				u.Recarga = (short)(u.Recarga - 1);
				return true;
			}

			((IPartidaFabrica)this).Cobrar(u.Dueno, Logica.Economia.Recurso.Combustible, costo);
			Lanzar(b, arma, u.Movil.Px, u.Movil.Py, b.Movil.Px, b.Movil.Py);
			u.Recarga = (short)(r[0xc] | r[0xd] << 8);
			return true;
		}

		/// <summary>0xa0 = FUN_00454b1d(a, o) con el resto del filtro del ocio del tanquero (FUN_0047308d): al objeto le falta combustible (0x9c
		/// = FUN_00419369: unidades 0–38, 44 y aviones; defensas y edificios, falso) y es del mismo dueño o, con la opción de servicios a
		/// aliados, aliado (0xd8 = FUN_004119d2: bit 0 de la diplomacia); no reparte combustible (0x54: Gas Truck y tanquero) y está en su
		/// misma zona (FUN_00430ce6).</summary>
		bool AceptaReabastecer(Unidad a, object o)
		{
			if (!EsUnidad(o) || Tipo(o) is >= 39 and <= 43)
				return false;
			var comb = o switch { Quieto q => cuerpos.TryGetValue(q, out var cq) ? cq.Movil.Combustible : q.Combustible, _ => UnidadDe(o)?.Movil.Combustible ?? 0 };
			if (!Logica.Unidades.CamionCisterna.Necesita((ushort)comb, Datos.Unidades.CostoCombustible[Tipo(o)]))
				return false;
			var d = ((IPartidaFabrica)this).DuenoDe(o);
			if (d != a.Dueno && !(ServiciosAliados && a.Dueno < 8 && d < 8 && (diplomacia[a.Dueno * 8 + d] & 1) != 0))
				return false;
			if (Tipo(o) is 2 or 19)
				return false;
			var c = CeldaDe(o);
			return Mundo.Zonas.Misma(a.Movil.Celda & 0xff, a.Movil.Celda >> 8, c & 0xff, c >> 8);
		}

		/// <summary>vslot 0xf8 del objeto (FUN_004547ea: la bandera en las dos palabras +0x20/+0x22); falso si el objeto no corre en el Motor.</summary>
		bool PonerPalabra(object o, ushort b)
		{
			switch (ObjetoDeRejilla(o))
			{
				case Unidades.Edificio e:
					var w = new Logica.Unidades.EstadoObjeto { Actual = e.Palabra20, Anterior = e.Palabra22 };
					w.Poner(b);
					(e.Palabra20, e.Palabra22) = (w.Actual, w.Anterior);
					return true;
				case var x when UnidadDe(x) is { } un:
					un.Movil.Palabras.Poner(b);
					return true;
				case Quieto { EsUnidad: true } q when CuerpoDe(q) is { } c:   // la del archivo que no corre: en su cuerpo
					c.Movil.Palabras.Poner(b);
					return true;
				default:
					return false;
			}
		}

		/// <summary>vslot 0x16c(1): vida menor que la máxima de su tabla (edificios FUN_0040bd21, unidades FUN_0041960b).</summary>
		// medido igual al exe (docs/diferenciales.tsv): FUN_004288ce (grupo y campamento: 0)
		bool Danado(object o) => ObjetoDeRejilla(o) switch
		{
			Unidades.Edificio e => e.Tipo < Datos.Edificios.VidaMax.Length && (ushort)e.Vida < Datos.Edificios.VidaMax[e.Tipo],
			var x when UnidadDe(x) is { } un => un.Vida < un.VidaMax,
			Quieto q when CuerpoDe(q) is { } c => c.Vida < c.VidaMax,
			_ => false,
		};

		/// <summary>vslot 0x170 del edificio = FUN_0040bd52(cantidad): la vida sube la cantidad sin pasar de la máxima; si arde (+0x32 &amp;
		/// 0x180), quita sus partes de fuego (0x31c = FUN_0040be53: 0x228 con 0x84, 0x85 y 0x86), suelta el enlace 0x19 y +0x32 &amp;= 0xfe7f.</summary>
		void RegarEdificio(Unidades.Edificio e, int cantidad)
		{
			if (e.Tipo >= Datos.Edificios.VidaMax.Length)
				return;
			var max = Datos.Edificios.VidaMax[e.Tipo];
			e.Vida = (uint)(ushort)e.Vida + (uint)cantidad < max ? (ushort)(e.Vida + cantidad) : max;
			if ((e.Banderas >> 16 & 0x180) == 0)
				return;
			e.Partes.RemoveAll(x => x.Tipo is 0x84 or 0x85 or 0x86);
			e.Trabajos.Desenlazar(0x19);
			e.Banderas &= ~(0x180u << 16);
		}

		/// <summary>El objeto de la rejilla de ocupación tal como lo enlaza el Motor: el edificio en lugar de su objeto quieto.</summary>
		object ObjetoDeRejilla(object o) => o is Quieto { EsUnidad: false } q && EdificiosPorId.TryGetValue(q.Id, out var e) ? e : o;

		/// <summary>vslot 0x2d0 = FUN_0041943c (igual en los tipos 0–44): +0x30 &amp;= ~0x4000 y el combustible sube la cantidad, sin pasar del
		/// tanque lleno de la tabla.</summary>
		bool Repostar(Camion c, int dueno)
		{
			var lleno = Datos.Unidades.CostoCombustible[1];
			if (!((uint)lleno < (uint)Combustible[dueno & 7] && c.Movil.Combustible < lleno / 3))
				return false;
			var celda = c.Movil.Celda;
			var refineria = c.Trabajos.Enlace<Unidades.Edificio>(Logica.Unidades.TrabajosCombate.EnlaceRefineria);
			if (refineria == null || !Mundo.Zonas.Misma(celda & 0xff, celda >> 8, refineria.X, refineria.Y))
				refineria = BuscarEdificio(1, 5, celda, 0x32, dueno);
			if (refineria == null)
				return false;
			c.Trabajos.Enlazar(Logica.Unidades.TrabajosCombate.EnlaceRefineria, refineria);
			c.Movil.Detener();
			var (destino, apila) = Logica.Unidades.TrabajosCombate.IrARefineria(true, () => refineria.Entrada(Mundo), () => refineria.PuntoAgua(Mundo));
			c.Movil.Destino = destino;
			c.Trabajos.Enlazar(Logica.Unidades.TrabajosCombate.EnlaceRefineria, refineria);
			foreach (var t in apila)
				c.Trabajos.Empujar(t);
			return true;
		}

		/// <summary>FUN_00454e7d (vslot 0x184): con la variable 0xe en 0 termina (0x180 = FUN_00454e6e: +0x31 &amp;= ~8, borra 0xe); si no, la
		/// baja en 1 y la vida pierde un vigésimo.</summary>
		static void Toxico(Unidad u)
		{
			var v = u.Trabajos.Leer(0xe);
			if (v == 0)
			{
				u.Movil.Banderas &= ~(Movil.Estado)0x800;
				u.Trabajos.Borrar(0xe);
				return;
			}

			u.Trabajos.Fijar(0xe, v - 1);
			u.Vida = (ushort)(u.Vida - u.Vida / 20);
		}
	}
}
