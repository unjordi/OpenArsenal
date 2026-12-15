using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// Grupos de control y selección contra el exe: datos/grupos.json lo genera `herramientas/seleccion-exe.py grupos … --casos 200 --semilla 1`
	// (secuencias al azar de selección, asignar, elegir, disolver, deseleccionar, seleccionar, alternar, filtrar y soltar sobre unidades
	// reales y un edificio; estado tras cada paso, con las llamadas al recuadro (0x198) y al menú de la selección).
	public class GruposDeControlTests
	{
		sealed class Unidad : ISeleccionable
		{
			public int Tipo { get; init; }
			public byte Grupo { get; set; } = GruposDeControl.Ninguno;
			public bool Marcada { get; set; }
			public byte Dueno { get; init; }
			public bool EsUnidad { get; init; } = true;
			public bool Guia { get; set; }
			public int Fuerza;
			public int Celda;
			public bool NecesitaServicio { get; init; }
			public List<string> Llamadas;
			public int Indice;
			public void Recuadro() => Llamadas.Add($"recuadro {Indice}");
		}

		sealed record Paso(string op, JsonElement arg, int activo, int[] seleccion, uint[] tipos_seleccion, int[][] grupos, uint[][] tipos_grupos,
			int[] grupo_de, int[] marcada, int opcion2, int[] dominio_unico, int[][] boton, int enfocada, JsonElement[][] llamadas, int[] guia,
			int[][] con_dominio, int revision = 0, int formacion = 0, int cierres = 0);
		sealed record Caso(int[] tipos, uint[][] dominios, Paso[] pasos, int editor, int[] duenos, int local, int[] servicio, int[] fuerza, int[] celda);

		static ulong Palabras(uint[] p) => p.Length == 0 ? 0 : p[0] | (ulong)p[1] << 32;

		[Fact]
		public void LosGruposDeControlSeAsignanEligenYDisuelvenComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seleccion", "datos", "grupos.json")));
			Assert.NotEmpty(casos);
			var pasos = casos.SelectMany(c => c.pasos).ToArray();
			Assert.All(new[] { "seleccionar", "alternar", "servicio", "tipo", "soltar", "reconstruir", "quitar" }, op => Assert.True(pasos.Count(p => p.op == op) > 20, op));
			// quitar (FUN_00473824) ejerce sus ramas: sale de la selección (con y sin menú abierto), sale de un grupo, era la enfocada, estaba bajo el ratón
			var quitar = pasos.Where(p => p.op == "quitar").ToArray();
			Assert.True(quitar.Count(p => p.cierres == 1) > 10, "quitar la enfocada cierra el menú");
			Assert.True(quitar.Count(p => p.llamadas.Any(l => l[0].GetString() == "menu")) > 10, "quitar con el menú abierto lo rearma");
			Assert.True(quitar.Count(p => p.arg[1].GetInt32() == 1) > 10 && quitar.Count(p => p.arg[3].GetInt32() == 0) > 10, "bajo el ratón / sin menú");
			Assert.True(pasos.Count(p => p.llamadas.Length > 0 && p.llamadas[0][0].GetString() == "recuadro") > 30, "recuadro");
			Assert.True(pasos.Count(p => p.llamadas.Any(l => l[0].GetString() == "menu" && l[1].GetInt32() == 1)) > 20, "menú");
			Assert.True(pasos.Count(p => p.op == "seleccionar" && p.activo < 10 && p.seleccion.Length > 1) > 3, "la guía elige su grupo");
				Assert.True(pasos.Count(p => p.op == "soltar" && p.arg[1].GetInt32() == 2) > 5 && pasos.Count(p => p.op == "soltar" && p.arg[1].GetInt32() == 3) > 5,
					"soltar con la selección del tamaño de un grupo y con una unidad sola en el suyo");
			Assert.Contains(pasos, p => p.op == "asignar" && p.grupos.Count(g => g.Length > 0) > 1);   // reasigna unidades de otro grupo
			// la guía (FUN_00421f33 al asignar y en la revisión FUN_00422401; FUN_004223c0 al disolver o sacar del grupo): se pone y se quita
			Assert.True(pasos.Count(p => p.llamadas.Any(l => l[0].GetString() == "guia" && l[1].GetInt32() >> 8 == 1)) > 20, "poner la guía");
			Assert.True(pasos.Count(p => p.llamadas.Any(l => l[0].GetString() == "guia" && l[1].GetInt32() >> 8 == 0)) > 3, "quitar la guía");
			Assert.True(pasos.Count(p => p.op == "revisar") > 50 && pasos.Any(p => p.op == "revisar" && p.llamadas.Length > 0), "revisión");
			Assert.Contains(pasos, p => p.dominio_unico.Contains(1));
			Assert.True(pasos.Count(p => p.formacion != 0) > 10 && pasos.Count(p => p.formacion == 0 && p.activo < 10) > 10, "formación");
			Assert.True(pasos.Sum(p => p.con_dominio.Sum(k => k.Count(v => v == 1))) > 50 && pasos.Count(p => p.grupos.Any(m => m.Length > 0)) > 50,
				"marcas de dominio con grupos llenos");
			// vaciar con grupos llenos: las unidades conservan su número de grupo, la selección y el activo siguen
			Assert.True(casos.Sum(c => c.pasos.Zip(c.pasos.Skip(1)).Count(x => x.Second.op == "vaciar" && x.First.grupos.Any(m => m.Length > 0)
				&& x.Second.grupo_de.Any(v => v < 10))) > 5, "vaciar con grupos llenos");
			Assert.Contains(casos, c => c.pasos.Zip(c.pasos.Skip(1)).Any(x => x.Second.op == "clic" && x.First.grupos[x.Second.arg.GetInt32()].Length > 0));
			Assert.Contains(casos, c => c.pasos.Zip(c.pasos.Skip(1)).Any(x => x.Second.op == "clic" && x.First.grupos[x.Second.arg.GetInt32()].Length == 0
				&& x.First.seleccion.Length > 0));
			// la tecla del grupo activo deselecciona y Ctrl + tecla sobre un grupo con miembros no hace nada (con selección)
			Assert.Contains(casos, c => c.pasos.Zip(c.pasos.Skip(1)).Any(x => x.Second.op == "elegir" && x.Second.arg.GetInt32() == x.First.activo
				&& x.First.activo < 10 && x.Second.activo == 255));
			Assert.Contains(casos, c => c.pasos.Zip(c.pasos.Skip(1)).Any(x => x.Second.op == "asignar" && x.First.seleccion.Length > 0
				&& x.First.grupos[x.Second.arg.GetInt32()].Length > 0));
			foreach (var c in casos)
			{
				var llamadas = new List<string>();
				var u = c.tipos.Select((t, i) => new Unidad { Tipo = t, Dueno = (byte)c.duenos[i], NecesitaServicio = c.servicio[i] != 0, Llamadas = llamadas, Indice = i })
					.Append(new Unidad { EsUnidad = false, Dueno = (byte)c.duenos[c.tipos.Length], Llamadas = llamadas, Indice = c.tipos.Length }).ToArray();
				for (var i = 0; i < u.Length; i++)   // el escenario: fuerza (vslot 0x10c) y celda +0x34 de cada objeto
					(u[i].Fuerza, u[i].Celda) = ((short)c.fuerza[i], c.celda[i]);
				var g = new GruposDeControl { Editor = c.editor != 0, JugadorLocal = (byte)c.local };
				g.MenuSeleccion = m => llamadas.Add($"menu {(m ? 1 : 0)}");
				var cierres = 0;
				var menuAbierto = false;
				g.CerrarMenu = () => cierres++;
				g.MenuAbierto = () => menuAbierto;
				g.FuerzaDe = x => ((Unidad)x).Fuerza;
				g.DistanciaEntre = (a, b) => Logica.Terreno.Distancia.Toroidal(((Unidad)a).Celda & 0xff, ((Unidad)a).Celda >> 8, ((Unidad)b).Celda & 0xff,
					((Unidad)b).Celda >> 8, 128, 128);
				g.EnviarGuia = (x, poner) => llamadas.Add($"guia {(poner ? 1 : 0) << 8 | Array.IndexOf(u, (Unidad)x)}");
				for (var d = 0; d < 3; d++)
					g.Dominios[d] = Palabras(c.dominios[d]);
				var ui = new Interfaz { Texto = id => $"T{id}" };
				var botones = Enumerable.Range(0, GruposDeControl.Grupos)
					.Select(k => new GroupPanel(ui, g, (byte)k).Hijos.Valores().Cast<BotonDeGrupo>().ToArray()).ToArray();
				BotonDeGrupo Boton<T>(int k) => botones[k].OfType<T>().Cast<BotonDeGrupo>().Single();
				foreach (var p in c.pasos)
				{
					void Armar(IEnumerable<int> cuales)   // la selección como la arma el clic: el escenario, no lo que se mide
					{
						g.Deseleccionar();
						foreach (var i in cuales)
						{
							g.Seleccion.Add(u[i]);
							u[i].Marcada = true;
							g.TiposSeleccion |= 1ul << u[i].Tipo;
						}
					}

					llamadas.Clear();
					cierres = 0;
					switch (p.op)
					{
						case "seleccionar": g.Seleccionar(u[p.arg.GetInt32()]); break;
						case "alternar": g.BajoRaton = p.arg.GetInt32() < 0 ? null : u[p.arg.GetInt32()]; g.Alternar(); break;
						case "guia": u[p.arg.GetInt32()].Guia ^= true; break;
						case "quitar":   // el escenario (bajo el ratón, enfocada, menú abierto) y la función
							var q = u[p.arg[0].GetInt32()];
							g.BajoRaton = p.arg[1].GetInt32() != 0 ? q : null;
							g.Enfocada = p.arg[2].GetInt32() != 0 ? q : null;
							if (p.arg[2].GetInt32() != 0)
								q.Marcada = true;
							menuAbierto = p.arg[3].GetInt32() != 0;
							g.Quitar(q);
							menuAbierto = false;
							break;
						case "servicio": g.FiltrarServicio(p.arg[0].GetInt32() != 0); break;
						case "tipo": g.FiltrarTipo(p.arg[0].GetInt32(), p.arg[1].GetInt32() != 0); break;
						case "soltar":
							var extra = p.arg[2].EnumerateArray().Select(e => e.GetInt32()).ToArray();
							switch (p.arg[1].GetInt32())
							{
								case 1: g.Deseleccionar(); break;
								case 2: Armar(extra); break;
								case 3:
									Armar(new[] { p.arg[0].GetInt32() });
									g.Asignar(extra[0]);
									g.Deseleccionar();
									break;
							}
							g.BajoRaton = p.arg[0].GetInt32() < 0 ? null : u[p.arg[0].GetInt32()];
							g.Soltar();
							break;
						case "sel":   // el escenario: la selección como la arma el clic
							g.Deseleccionar();
							foreach (var i in p.arg.EnumerateArray().Select(e => e.GetInt32()))
							{
								g.Seleccion.Add(u[i]);
								u[i].Marcada = true;
								g.TiposSeleccion |= 1ul << u[i].Tipo;
							}
							break;
						case "nada": g.Deseleccionar(); break;
						case "vaciar": g.VaciarTodos(); break;
						case "reconstruir":   // el escenario: el +0x50 de cada unidad, como lo trae la partida
							foreach (var (v, i) in p.arg.EnumerateArray().Select((e, i) => (e.GetInt32(), i)))
								u[i].Grupo = (byte)v;
							g.Reconstruir(u.Where(x => x.EsUnidad));
							Assert.Equal(p.revision, g.Revision);
							break;
						case "revisar":   // el escenario: la cuenta y, a veces, sin guías; luego FUN_00422401
							g.Revision = (byte)p.arg[0].GetInt32();
							if (p.arg[1].GetInt32() != 0)
								foreach (var x in u)
									x.Guia = false;
							g.RevisarGuias();
							Assert.Equal(p.revision, g.Revision);
							break;
						case "asignar": g.Asignar(p.arg.GetInt32()); break;
						case "elegir": g.Elegir(p.arg.GetInt32()); break;
						case "disolver": g.Disolver(p.arg.GetInt32()); break;
						case "clic": Boton<GroupButton>(p.arg.GetInt32()).Accion(); break;
						case "tecla": Boton<SelectButton>(p.arg.GetInt32()).Accion(); break;
					}

					var lugar = $"{p.op} {p.arg}";
					Assert.True(p.activo == g.Activo, lugar);
					Assert.True((p.formacion != 0) == g.EnFormacion, $"formación tras {lugar}");
					Assert.Equal(p.seleccion, g.Seleccion.Select(x => Array.IndexOf(u, x)));
					Assert.Equal(Palabras(p.tipos_seleccion), g.TiposSeleccion);
					for (var k = 0; k < GruposDeControl.Grupos; k++)
					{
						Assert.Equal(p.grupos[k], g.Miembros[k].Select(x => Array.IndexOf(u, (Unidad)x)));
						Assert.Equal(Palabras(p.tipos_grupos[k]), g.Tipos[k]);
						Assert.Equal(p.dominio_unico[k] == 1, g.DominioUnico(k));
						for (var d = 0; d < 3; d++)   // la marca de dominio de la pestaña (FUN_004544b5 negada)
							Assert.True(p.con_dominio[k][d] == 1 == ((IGruposControl)g).ConDominio((byte)k, d), $"{lugar}: grupo {k}, dominio {d}");
						BotonDeGrupo formar = Boton<GroupButton>(k), elegir = Boton<SelectButton>(k);
						formar.PonerTexto();
						elegir.PonerTexto();
						Assert.Equal(p.boton[k], new[] { (int)formar.Texto, elegir.Texto, formar.Disponible() ? 1 : 0, elegir.Disponible() ? 1 : 0 });
					}

					Assert.Equal(p.grupo_de, u.Take(c.tipos.Length).Select(x => (int)x.Grupo));
					Assert.Equal(p.marcada, u.Select(x => x.Marcada ? 1 : 0));
					Assert.Equal(p.opcion2 != 0, g.Opcion2);
					Assert.True(p.enfocada == (g.Enfocada == null ? -1 : Array.IndexOf(u, g.Enfocada)), lugar);
					var esperadas = p.llamadas.Select(l => $"{l[0].GetString()} {l[1].GetInt32()}").ToArray();
					Assert.True(esperadas.SequenceEqual(llamadas), $"llamadas tras {lugar}: exe [{string.Join(", ", esperadas)}], remake [{string.Join(", ", llamadas)}]");
					Assert.Equal(p.guia, u.Select(x => x.Guia ? 1 : 0));
					Assert.True(p.cierres == cierres, $"cierres tras {lugar}");
					foreach (var l in p.llamadas.Where(l => l[0].GetString() == "guia"))   // el comando 10 llega al ciclo siguiente (FUN_0044ded1)
						u[l[1].GetInt32() & 0xff].Guia = l[1].GetInt32() >> 8 != 0;
				}
			}
		}
	}
}
