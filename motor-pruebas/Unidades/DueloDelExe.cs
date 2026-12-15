using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Compara una partida del Motor con las filas del exe que vuelca diferencial/prueba_duelo.py (VOLCAR=archivo.json VOLCAR_TICKS=t1,t2… con las mismas perillas
	/// del escenario): en cada tick volcado, la fila de cada unidad creada (y de las del archivo que se pidan), la lista de proyectiles y la vida de los aviones en vuelo son las
	/// del exe. Los JSON viven en motor-pruebas/datos/duelos-mar/.</summary>
	static class DueloDelExe
	{
		sealed record Volcado(int tipoA, int tipoB, Estado[] estados);
		sealed record Estado(int tick, string[] unidades, string[] proyectiles, string[] vuelo);

		static string Raiz()
		{
			for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "motor-pruebas", "OpenArsenal.Motor.Tests.csproj")))
					return d.FullName;
			throw new FileNotFoundException("falta motor-pruebas");
		}

		/// <summary>Corre la partida hasta el último tick volcado de <paramref name="archivo"/> y la compara con el exe en cada uno; <paramref name="ids"/> = unidades del archivo que
		/// también se comparan (además de las creadas).</summary>
		public static void Verificar(Partida p, string archivo, params uint[] ids)
		{
			var datos = JsonSerializer.Deserialize<Volcado>(File.ReadAllText(Path.Combine(Raiz(), "motor-pruebas", "datos", "duelos-mar", archivo + ".json")));
			Assert.NotEmpty(datos.estados);
			var siguiente = 0;
			for (var t = 1; t <= datos.estados[^1].tick; t++)
			{
				p.Tick();
				if (t != datos.estados[siguiente].tick)
					continue;
				var e = datos.estados[siguiente++];
				bool Pedida(uint id) => id >= p.PrimerIdCreado || ids.Contains(id);
				var exe = e.unidades.Where(l => Pedida(uint.Parse(l.Split(' ')[0]))).OrderBy(l => uint.Parse(l.Split(' ')[0])).ToArray();
				var mio = p.Unidades.Where(u => Pedida(u.Id) && !(ids.Contains(u.Id) && p.Adentro.Contains(u))).OrderBy(u => u.Id).Select(Fila).ToArray();
				Assert.True(exe.SequenceEqual(mio), $"{archivo} tick {t}, unidades:\n  exe   {string.Join(" || ", exe)}\n  motor {string.Join(" || ", mio)}");
				var proyExe = e.proyectiles;
				var proyMio = p.Proyectiles.Select(d => $"{(short)d.P.X},{(short)d.P.Y},{(ushort)d.P.Restante},{d.Arma}").ToArray();
				Assert.True(proyExe.SequenceEqual(proyMio), $"{archivo} tick {t}, proyectiles:\n  exe   {string.Join(" ", proyExe)}\n  motor {string.Join(" ", proyMio)}");
				var vueloExe = e.vuelo.Select(l => l.Split(' ')[0] + " " + l.Split(' ')[1]).OrderBy(l => l).ToArray();
				var vueloMio = p.EstadoVuelo().Select(v => $"{v.Id} {v.Vida}").OrderBy(l => l).ToArray();
				Assert.True(vueloExe.SequenceEqual(vueloMio), $"{archivo} tick {t}, aviones en vuelo:\n  exe   {string.Join(" || ", vueloExe)}\n  motor {string.Join(" || ", vueloMio)}");
			}

			Assert.Equal(datos.estados.Length, siguiente);
			Assert.Equal(0, p.FronteraCombate);
		}

		static string Fila(OpenArsenal.Motor.Unidades.Unidad u)
		{
			var m = u.Movil;
			return $"{u.Id} {m.Celda & 0xff} {m.Celda >> 8} {m.Px} {m.Py} {u.Vida} {m.Combustible} {u.Sprite} {u.Nombre} {(uint)m.Banderas} " +
				$"{m.RumboDeseado} {m.Rumbo} {m.EsperaGiro} {u.Torreta} {u.Recarga} {u.EsperaTorreta} {u.CuentaBarrido} {u.Xp.NivelOf} {u.Xp.XpOf} {u.Xp.NivelDef} {u.Xp.XpDef} " +
				$"{(u.Tipo is 21 or 44 ? $"{u.RecargaTorpedo & 0xff} {(u.RecargaTorpedo >> 8) & 0xff} 0 0" : $"{u.Lanzador} {u.EsperaLanzador} {u.RecargaMisil} {u.EsperaMisil}")} {u.RecargaCarga} {(u.Tipo < 45 ? m.Destino : 0)} " +
				$"{string.Join("/", u.Trabajos.Pila())};{string.Join("/", u.Trabajos.Variables().Select(v => $"{v.Clave}={v.Valor}"))};" +
				string.Join("/", u.Trabajos.Enlaces().Select(e => $"{e.Rol}:{e.Objeto switch { OpenArsenal.Motor.Unidades.Edificio b => b.Id, Movil mv => mv.IdObjeto, OpenArsenal.Motor.Unidades.Unidad uu => uu.Id, Quieto q => q.Id, OpenArsenal.Motor.Unidades.Avion av => av.Id, Camion cm => cm.Id, _ => 0u }}"));
		}
	}
}
