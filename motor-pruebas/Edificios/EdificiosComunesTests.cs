using System.Linq;
using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/comunes: lo que todo edificio hace al cargar una partida (partes animadas por tipo, variante y fuego), medido en
	/// el exe sobre la partida 04 (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class EdificiosComunesTests
	{
		[ConRecursosFact]
		public void CadaEdificioDeLaPartida04CargaLasPartesAnimadasDelExe()
		{
			var p = Partida04.CargarDelArchivo();
			var filas = CapturaEdificios.Edificios();
			foreach (var f in filas)
				Assert.True(f.Partes == CapturaEdificios.Partes(p.EdificiosPorId[f.Id]), $"edificio {f.Id} (tipo {f.Tipo}): exe «{f.Partes}»");
			Assert.Equal(filas.Count(f => f.Partes != ""), p.Edificios.Count(e => e.Partes.Count > 0));
		}
	}
}
