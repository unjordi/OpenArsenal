using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// EL AERÓDROMO: sus blancos, el enlace de un objeto, las plazas de aterrizaje.
	public sealed partial class Partida
	{
		// el resto de la 0x1a8 del aeródromo (FUN_0040dd74) tras la producción (FUN_0040c178): baja el terreno de su punto de salida (0xc4,
		// FUN_004329fc), sus blancos (0x160 = FUN_00455549) y la var 0x1d: en 0 vuelve a 0x3c y reparte las plazas (0x338 = FUN_0040db09); si no,
		// baja 1
		void Aerodromo(Unidades.Edificio e)
		{
			var c = e.PuntoSalida(Mundo);
			BajarTerreno(c & 0xff, c >> 8);
			BlancosAerodromo(e);
			var v = e.Trabajos.Leer(0x1d);
			if ((short)v == 0)
			{
				e.Trabajos.Fijar(0x1d, 0x3c);
				Plazas(e);
			}
			else
				e.Trabajos.Fijar(0x1d, v - 1);
		}

		object EnlaceDe(object o, int rol) => o switch
		{
			Unidades.Edificio b => b.Trabajos.Enlace<object>(rol),
			Camion cm => cm.Trabajos.Enlace<object>(rol),
			Movil m when UnidadDe(m) is { } u => u.Trabajos.Enlace<object>(rol),
			Unidad u => u.Trabajos.Enlace<object>(rol),
			Avion av => av.Trabajos.Enlace<object>(rol),   // el avión en vuelo corre con sus propios enlaces
			Quieto q => ((IPartidaFabrica)this).Enlace(q, rol, out var x) ? x : null,
			_ => null,
		};

		// 0x160 = FUN_00455549 (Logica.Unidades.DefensaAerodromo.Blancos): con avistados en su campamento, el aéreo (0x38: tipos 45–53) más cercano
		// a su centro (0xbc) bajo 25, o bajo 50 si su enlace 3 es de su dueño a < 20 del aeródromo, va al enlace 0x10; el de tierra más cercano
		// bajo 15 (30 si es CPU) al enlace 0; los elegidos salen de los avistados; sin elegido, el enlace actual se suelta si está más lejos que
		// el mejor; el 0x17 se suelta a más de 15. Distancia = FUN_0043121b & 0xff.
		void BlancosAerodromo(Unidades.Edificio e)
		{
			if (!Avistados.TryGetValue(e.Dueno, out var ids) || ids.Count == 0)
				return;
			var centro = e.Centro(Mundo);
			int Dist(object o)
			{
				var t = CeldaDe(o);
				return Mundo.Distancia(centro & 0xff, centro >> 8, t & 0xff, t >> 8) & 0xff;
			}

			var t0 = e.Trabajos;
			var en = new Logica.Unidades.DefensaAerodromo.Enlaces<object>
			{
				E0 = t0.Enlace<object>(0), E10 = t0.Enlace<object>(0x10), E17 = t0.Enlace<object>(0x17),
			};
			var avistados = ids.Select(id => PorId(id)).ToList();
			var salen = Logica.Unidades.DefensaAerodromo.Blancos(avistados, en, e.Dueno < 8 && cpu[e.Dueno], Dist, o => Tipo(o) >= 45,
				o => EnlaceDe(o, 3) is { } b && ((IPartidaFabrica)this).DuenoDe(b) == e.Dueno && Dist(b) < 20);
			foreach (var (rol, nuevo) in new[] { (0x10, en.E10), (0, en.E0), (0x17, en.E17) })
				if (nuevo == null)
					t0.Desenlazar(rol);
				else
					t0.Enlazar(rol, nuevo);
			foreach (var o in salen)
				ids.Remove(IdDe(o));
		}

		static uint IdDe(object o) => o switch
		{
			Quieto q => q.Id,
			Movil m => m.IdObjeto,
			Unidad u => u.Id,
			Unidades.Edificio b => b.Id,
			Avion a => a.Id,
			uint id => id,
			_ => 0,
		};

		/// <summary>FUN_004311b7 / FUN_004311e9: b − a por el camino corto del toroide.</summary>
		static int DeltaEnvuelto(int a, int b, int tam)
		{
			var d = b - a;
			return d > tam / 2 ? d - tam : d < -(tam / 2) ? d + tam : d;
		}

		// 0x338 del aeródromo = FUN_0040db09 (Logica.Unidades.PlazasAerodromo con la envoltura del exe): los aviones de la espiral de radio 4
		// (81 celdas, DAT_004c9878 = 80) alrededor del ancla (0x330 = FUN_0040d966: esquina + (2, 3)) con este aeródromo en su enlace 4, en orden
		// por su clave de formación (vslot 600 = tabla +1, cada uno antes del primero con clave ≥); las plazas (tabla 0x4b8094) por prioridad;
		// cada plaza (envuelta: FUN_0043111c / FUN_00431140) al primero que queda o, entre los de su misma clave, al que no está más lejos ni en
		// x ni en y (FUN_004227e3); su var 2 = la plaza con los bytes cruzados (FUN_00471b00).
		void Plazas(Unidades.Edificio e)
		{
			int ax = e.X + 2, ay = e.Y + 3;
			var aviones = new List<object>();
			for (var i = 0; i <= 80; i++)
			{
				var (cx, cy) = Mundo.Envolver(ax + Logica.Terreno.Espiral.Celdas[i].X, ay + Logica.Terreno.Espiral.Celdas[i].Y);
				if (Ocupacion.En(cx | cy << 8) is not IOcupante o || o is Quieto { EsUnidad: false } || Tipo(o) < 0 || !ReferenceEquals(EnlaceDe(o, 4), e))
					continue;
				var k = aviones.FindIndex(x => Datos.Unidades.Formacion[Tipo(o)] <= Datos.Unidades.Formacion[Tipo(x)]);
				aviones.Insert(k < 0 ? aviones.Count : k, o);
			}

			var plazas = new List<(int Prio, int Dx, int Dy)>();
			var tabla = Logica.Unidades.PlazasAerodromo.Tabla;
			for (var i = 0; i < aviones.Count; i++)
			{
				var p = i < 0x21 ? tabla[i] : tabla[^1];
				if (p.Prio < 10)
				{
					var k = plazas.FindIndex(x => p.Prio < x.Prio);
					plazas.Insert(k < 0 ? plazas.Count : k, p);
				}
				else
					plazas.Add(p);
			}

			foreach (var p in plazas)
			{
				if (aviones.Count == 0)
					break;
				var (px, py) = Mundo.Envolver(ax + p.Dx, ay + p.Dy);
				var mejor = aviones[0];
				var clave = Datos.Unidades.Formacion[Tipo(mejor)];
				for (var i = 1; i < aviones.Count && Datos.Unidades.Formacion[Tipo(aviones[i])] == clave; i++)
				{
					int a = CeldaDe(aviones[i]), b = CeldaDe(mejor);
					if (System.Math.Abs(DeltaEnvuelto(a & 0xff, px, Mundo.Ancho)) <= System.Math.Abs(DeltaEnvuelto(b & 0xff, px, Mundo.Ancho)) &&
						System.Math.Abs(DeltaEnvuelto(a >> 8, py, Mundo.Alto)) <= System.Math.Abs(DeltaEnvuelto(b >> 8, py, Mundo.Alto)))   // FUN_004227e3 con FUN_004311b7/FUN_004311e9
						mejor = aviones[i];
				}

				var valor = GroundObj.Intercambiar(px | py << 8);
				if (UnidadDe(mejor) is { } u && mejor is not Quieto)
					u.Trabajos.Fijar(2, valor);
				else
				{
					var id = IdDe(mejor);
					if (!VariablesQuietos.TryGetValue(id, out var vars))
						VariablesQuietos[id] = vars = new Dictionary<int, int>();
					vars[2] = valor;
				}

				aviones.Remove(mejor);
			}
		}
	}
}
