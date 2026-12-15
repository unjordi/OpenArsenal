using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Infra;
using OpenArsenal.Presentacion.EditorDelMapa;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/editor-acciones.json: `seleccion-exe.py editor-acciones … --casos 600 --semilla 1` (FUN_00474ffb, FUN_00476a8c, FUN_00475162,
	// FUN_0047b10e con valores al azar y los bordes de 32 bits, y FUN_0041edd3/FUN_0041edfe: secuencias de agregar y quitar puntos de patrulla).
	public class EditorAccionesTests
	{
		sealed record Caso(string op, JsonElement arg, JsonElement antes, JsonElement despues);

		[Fact]
		public void LasAccionesDelEditorDejanElEstadoDelExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "editor-acciones.json")));
			Assert.All(new[] { "pausa", "bit40", "byte49", "maxabs", "patrulla", "clima", "nuevo", "generar", "mapsave", "guardar", "gen-abrir", "gen-salir", "gen-boton" }, op => Assert.True(casos.Count(c => c.op == op) > 20, op));
			// quitar con coincidencias repetidas (el exe las quita todas) y agregar un punto repetido
			Assert.Contains(casos, c => c.op == "patrulla" && c.despues.EnumerateArray().Zip(c.arg.EnumerateArray()).Any(x => x.Second[0].GetString() == "quitar" && x.First.GetArrayLength() > 0));
			// guardar el escenario: sin permiso, guarda y termina en los rangos, y guarda o no y elige un campamento
			var guardar = casos.Where(c => c.op == "guardar").Select(c => c.despues.EnumerateArray().Skip(2).Select(x => x.GetString()).ToArray()).ToArray();
			Assert.True(guardar.Count(d => d.Contains("aviso 920")) > 10 && guardar.Count(d => d.Contains("f476724")) > 5 && guardar.Count(d => d.Contains("aviso -1")) > 10, "guardar");
			Assert.Contains(guardar, d => d.Contains("f432e95 1") && d.Contains("aviso -1"));   // guarda y el segundo resultado no es 0xff
			Assert.Contains(casos, c => c.op == "generar" && (c.antes.GetInt32() & 0x40) != 0 && c.despues.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String && x.GetString() == "f43d8bb"));
			Assert.Contains(casos, c => c.op == "maxabs" && c.arg[0].GetInt32() == int.MinValue || c.op == "maxabs" && c.arg[1].GetInt32() == int.MinValue);
			foreach (var c in casos)
			{
				var a = new AccionesEditor(new GruposDeControl());
				switch (c.op)
				{
					case "pausa":
						a.Pausa = c.antes.GetInt32() != 0;
						a.AlternarPausa();
						Assert.Equal(c.despues.GetInt32() != 0, a.Pausa);
						break;
					case "bit40":
						a.Bit40 = (c.antes.GetInt32() & 0x40) != 0;
						a.AlternarBit40();
						Assert.Equal(c.despues.GetInt32() & 0x40, a.Bit40 ? 0x40 : 0);
						Assert.Equal(c.antes.GetInt32() & ~0x40, c.despues.GetInt32() & ~0x40);   // el exe no toca los demás bits
						break;
					case "byte49":
						var registros = c.antes.EnumerateArray().Select(e => e.GetInt32()).ToArray();
						a.Local = () => c.arg[0].GetInt32();
						a.EscribirByte49 = (j, v) => registros[j] = v;
						a.PonerByte49((byte)c.arg[1].GetInt32());
						Assert.Equal(c.despues.EnumerateArray().Select(e => e.GetInt32()), registros);
						break;
					case "clima":
						var llamadas = new System.Collections.Generic.List<string>();
						a.CargarBancos = () => llamadas.Add("bancos");
						a.CargarTerreno = () => llamadas.Add("terreno");
						a.PonerClima((byte)c.arg.GetInt32());
						Assert.Equal(c.despues.EnumerateArray().Select(e => e.ValueKind == JsonValueKind.Number ? e.GetInt32().ToString() : e.GetString()),
							llamadas.Prepend(a.Clima.ToString()));
						break;
					case "nuevo":
						var seq = new System.Collections.Generic.List<string>();
						var g = new GruposDeControl();
						var n = new AccionesEditor(g);
						var antes = c.antes[0].GetInt32();
						n.Observador = (antes & 0x10) != 0;
						n.Rangos = (antes & 0x20) != 0;
						n.Campamentos = (byte)c.antes[1].GetInt32();
						n.NuevoEscenario(id => seq.Add($"marcar {id}"), () => seq.Add("cargar"), () => seq.Add("armar"));
						var opciones = (antes & 0xcf) | (n.Observador ? 0x10 : 0) | (n.Rangos ? 0x20 : 0) | (g.Editor ? 8 : 0);
						Assert.Equal(c.despues[0].GetInt32(), opciones);
						Assert.Equal(c.despues[1].GetInt32(), (int)n.Campamentos);
						Assert.Equal(c.despues.EnumerateArray().Skip(2).Select(e => e.GetString()), seq);
						break;
					case "generar":
					case "mapsave":
					case "guardar":
						var log = new System.Collections.Generic.List<string>();
						var ge = new GruposDeControl { Editor = c.op == "guardar" && (c.antes[0].GetInt32() & 8) != 0 };
						var e = new AccionesEditor(ge);
						var antesOpc = c.op == "generar" ? c.antes.GetInt32() : c.op == "guardar" ? c.antes[0].GetInt32() : 0;
						e.Bit40 = (antesOpc & 0x40) != 0;
						e.Rangos = (antesOpc & 0x20) != 0;
						e.GeneradoPendiente = c.op == "generar" || c.op == "guardar" && c.antes[4].GetInt32() != 0;
						e.PartidaActiva = c.op == "guardar" && c.antes[1].GetInt32() != 0;
						e.Aviso = n => log.Add($"aviso {n}");
						e.GuardarImagen = s => log.Add($"imagen {s}");
						e.Fuera = (f, args) =>
						{
							log.Add(f switch
							{
								0x47d80b => $"marcar {args[0]}",
								0x477879 => "armar",
								_ => args.Length == 0 ? $"f{f:x}" : $"f{f:x} {string.Join(",", args)}",
							});
							return f == 0x4341d6 ? c.antes[2].GetInt32() : f == 0x434869 ? c.antes[3].GetInt32() : 0;
						};
						if (c.op == "generar") e.GenerarMapa();
						else if (c.op == "mapsave") e.GuardarImagenDelMapa();
						else e.GuardarEscenario();
						if (c.op == "mapsave")
							Assert.Equal(c.despues.EnumerateArray().Select(x => x.GetString()), log);
						else
						{
							var opcionesFinal = (antesOpc & ~0x60) | (e.Bit40 ? 0x40 : 0) | (e.Rangos ? 0x20 : 0);
							Assert.Equal(c.despues[0].GetInt32(), opcionesFinal);
							Assert.Equal(c.despues[1].GetInt32() != 0, e.GeneradoPendiente);
							Assert.Equal(c.despues.EnumerateArray().Skip(2).Select(x => x.GetString()), log);
						}

						break;
					case "gen-abrir":
					case "gen-salir":
					case "gen-boton":
						var gl = new System.Collections.Generic.List<string>();
						var ga = new AccionesEditor(new GruposDeControl()) { Siguiente = (uint)c.antes[0].GetInt64(), Pantalla = (uint)c.antes[1].GetInt64(), Opciones = (byte)c.antes[2].GetInt32(), OpcionesGuardadas = (byte)c.antes[3].GetInt32() };
						ga.Fuera = (f, args) =>
						{
							gl.Add(f == 0x47d80b ? $"marcar {args[0]}" : args.Length == 0 ? $"f{f:x}" : $"f{f:x} {string.Join(",", args)}");
							return f == 0x46f6b4 ? c.antes[4].GetInt32() : 0;
						};
						if (c.op == "gen-abrir") ga.AbrirGenerador();
						else if (c.op == "gen-salir") ga.SalirGenerador();
						else ga.BotonGenerar();
						Assert.Equal((uint)c.despues[0].GetInt64(), ga.Siguiente);
						Assert.Equal((uint)c.despues[1].GetInt64(), ga.Pantalla);
						Assert.Equal(c.despues[2].GetInt32(), (int)ga.Opciones);
						Assert.Equal(c.despues.EnumerateArray().Skip(3).Select(x => x.GetString()), gl);
						break;
					case "patrulla":
						var lista = new PuntosDePatrulla();
						foreach (var (paso, i) in c.arg.EnumerateArray().Select((x, i) => (x, i)))
						{
							var v = (ushort)paso[1].GetInt32();
							if (paso[0].GetString() == "agregar")
								lista.Agregar(v);
							else
								lista.Quitar(v);
							Assert.Equal(c.despues[i].EnumerateArray().Select(e => e.GetInt32()), lista.Puntos.Select(p => (int)p));
						}

						break;
					default:
						Assert.Equal(c.despues.GetInt32(), Aritmetica.MaxAbs(c.arg[0].GetInt32(), c.arg[1].GetInt32()));
						break;
				}
			}
		}
	}
}
