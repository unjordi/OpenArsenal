using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	/// <summary>Una unidad (de tierra o, con <c>aire</c>, un avión estacionado, cuya fila en vuelo también se compara una vez despega) del archivo de la partida 04 (o, con <c>sembrar</c>, otra sembrada como ese tipo) recibe las órdenes del jugador por el
	/// manejador de grupo del exe (FUN_004745c6) y su fila «unidades» es la del exe en cada tick capturado: ir a la celda (60, 60) (comando 8) en el tick 5,
	/// abordar el transporte 2342 (0xc) en el 60, descargar en el edificio 1021 (0x26) en el 100 y atacar ese edificio (7) en el 120. Lo que el tipo no
	/// acepta no cambia su estado y el Motor tiene que dejarlo igual que el exe. Datos: <c>[TIPO=&lt;id&gt;,&lt;tipo&gt;] CORREN=&lt;id&gt;,2342
	/// ORDEN="5,8,&lt;id&gt;,15420;60,0xc,&lt;id&gt;,2342;100,0x26,&lt;id&gt;,1021;120,7,&lt;id&gt;,1021" VOLCAR=motor-pruebas/datos/ordenes/&lt;banco&gt;.json
	/// VOLCAR_TICKS=10,20,30,45,60,75,90,110,130,150,175,200 VOLCAR_IDS=&lt;id&gt; diferencial/prueba_partida_todos.py EXE 201</c>.</summary>
	static class OrdenesDeTierra
	{
		sealed record Caso(int tick, string[] aviones, string[] unidades);

		static readonly (int Tick, int Comando, int Arg)[] Ordenes = { (5, 8, 15420), (60, 0xc, 2342), (100, 0x26, 1021), (120, 7, 1021) };

		public static void Verificar(string banco, uint id, int sembrar = 0, bool aire = false)
		{
			var raiz = new DirectoryInfo(AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "ordenes", $"{banco}.json")))
				raiz = raiz.Parent;
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "ordenes", $"{banco}.json")));
			var v2 = Path.Combine(raiz.FullName, "recursos", "V2");
			var esc = Escenario.Leer(Path.Combine(v2, "partidas", "partida04-unjordi.gam"));
			if (sembrar != 0)
				esc.Unidades.First(x => x.Id == id).Tipo = sembrar;
			var p = new Partida(esc, new[] { Camion.RolMina, Camion.RolFundicion }, BasesNombres.Leer(Path.Combine(v2, "datos", "nombres")), new[] { id, 2342u });
			var n = 0;
			p.AlEmpezarTick = () =>
			{
				foreach (var (tick, comando, arg) in Ordenes.Where(o => o.Tick == n))
				{
					var deCelda = comando is 8 or 0xf or 0x10 or 0x28 or 0x29 or 0x2a;
					var sel = new List<object> { p.PorId(id) }.Where(x => x is not uint).ToList();
					p.OrdenDeGrupo(comando, deCelda ? arg : 0, deCelda ? null : p.PorId((uint)arg), sel);
				}

				n++;
			};
			var hechos = 0;
			foreach (var c in casos)
			{
				for (; hechos <= c.tick; hechos++)
					p.Tick();
				var mio = p.Unidades.Where(u => u.Id == id).Select(DueloDeTierra.Fila).ToArray();
				Assert.True(c.unidades.SequenceEqual(mio), $"{banco} tick {c.tick}\n  exe   {string.Join(" || ", c.unidades)}\n  motor {string.Join(" || ", mio)}");
				if (!aire)
					continue;
				var enVuelo = string.Join(",", p.Vuelo.OfType<Avion>().Where(a => !a.DeCaida).OrderBy(a => a.Id).Select(a => a.Fila()));
				Assert.True(string.Join(",", c.aviones) == enVuelo, $"{banco} tick {c.tick} en vuelo\n  exe   {string.Join(",", c.aviones)}\n  motor {enVuelo}");
			}
		}
	}
}
