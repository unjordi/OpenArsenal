using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using OpenArsenal.Logica.Reloj;
using Xunit;

namespace OpenArsenal.Logica.Tests
{
	// Banco modulo-reglas/reloj. datos/reloj.json: `diferencial/captura_reloj.py <exe>`: el texto de un tiempo (FUN_004717a0, 285 duraciones
	// entre 0 s y 2^32−1 con los bordes de cada unidad) y las centésimas por pulso de cada nivel de velocidad 0–255 (FUN_0044dad1 →
	// DAT_004c4d6c). El marcapasos que las consume lo fija motor-pruebas/BucleTests con prueba_bucle.py.
	public class RelojTests
	{
		sealed record DuracionExe(uint segundos, string texto);
		sealed record NivelExe(int nivel, int centesimas);
		sealed record Captura(DuracionExe[] tiempos, NivelExe[] velocidades);

		static readonly Captura Exe = JsonSerializer.Deserialize<Captura>(
			File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "datos", "reloj.json")))!;

		[Fact]
		public void ElTextoDeUnTiempoEsElDelExe()
		{
			Assert.NotEmpty(Exe.tiempos);
			foreach (var c in Exe.tiempos)
				Assert.Equal((c.segundos, c.texto), (c.segundos, Tiempo.Texto(c.segundos)));
		}

		[Fact]
		public void CadaNivelDeVelocidadDaLasCentesimasDelExe()
		{
			Assert.NotEmpty(Exe.velocidades);
			foreach (var v in Exe.velocidades)
				Assert.Equal((v.nivel, v.centesimas), (v.nivel, Velocidad.CentesimasPorPulso(v.nivel)));
		}
	}
}
