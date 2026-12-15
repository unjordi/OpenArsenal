using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using OpenArsenal.Motor.Archivos;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Guardar la partida en curso (FUN_00475c69 → FUN_00432e95 sobre el estado vivo) contra el exe: motor-pruebas/datos/guardar-curso*-exe.json
	// lo vuelca diferencial/prueba_guardar_curso.py (el exe carga la partida 04 con su cargador, corre N ticks con los objetos que corre el
	// Motor y la guarda como partida con el jugador «Ana»; uno por escenario: la partida sola y con toda la IA del campamento corriendo).
	// Con GUARDAR_CURSO_VOLCAR = una carpeta, deja el archivo del Motor de cada fila.
	public class GuardarCursoTests
	{
		static string Raiz()
		{
			for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
				if (File.Exists(Path.Combine(d.FullName, "motor-pruebas", "datos", "guardar-curso-exe.json")))
					return d.FullName;
			return null;
		}

		static System.Collections.Generic.IEnumerable<(string Nombre, JsonElement Doc)> Escenarios(string raiz) =>
			Directory.GetFiles(Path.Combine(raiz, "motor-pruebas", "datos"), "guardar-curso*-exe.json").OrderBy(f => f)
				.Select(f => (Path.GetFileName(f), JsonDocument.Parse(File.ReadAllText(f)).RootElement));

		static System.Collections.Generic.List<(string, string[])> Bases(string raiz) =>
			JsonDocument.Parse(File.ReadAllText(Path.Combine(raiz, "motor-pruebas", "datos", "bases-nombres-exe.json"))).RootElement
				.EnumerateArray().Select(b => (b.GetProperty("nacionalidad").GetString(), new string[b.GetProperty("nombres").GetInt32()])).ToList();

		static Partida Armar(JsonElement doc, Escenario esc, System.Collections.Generic.List<(string, string[])> bases)
		{
			var p = new Partida(esc, null, new OpenArsenal.Logica.Unidades.Nombres(bases), null, misilesDelArchivo: true);
			if (doc.TryGetProperty("perillas", out var pe))
			{
				p.DespachoEnRecuento = pe.TryGetProperty("DESPACHO_RECUENTO", out _);
				p.GruposEnRecuento = pe.TryGetProperty("GRUPOS_RECUENTO", out _);
				p.RadarEnRecuento = pe.TryGetProperty("RADAR_RECUENTO", out _);
			}

			return p;
		}

		/// <summary>El jugador guarda la partida 04 tras N ticks y el archivo es el mismo que guarda el exe: lo que se movió, lo que se produjo
		/// y gastó, los misiles y los efectos en vuelo, las unidades nuevas y las plazas del aeródromo.</summary>
		[ConRecursosFact]
		public void LaPartidaEnCursoSeGuardaComoEnElExe()
		{
			var raiz = Raiz();
			Assert.NotNull(raiz);
			var bases = Bases(raiz);
			var volcado = System.Environment.GetEnvironmentVariable("GUARDAR_CURSO_VOLCAR");
			var fallos = new System.Collections.Generic.List<string>();
			var n = 0;
			foreach (var (nombre, doc) in Escenarios(raiz))
			{
				var ruta = Path.Combine(raiz, "recursos", "V2", doc.GetProperty("archivo").GetString());
				foreach (var f in doc.GetProperty("filas").EnumerateArray())
				{
					var ticks = f.GetProperty("ticks").GetInt32();
					var p = Armar(doc, Escenario.Leer(ruta), bases);
					for (var t = 0; t < ticks; t++)
						p.Tick();
					var bytes = p.GuardarEnCurso("Ana");
					if (volcado != null)
						File.WriteAllBytes(Path.Combine(volcado, $"{nombre}-motor-{ticks}.gam"), bytes);
					var sha1 = System.Convert.ToHexString(SHA1.HashData(bytes)).ToLowerInvariant();
					if (bytes.Length != f.GetProperty("largo").GetInt32() || sha1 != f.GetProperty("sha1").GetString())
						fallos.Add($"{nombre} a {ticks} ticks: {bytes.Length} B {sha1} (exe {f.GetProperty("largo").GetInt32()} B {f.GetProperty("sha1").GetString()})");
					n++;
				}
			}

			Assert.True(n >= 5, "faltan filas del exe");
			Assert.True(fallos.Count == 0, string.Join("\n", fallos));
		}

		/// <summary>Los grupos de control (+0x50 de cada unidad) viajan con la partida: los que trae el archivo se leen, el que el jugador asigna o
		/// quita se guarda y al cargar vuelve; un objeto sin grupo se guarda en 0xff.</summary>
		[ConRecursosFact]
		public void LosGruposDeControlSobrevivenAlGuardarYCargar()
		{
			var raiz = Raiz();
			Assert.NotNull(raiz);
			var bases = Bases(raiz);
			var doc = Escenarios(raiz).First().Doc;
			var ruta = Path.Combine(raiz, "recursos", "V2", doc.GetProperty("archivo").GetString());
			var esc = Escenario.Leer(ruta);
			var conGrupo = esc.Unidades.Where(u => u.B4c[4] != 0xff).Select(u => u.Id).ToList();
			var p = Armar(doc, esc, bases);
			Assert.Equal(conGrupo.Count, p.GrupoDeControl.Count);   // lo que trae el archivo
			var libre = esc.Unidades.First(u => u.Lista == 0 && u.Tipo != 1 && u.B4c[4] == 0xff).Id;
			p.GrupoDeControl[libre] = 7;
			if (conGrupo.Count > 0)
				p.GrupoDeControl.Remove(conGrupo[0]);
			var cargada = Armar(doc, Escenario.Leer(p.GuardarEnCurso("Ana")), bases);
			Assert.Equal(7, cargada.GrupoDeControl[libre]);
			if (conGrupo.Count > 0)
				Assert.False(cargada.GrupoDeControl.ContainsKey(conGrupo[0]));
			Assert.Equal(p.GrupoDeControl.OrderBy(k => k.Key), cargada.GrupoDeControl.OrderBy(k => k.Key));
		}

		/// <summary>El jugador guarda la partida en curso, la carga y sigue: la guardada de nuevo a los N ticks más es la que guarda el exe tras
		/// cargar la misma.</summary>
		[ConRecursosFact]
		public void CargarLaPartidaGuardadaYSeguirDaLoMismoQueEnElExe()
		{
			var raiz = Raiz();
			Assert.NotNull(raiz);
			var bases = Bases(raiz);
			foreach (var (nombre, doc) in Escenarios(raiz))
			{
				var ruta = Path.Combine(raiz, "recursos", "V2", doc.GetProperty("archivo").GetString());
				var carga = doc.GetProperty("carga");
				var p = Armar(doc, Escenario.Leer(ruta), bases);
				for (var t = 0; t < carga.GetProperty("desde").GetInt32(); t++)
					p.Tick();
				var cargada = Armar(doc, Escenario.Leer(p.GuardarEnCurso("Ana")), bases);
				for (var t = 0; t < carga.GetProperty("ticks").GetInt32(); t++)
					cargada.Tick();
				var bytes = cargada.GuardarEnCurso("Ana");
				Assert.True(carga.GetProperty("largo").GetInt32() == bytes.Length, $"{nombre}: largo {bytes.Length} (exe {carga.GetProperty("largo").GetInt32()})");
				Assert.Equal(carga.GetProperty("sha1").GetString(), System.Convert.ToHexString(SHA1.HashData(bytes)).ToLowerInvariant());
			}
		}
	}
}
