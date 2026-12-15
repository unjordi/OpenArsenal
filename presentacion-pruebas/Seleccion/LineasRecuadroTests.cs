using System.Linq;
using System.Text.Json;
using OpenArsenal.Logica.Interfaz;
using OpenArsenal.Presentacion.SeleccionDelJugador;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.SeleccionDelJugador
{
	// datos/recuadro-lineas.json (herramientas/recuadro-exe.py lineas): por tipo y vslot, la línea que escribe el exe, su arma (id y etiqueta), el
	// daño y el bono que leyó, y las banderas +0x30 y la carga +0x70 del objeto. El remake elige arma y etiqueta con LineasRecuadro y lee el daño
	// de la tabla de armas.
	public class LineasRecuadroTests
	{
		sealed record Caso(int tipo, int vslot, JsonElement[][] sprintf, JsonElement[] arma, int danio, int bono, int carga, int banderas, string linea);

		static Caso[] Casos() => JsonSerializer.Deserialize<Caso[]>(System.IO.File.ReadAllText(
			System.IO.Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "recuadro-lineas.json")));

		/// <summary>El arma y la etiqueta de cada renglón de armas, y el daño de esa arma, son los que el exe escribe para cada unidad.</summary>
		[Fact]
		public void ElArmaDeCadaRenglonEsLaDelExe()
		{
			var casos = Casos().Where(c => c.vslot is 872 or 876 or 880).ToArray();
			Assert.NotEmpty(casos);
			var conLinea = 0;
			foreach (var c in casos)
			{
				var r = LineasRecuadro.Arma(c.vslot, c.tipo, c.banderas, c.carga);
				if (c.linea == null)
				{
					Assert.True(r == null, $"tipo {c.tipo} vslot {c.vslot:x}: el exe no escribe línea y el remake sí");
					continue;
				}

				conLinea++;
				Assert.True(r is { } x && x.Arma == c.arma[0].GetInt32(), $"tipo {c.tipo} vslot 0x{c.vslot:x}: arma exe {c.arma[0]} remake {r?.Arma}");
				var reg = Motor.Datos.Armas.Registro[r.Value.Arma];
				Assert.Equal(c.danio, reg[8] | reg[9] << 8);
				Assert.Equal(c.linea, Recuadro.LineaArma(r.Value.Etiqueta, c.danio, c.bono));
			}

			Assert.True(conLinea > 300);
		}

		/// <summary>El blindaje del renglón de armadura y la base de la experiencia son los de las tablas: el exe imprime el de la tabla del tipo
		/// y su umbral de defensa es la base del tipo desplazada por el nivel.</summary>
		[Fact]
		public void LaArmaduraYLaExperienciaPartenDeLasTablasDelTipo()
		{
			var n = 0;
			foreach (var c in Casos().Where(c => c.vslot is 856 or 864))
			{
				if (c.tipo >= Motor.Datos.Unidades.Blindaje.Length)
					continue;
				if (c.vslot == 856)
					Assert.Equal(Motor.Datos.Unidades.Blindaje[c.tipo], c.sprintf[0][1].GetInt32());
				else
				{
					var umbral = c.sprintf[0][2].GetInt32();
					var b = Motor.Datos.Unidades.BaseXp[c.tipo];
					Assert.True(b == 0 ? umbral == 0 : umbral % b == 0 && (umbral / b & umbral / b - 1) == 0, $"tipo {c.tipo}: umbral {umbral} base {b}");
				}

				n++;
			}

			Assert.True(n > 0, "el volcado no trae renglones de armadura ni de experiencia");
		}

		sealed record CasoImpactos(int tipo, int impactos, int escala, int @def, int vida, long maximo, string linea);

		/// <summary>Los tipos con renglón de impactos (vslot 0x8c) y su máximo (vslot 0x110 = la fuerza de la experiencia con el nivel ofensivo del
		/// objeto) son los del exe, y la línea sale de Recuadro.LineaImpactos.</summary>
		[Fact]
		public void LosImpactosSonLosDelExe()
		{
			var casos = JsonSerializer.Deserialize<CasoImpactos[]>(System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "Seleccion", "datos", "recuadro-impactos.json")));
			Assert.NotEmpty(casos);
			Assert.Equal(casos.Where(c => c.vida != 0).Select(c => c.tipo).Distinct().OrderBy(t => t), LineasRecuadro.ConVida.OrderBy(t => t));
			foreach (var c in casos.Where(c => c.vida != 0))
			{
				var xp = new Logica.Unidades.Experiencia(Motor.Datos.Unidades.BaseXp[c.tipo], Motor.Datos.Unidades.Blindaje[c.tipo]);
				xp.FijarNiveles(c.@def, c.escala);
				Assert.True(c.maximo == xp.Fuerza, $"tipo {c.tipo} escala {c.escala}: exe {c.maximo} remake {xp.Fuerza}");
				Assert.Equal(c.linea, Recuadro.LineaImpactos(true, c.impactos, xp.Fuerza, c.escala));
			}
		}
	}
}
