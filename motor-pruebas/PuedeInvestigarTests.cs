using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Motor.Unidades;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// datos/puede-investigar.json (diferencial/prueba_puede_investigar.py): FUN_0046202a como la llama el menú del HQ, con lo investigado y lo
	// investigable de cada dueño y la nación del HQ al azar, y los 39 temas por caso.
	public class PuedeInvestigarTests
	{
		sealed record Caso(int dueno, int nacion, ulong investigado, ulong investigable, int[] puede);

		sealed class Partida : IPartidaInvestigacion
		{
			public ulong Investigado, Investigable;
			public bool Investigable_(int tema) => (Investigable >> tema & 1) != 0;
			bool IPartidaInvestigacion.Investigable(int dueno, int tecnologia) => Investigable_(tecnologia);
			ulong IPartidaInvestigacion.InvestigadoDe(int dueno) => Investigado;
			void IPartidaInvestigacion.AltaInvestigado(int dueno, int tecnologia) { }
			bool IPartidaInvestigacion.Cpu(int dueno) => false;
			uint IPartidaInvestigacion.Finanzas(int dueno) => 0;
			int IPartidaInvestigacion.Altruismo(int dueno) => 0;
			uint IPartidaInvestigacion.Registro504(int dueno) => 0;
			IReadOnlyList<Edificio> IPartidaInvestigacion.EdificiosEnOrden => new List<Edificio>();
			Logica.IAzar IPartidaInvestigacion.Azar => null;
			void IPartidaInvestigacion.Avisar(int id, int dueno, int vida, int lugar, int retardo) { }
		}

		/// <summary>Los temas que ofrece el menú de investigación del HQ (los que puede investigar su dueño) son los del exe.</summary>
		[Fact]
		public void ElMenuDeInvestigacionOfreceLosTemasDelExe()
		{
			var raiz = new DirectoryInfo(System.AppContext.BaseDirectory);
			while (!File.Exists(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "puede-investigar.json")))
				raiz = raiz.Parent;
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(raiz.FullName, "motor-pruebas", "datos", "puede-investigar.json")));
			Assert.NotEmpty(casos);
			Assert.Contains(casos, c => c.puede.Contains(1));
			Assert.Contains(casos, c => c.puede.Contains(0));
			foreach (var c in casos)
			{
				var p = new Partida { Investigado = c.investigado, Investigable = c.investigable };
				var hq = new Edificio(10, 0, 0) { Dueno = c.dueno, Variante = c.nacion };
				var remake = Enumerable.Range(0, 0x27).Select(t => Investigacion.PuedeInvestigar(hq, t, p) ? 1 : 0).ToArray();
				Assert.True(c.puede.SequenceEqual(remake), $"dueño {c.dueno} nación {c.nacion}: exe {string.Join("", c.puede)} remake {string.Join("", remake)}");
			}
		}
	}
}
