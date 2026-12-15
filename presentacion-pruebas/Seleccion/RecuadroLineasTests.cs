using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Logica.Interfaz;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	public class RecuadroLineasTests
	{
		sealed record CasoLinea(int tipo, string clase, int vslot, string fun, System.Text.Json.JsonElement[][] sprintf,
			System.Text.Json.JsonElement[] arma, int danio, int bono, int banderas_arma, int carga, int banderas, string linea);

		/// <summary>Las líneas del recuadro de cada clase contra el exe: blindaje (FUN_00419ba4) y experiencia (FUN_004199e9) con los valores
		/// que el exe lee, y las de arma 0x368/0x36c/0x370 (FUN_00419c9d, FUN_004679b9, FUN_00467eb1, FUN_0046842d, FUN_004688f7,
		/// FUN_0046890d, FUN_00471318, FUN_0040820c, FUN_0046fe4f, FUN_00404e92, FUN_00404eb5, FUN_00404ed8, FUN_00407d10, con FUN_00419c33): qué tipo
		/// tiene cada línea, su etiqueta y su arma fija salen de las tablas del remake; el daño y el bono, del exe.</summary>
		[Fact]
		public void LasLineasDelRecuadroSonLasDelExe()
		{
			// datos/recuadro-lineas.json: `herramientas/recuadro-exe.py <exe> lineas … --casos 220 --semilla 1` (los 55 tipos cuatro veces)
			var casos = System.Text.Json.JsonSerializer.Deserialize<CasoLinea[]>(System.IO.File.ReadAllText(
				System.IO.Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "recuadro-lineas.json")));
			var visto = new System.Collections.Generic.Dictionary<string, int>();
			foreach (var c in casos)
			{
				if (c.vslot == 0x358 || c.vslot == 0x360)
				{
					var s0 = c.sprintf[0];
					var info = c.vslot == 0x360
						? Recuadro.Info(s0[1].GetInt32(), s0[2].GetInt32(), 0, 0)[0]
						: Recuadro.Info(0, 0, s0[1].GetInt32(), c.sprintf.Length > 1 ? c.sprintf[1][2].GetInt32() : 0)[1];
					Assert.Equal(c.linea, info);
				}
				else
				{
					string etiqueta = null;
					int? armaFija = null;
					var propia = Recuadro.LineasPropias.FirstOrDefault(l => l.Vslot == c.vslot && l.Tipos.Contains(c.tipo));
					var porVslot = Recuadro.LineasPorVslot.FirstOrDefault(l => l.Vslot == c.vslot && l.Tipos.Contains(c.tipo));
					if (propia.Tipos != null)
						(etiqueta, armaFija) = (Recuadro.EtiquetaCarga(propia.Etiqueta, c.carga), propia.Arma);
					else if (porVslot.Tipos != null)
						etiqueta = Recuadro.EtiquetaCarga(porVslot.Etiqueta, c.carga);
					else if (c.tipo is 21 or 44 && c.vslot == 0x36c)
					{
						if (Recuadro.LineaSubmarino(c.banderas) is { } sub)
							(etiqueta, armaFija) = sub;
					}
					else if (c.tipo is >= 29 and <= 38)
					{
						if (Recuadro.LineaPosado(c.vslot, OpenArsenal.Motor.Datos.VueloModos.Registro[c.tipo - 29]) is { } p)
							(etiqueta, armaFija) = p;
					}
					else if (c.vslot == 0x368)   // la genérica de tierra y mar (FUN_00419c9d)
						etiqueta = Recuadro.EtiquetaArma(c.banderas_arma);
					var esperado = etiqueta == null ? null : Recuadro.LineaArma(etiqueta, c.danio, c.bono);
					Assert.True(esperado == c.linea, $"tipo {c.tipo} vslot {c.vslot:x} (FUN_{c.fun}): exe «{c.linea}» · remake «{esperado}»");
					if (armaFija is { } a)
						Assert.Equal(a, c.arma[0].GetInt32());
					if (esperado != null)
						visto[c.fun] = visto.GetValueOrDefault(c.fun) + 1;
				}
			}
			var funciones = new[] { "00419c9d", "004679b9", "00467eb1", "0046842d", "004688f7", "0046890d", "00471318", "0046fe4f", "00404e92",
				"00404eb5", "00404ed8", "00407d10", "0040820c", "00403921", "00403953", "00403985" };
			Assert.True(funciones.All(f => visto.GetValueOrDefault(f) > 0), $"sin ejercer: {string.Join(", ", funciones.Where(f => !visto.ContainsKey(f)))}");
			Assert.Contains(casos, c => c.vslot == 0x358 && c.sprintf.Length > 1);
			Assert.Contains(casos, c => c.vslot == 0x358 && c.sprintf.Length == 1);
		}
	}
}
