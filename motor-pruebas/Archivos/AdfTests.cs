using System;
using System.IO;
using System.Linq;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// El contenedor .adf (Infra.Adf): dos registros copiados byte a byte de arsenal2.adf (V2.0D; índices 117 y 196) y lo que el exe
	// descomprime de ellos (FUN_00401768 en Unicorn, diferencial/prueba_adf.py); el comodín de FindInAdf (FUN_004020f3) con valores del exe.
	public class AdfTests
	{
		static readonly System.Text.Json.JsonElement Exe = AdfExe.Raiz;
		static string Origin => AdfExe.Origen;
		static string Adu => AdfExe.Adu;

		static Adf Contenedor(string origin = null) => new(Convert.FromHexString((origin ?? Origin) + Adu));

		[Fact]
		public void LeeLosRegistrosYDescomprimeComoElExe()
		{
			var adf = Contenedor();
			var exe = Exe.GetProperty("registros").EnumerateArray().ToArray();
			Assert.Equal(2, exe.Length);
			Assert.Equal(exe.Select(r => (r.GetProperty("nombre").GetString(), r.GetProperty("tamano").GetInt32(), r.GetProperty("comprimido").GetInt32())).ToArray(),
				adf.Registros.Select(r => (r.Nombre, r.Tamano, r.Comprimido)).ToArray());
			for (var k = 0; k < 2; k++)
				Assert.Equal(exe[k].GetProperty("datos").GetString(), Convert.ToHexString(adf.Extraer(adf.Registros[k])).ToLowerInvariant());
		}

		[Fact]
		public void UnTamanoDeclaradoQueNoCuadraEsError()
		{
			// el tamaño declarado de origin.txt en 16 (0x10) en vez de 15: «uncompress 5 error»
			var adf = Contenedor(Origin.Replace("80000f000000", "800010000000"));
			Assert.Equal(16, adf.Registros[0].Tamano);
			Assert.Throws<InvalidDataException>(() => adf.Extraer(adf.Registros[0]));
		}

		// datos/comodin.json: `diferencial/captura_comodin.py <exe>`: 3000 pares (nombre, patrón) con '?', '*' y nombres que empiezan o acaban en '.'
		// y lo que responde FUN_004020f3.
		[Fact]
		public void ElComodinEsElDelExeEnPatronesAlAzar()
		{
			var casos = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "datos", "comodin.json"))).RootElement;
			Assert.NotEmpty(casos.EnumerateArray());
			int cumplen = 0, total = 0;
			foreach (var c in casos.EnumerateArray())
			{
				var nombre = c.GetProperty("nombre").GetString();
				var patron = c.GetProperty("patron").GetString();
				var exe = c.GetProperty("cumple").GetBoolean();
				Assert.True(exe == Adf.Comodin(nombre, patron), $"nombre «{nombre}» patrón «{patron}»: exe {exe}");
				total++;
				cumplen += exe ? 1 : 0;
			}

			Assert.InRange(cumplen, 1, total - 1);   // el escenario tiene los dos resultados
		}

		[Fact]
		public void EstaEnAdfComoElExe()
		{
			var adf = Convert.FromHexString(Origin + Adu);
			var consultas = Exe.GetProperty("esta").EnumerateArray().ToArray();
			Assert.Contains(consultas, c => c.GetProperty("esta").GetBoolean());
			Assert.Contains(consultas, c => !c.GetProperty("esta").GetBoolean());   // el escenario trae las dos respuestas
			foreach (var c in consultas)
				Assert.True(c.GetProperty("esta").GetBoolean() == Adf.EstaEnAdf(adf, c.GetProperty("nombre").GetString()), c.GetProperty("nombre").GetString());
		}

		[Fact]
		public void BorrarYLimpiarComoElExe()
		{
			var exe = Exe.GetProperty("borrar");
			var adf = Convert.FromHexString(Origin + Adu);
			Assert.Equal(exe.GetProperty("borro").GetBoolean(), Adf.Borrar(adf, exe.GetProperty("nombre").GetString()));
			Assert.Equal(exe.GetProperty("tras").GetString(), Convert.ToHexString(adf).ToLowerInvariant());
			Assert.Equal(exe.GetProperty("limpio").GetString(), Convert.ToHexString(Adf.Limpiar(adf)).ToLowerInvariant());
		}

		[Fact]
		public void UnRegistroCuyaCabeceraTerminaEnElFinSeLista()
		{
			// FindInAdf (FUN_00402180) lee los 8 bytes de tamaño y comprimido sin comprobar cuántos llegaron: con exactamente 8 al final
			// del archivo el registro (vacío) se lista
			var cola = new System.Collections.Generic.List<byte>(Adf.Etiqueta("x.txt")) { 0 };
			cola.AddRange(new byte[8]);
			var adf = new Adf(Convert.FromHexString(Origin).Concat(cola).ToArray());
			Assert.Equal(new[] { "origin.txt", "x.txt" }, adf.Buscar("*.*", false));
		}

		[Fact]
		public void BuscarRespetaElPatronYElArchivoSuelto()
		{
			var adf = Contenedor();
			Assert.Equal(new[] { "arsen2_002.adu" }, adf.Buscar("*.adu", false));
			Assert.Equal(new[] { "origin.txt", "arsen2_002.adu" }, adf.Buscar("*.*", false));
			Assert.Equal(new[] { "arsen2_002.adu" }, adf.Buscar("*.*", false, n => n == "origin.txt"));
		}
	}
}
