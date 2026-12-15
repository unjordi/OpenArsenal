using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// Recuadro de arrastre contra el exe: datos/recuadro.json lo genera `herramientas/seleccion-exe.py recuadro … --casos 200 --semilla 1`
	// (FUN_00473c47 y varias FUN_00473c8a con cámara, rejilla de ocupación, sumergidos y aviones en vuelo al azar).
	public class RecuadroTests
	{
		sealed class Objeto : ISeleccionable
		{
			public int Tipo { get; init; }
			public byte Grupo { get; set; } = GruposDeControl.Ninguno;
			public bool Marcada { get; set; }
			public byte Dueno { get; init; }
			public bool EsUnidad { get; init; } = true;
			public (int X, int Y) Celda { get; init; }
		}

		sealed record Globales(int mundo_ancho, int mundo_alto, int media_x, int media_y, int izq, int der, int arriba, int abajo, int centro_x,
			int pantalla_centro, int pantalla_abajo, int vista_alto);
		sealed record Ob(string donde, int[] celda, int dueno);
		sealed record Antes(int[] seleccion, int[] marcada);
		sealed record Arrastre(int[] punto, int[] seleccion, int[] marcada, int[][] rectangulos);
		sealed record Caso(int[] pantalla, int perspectiva, Globales globales, int local, Ob[] objetos, int bajo, Antes antes, int[] origen, Arrastre[] arrastres);

		/// <summary>Al arrastrar, la selección es la de las unidades propias en las celdas del recuadro (bordes incluidos) más los sumergidos y
		/// aviones propios estrictamente adentro, en la copia del toroide más cercana; se desmarca lo anterior y lo de bajo el ratón, y se
		/// dibujan los dos marcos; selección, marcas y marcos iguales al exe.</summary>
		[Fact]
		public void ElRecuadroDeArrastreSeleccionaComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "recuadro.json")));
			Assert.NotEmpty(casos);
			var preparadas = casos.Select(c => (c.pantalla[0], c.pantalla[1])).Distinct().ToDictionary(p => p, p => Perspectiva.Preparar(p.Item1, p.Item2));
			var porLista = new Dictionary<string, int>();
			int conSeleccion = 0, rechazados = 0, k = 0;
			foreach (var c in casos)
			{
				var g = c.globales;
				var cam = new CamaraVista(g.mundo_ancho, g.mundo_alto, g.media_x, g.media_y, g.izq, g.der, g.arriba, g.abajo, g.centro_x,
					g.pantalla_centro, g.pantalla_abajo, g.vista_alto);
				var objs = c.objetos.Select(o => o.donde == "reserva" ? null
					: new Objeto { Dueno = (byte)o.dueno, EsUnidad = o.donde != "edificio", Celda = (o.celda[0], o.celda[1]) }).ToArray();
				var reales = objs.Where(o => o != null).ToArray();
				var rejilla = new Dictionary<(int, int), Objeto>();
				for (var i = 0; i < objs.Length; i++)
					if (objs[i] != null && (c.objetos[i].donde is "rejilla" or "edificio"))
						rejilla[(c.objetos[i].celda[0], c.objetos[i].celda[1])] = objs[i];
				var sumergidos = objs.Where((o, i) => c.objetos[i].donde == "sumergidos").ToArray();
				var vuelo = objs.Where((o, i) => c.objetos[i].donde == "vuelo").ToArray();
				var gr = new GruposDeControl { JugadorLocal = (byte)c.local, BajoRaton = c.bajo < 0 ? null : objs[c.bajo] };
				foreach (var i in c.antes.seleccion)
					gr.Seleccion.Add(objs[i]);
				foreach (var (o, m) in reales.Zip(c.antes.marcada))
					o.Marcada = m != 0;
				var ui = new Interfaz { Negro = 0x111, Blanco = 0x333 };
				gr.EmpezarRecuadro((short)c.origen[0], (short)c.origen[1]);
				foreach (var a in c.arrastres)
				{
					ui.Capas[7].Clear();
					gr.ArrastrarRecuadro(ui, (short)a.punto[0], (short)a.punto[1], preparadas[(c.pantalla[0], c.pantalla[1])], c.perspectiva != 0, cam,
						(x, y) => rejilla.GetValueOrDefault((x, y)), sumergidos, vuelo);
					var lugar = $"caso {k}, punto {a.punto[0]},{a.punto[1]}";
					Assert.True(a.seleccion.SequenceEqual(gr.Seleccion.Select(o => Array.IndexOf(objs, (Objeto)o))),
						$"{lugar}: exe [{string.Join(",", a.seleccion)}] remake [{string.Join(",", gr.Seleccion.Select(o => Array.IndexOf(objs, (Objeto)o)))}]");
					Assert.True(a.marcada.SequenceEqual(reales.Select(o => o.Marcada ? 1 : 0)), $"{lugar}: marcas");
					var esperados = a.rectangulos.Select(r => $"{Math.Min(r[0], r[2])} {Math.Min(r[1], r[3])} {Math.Max(r[0], r[2])} {Math.Max(r[1], r[3])} {r[4]} {r[5]}");
					var hechos = ui.Capas[7].Cast<Rectangle>().Select(r => $"{r.X0} {r.Y0} {r.X1} {r.Y1} {r.Color} {r.Capa}");
					Assert.Equal(esperados, hechos);
					if (a.seleccion.Length > 0) conSeleccion++;
					// lo que el recuadro deja fuera: objetos ajenos o edificios en las celdas que abarca lo seleccionado de la rejilla
					var celdas = a.seleccion.Where(i => c.objetos[i].donde == "rejilla").Select(i => c.objetos[i].celda).ToArray();
					if (celdas.Length > 0 && celdas.Max(q => q[0]) - celdas.Min(q => q[0]) < 20 && celdas.Max(q => q[1]) - celdas.Min(q => q[1]) < 20)
						rechazados += c.objetos.Where((o, i) => !a.seleccion.Contains(i) && (o.donde == "edificio" || (o.donde == "rejilla" && o.dueno != c.local))
							&& o.celda[0] >= celdas.Min(q => q[0]) && o.celda[0] <= celdas.Max(q => q[0])
							&& o.celda[1] >= celdas.Min(q => q[1]) && o.celda[1] <= celdas.Max(q => q[1])).Count();
					foreach (var i in a.seleccion)
						porLista[c.objetos[i].donde] = porLista.GetValueOrDefault(c.objetos[i].donde) + 1;
				}

				k++;
			}

			Assert.True(rechazados > 20, $"sin ejercer: {rechazados} objetos ajenos o edificios dentro del recuadro");
			Assert.True(conSeleccion > 150 && porLista.GetValueOrDefault("rejilla") > 200 && porLista.GetValueOrDefault("sumergidos") > 20
				&& porLista.GetValueOrDefault("vuelo") > 20 && casos.Count(c => c.perspectiva == 1) > 30 && casos.Count(c => c.globales.mundo_ancho < 64 * 24) > 30,
				$"sin ejercer: {conSeleccion} arrastres con selección, {string.Join(",", porLista)}");
		}
	}
}
