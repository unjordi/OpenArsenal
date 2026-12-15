using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Vista;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// datos/fundido.json: `vista-capas.py <exe> fundido … --casos 40 --semilla 2` (FUN_0045aa7a y su paso FUN_0045aa10 cuadro a cuadro, con
	// la lista de temporizadores bajando 0–2 tics por cuadro).
	public class FundidoTests
	{
		sealed record Caso(int aclarar, int con_cada, int abe2, int[][] cuadros);

		/// <summary>El fundido sube o baja su nivel, recarga su espera, suelta el temporizador, pasa a la pantalla siguiente y devuelve el dibujo
		/// normal cuadro a cuadro como el exe.</summary>
		[Fact]
		public void ElFundidoAvanzaComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "fundido.json")));
			// terminan oscureciendo y aclarando, y otros a medias
			Assert.Contains(casos, c => c.aclarar == 0 && c.cuadros[^1][3] == 1);
			Assert.Contains(casos, c => c.aclarar == 1 && c.cuadros[^1][3] == 1);
			Assert.Contains(casos, c => c.cuadros[^1][3] == 0);
			Assert.Contains(casos, c => c.abe2 == 1);
			foreach (var c in casos)
			{
				var ui = new Interfaz();
				int siguientes = 0, llamadas = 0;
				System.Action siguiente = () => siguientes++;
				var cada = c.con_cada != 0 ? (System.Action)(() => llamadas++) : null;
				var f = c.abe2 != 0 ? Fundido.IniciarEnColorVerdadero(ui, siguiente, cada) : Fundido.Iniciar(ui, siguiente, cada, c.aclarar != 0);
				for (int i = 0; i < c.cuadros.Length; i++)
				{
					var e = c.cuadros[i];
					if (f.EnLista)
						f.Espera = System.Math.Max(0, f.Espera - e[0]);
					if (ui.Manejador != siguiente)
						ui.Manejador();
					var man = ui.Manejador == siguiente ? 1 : 0;
					Assert.True(new[] { f.Nivel, f.Espera, man, f.EnLista ? 1 : 0, f.DibujoNormal ? 1 : 0, llamadas }.SequenceEqual(e.Skip(1)),
						$"cuadro {i} (aclarar {c.aclarar}): exe [{string.Join(",", e.Skip(1))}] · remake [{f.Nivel},{f.Espera},{man},{(f.EnLista ? 1 : 0)},{(f.DibujoNormal ? 1 : 0)},{llamadas}]");
				}
			}
		}
	}
}
