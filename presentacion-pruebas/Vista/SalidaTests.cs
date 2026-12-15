using System.IO;
using System.Linq;
using System.Text.Json;
using OpenArsenal.Presentacion.Sonido;
using OpenArsenal.Presentacion.Widgets;
using Xunit;

namespace OpenArsenal.Presentacion.Tests.Vista
{
	// datos/salida.json: `vista-capas.py <exe> salida … --casos 30 --semilla 3` (FUN_0044144f y, en los casos impares, FUN_00441473, en
	// color verdadero; cada cuadro la lista de temporizadores baja 0–2 tics y el pulso del reloj y el sonido van al azar).
	public class SalidaTests
	{
		sealed record Caso(int juego, int raton, int raton_despues, int repone, int[] canales_antes, int[] canales, int desvanece, int raiz_148, int cada, int[][] cuadros);

		sealed class Salida : ISalidaConFundido
		{
			public Mezclador Mezclador { get; } = new();
			public bool Pulso { get; set; }
			public int Paradas;
			public void DetenerRocola() => Paradas++;
		}

		sealed class Raiz : Panel
		{
			public int Desactivados;
			public Raiz(Interfaz ui) : base(ui, 1, 0, 0, 640, 480, 0x50, 10, 11, 12, 6) { }
			public override void DesactivarHijos() { Desactivados++; base.DesactivarHijos(); }
		}

		sealed class Flujo : IFlujoMenu
		{
			public readonly System.Collections.Generic.Dictionary<uint, System.Action> Pantallas = new();
			public OpenArsenal.Logica.Puntuacion.PerfilApf Perfil => null;
			public bool Bloqueado() => false;
			public bool Bloqueado2() => false;
			public ushort OpcionesPartida { get; set; }
			public byte ModoPartida { set { } }
			public System.Action Pantalla(uint f) => Pantallas.TryGetValue(f, out var a) ? a : Pantallas[f] = () => { };
			public void PonerPuntero(uint puntero, uint funcion) { }
		}

		/// <summary>Salir de una pantalla (o del juego) apaga el ratón, deja todos los sonidos bajando sin repetirse, funde la pantalla y,
		/// al terminar el fundido, espera un pulso del reloj con el sonido ya callado para detener la rocola y pasar a lo siguiente; al
		/// salir del juego, además la raíz desactiva a sus hijos y lo siguiente es el cierre del programa.</summary>
		[Fact]
		public void SalirConFundidoEsperaElSilencioYUnPulsoComoElExe()
		{
			var casos = JsonSerializer.Deserialize<Caso[]>(File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Vista", "datos", "salida.json")));
			int esperas = 0, llegadas = 0;
			foreach (var c in casos)
			{
				var ui = new Interfaz();
				ui.Raton.Palabra = (ushort)c.raton;
				var s = new Salida();
				for (int i = 0; i < s.Mezclador.Canales.Length; i++)
					s.Mezclador.Canales[i].Banderas = (byte)c.canales_antes[i];
				System.Action siguiente = () => { };
				var raiz = new Raiz(ui);
				ui.Raiz = raiz;
				var d = new Flujo();
				OpenArsenal.Presentacion.Vista.Fundido f;
				if (c.juego != 0)
				{
					f = OpenArsenal.Presentacion.Widgets.Flujo.SalirDelJuego(ui, d, s);
					siguiente = d.Pantallas[0x00408489];
					Assert.Same(d.Pantallas[0x0047b934], f.CadaCuadro);
				}
				else
					f = OpenArsenal.Presentacion.Widgets.Flujo.SalirConFundido(ui, s, siguiente, () => { });
				Assert.Equal(c.raton_despues, ui.Raton.Palabra);
				Assert.True(s.Mezclador.Silencio == (c.desvanece != 0));
				Assert.Equal(c.canales.Take(8), s.Mezclador.Canales.Select(k => (int)k.Banderas));
				Assert.Equal(c.raiz_148, raiz.Desactivados);
				foreach (var q in c.cuadros)
				{
					s.Pulso = q[1] != 0;
					s.Mezclador.Sono = q[2] != 0;
					if (f.EnLista) f.Espera = System.Math.Max(0, f.Espera - q[0]);
					if (ui.Manejador != siguiente) ui.Manejador();
					int man = ui.Manejador == siguiente ? 2 : f.EnLista ? 0 : 1;
					Assert.Equal(q.Skip(3).ToArray(), new[] { f.Nivel, man, s.Paradas > 0 ? 2 : 0 });
					if (man == 1) esperas++;
				}
				if (ui.Manejador == siguiente) llegadas++;
			}
			Assert.True(esperas > 20 && llegadas > 20, $"cuadros en espera {esperas}, salidas completas {llegadas}");
		}
	}
}
