using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica.Voz;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	/// <summary>Banco modulo-reglas/voz: lo único de logica/Voz que el juego llama, los acuses de los operarios (Acuses.Edificio y
	/// Acuses.Investigacion). datos/acuses.json lo vuelca herramientas/sonido-exe.py acuses (FUN_0040b97c del edificio y FUN_00461e5a del HQ
	/// en Unicorn, con los conjuntos de FUN_0041b3d6): por caso, los ids del conjunto que el exe manda a sonar (FUN_0046b234) o nada. Solo
	/// el jugador local acusa; esa comprobación la hace quien llama a Acuses.</summary>
	public class VozTests
	{
		static readonly JsonElement Datos = JsonDocument.Parse(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "acuses.json"))).RootElement;

		static int[] Ids(JsonElement c) => c.GetProperty("ids").ValueKind == JsonValueKind.Null ? null : c.GetProperty("ids").EnumerateArray().Select(v => v.GetInt32()).ToArray();

		[Fact]
		public void LosOperariosAcusanComoEnElExe()
		{
			int conjuntos = 0, callan = 0, ajenos = 0;
			foreach (var c in Datos.GetProperty("edificio").EnumerateArray())
			{
				var exe = Ids(c);
				if (c.GetProperty("dueno").GetInt32() != c.GetProperty("local").GetInt32()) { Assert.Null(exe); ajenos++; continue; }
				var rem = Acuses.Edificio(c.GetProperty("tipo").GetInt32(), c.GetProperty("produccion").GetInt32() != -1,
					c.GetProperty("pagados").GetInt32(), c.GetProperty("pasos").GetInt32());
				Assert.True(exe == null ? rem == null : rem != null && exe.SequenceEqual(rem), $"edificio {c}: remake {(rem == null ? "nada" : string.Join(",", rem))}");
				if (exe == null) callan++; else conjuntos++;
			}
			Assert.True(conjuntos > 50 && callan > 100 && ajenos > 30, $"{conjuntos} conjuntos · {callan} callan · {ajenos} ajenos");
		}

		[Fact]
		public void ElCientificoAcusaComoEnElExe()
		{
			int conjuntos = 0;
			foreach (var c in Datos.GetProperty("hq").EnumerateArray())
			{
				var exe = Ids(c);
				if (c.GetProperty("dueno").GetInt32() != c.GetProperty("local").GetInt32()) { Assert.Null(exe); continue; }
				var rem = Acuses.Investigacion(c.GetProperty("investigacion").GetInt32());
				Assert.True(exe == null ? rem == null : rem != null && exe.SequenceEqual(rem), $"hq {c}: remake {(rem == null ? "nada" : string.Join(",", rem))}");
				if (exe != null) conjuntos++;
			}
			Assert.True(conjuntos > 100, $"{conjuntos}");
		}
	}
}
