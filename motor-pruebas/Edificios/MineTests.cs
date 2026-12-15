using System.Linq;
using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/mine (docs/tabla-edificios.csv idx 12). La 0x1a8 de la mina (FUN_0040e138) desde el recuento: la cuenta +0x49 de cada
	/// mina de la partida 04 antes y tras 52 ticks (dos recuentos), medida en el exe (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class MineTests
	{
		[ConRecursosFact]
		public void LaMinaCuentaYSorteaComoElExe()
		{
			var p = Partida04.CargarDelArchivo();
			var minas = CapturaEdificios.Minas();
			Assert.Equal(16, minas.Length);
			Assert.Equal(minas.Select(m => m.Antes), minas.Select(m => p.EdificiosPorId[m.Id].Cantidad));
			for (var t = 0; t < 52; t++)
				p.Tick();
			Assert.Equal(minas.Select(m => m.Despues), minas.Select(m => p.EdificiosPorId[m.Id].Cantidad));
		}
	}
}
