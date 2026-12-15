using System.Linq;
using OpenArsenal.Motor.Generador;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>FUN_00436118 ("sink oil platforms"): marca con 0x8000 en la capa de zonas el agua de barcos que queda a 9–14 pasos del punto de agua de cada sitio donde cabría
		/// una refinería con zona válida (el relleno de 14 pasos pone el bit y el de 8 lo quita), y luego coloca hasta 24 plataformas petroleras (tipo 0xb, sin dueño): con
		/// la distancia de ruta de barcos 40, 32 y 24 (baja 8 cuando ya no hay candidata), elige el sitio donde cabe una plataforma, la zona de 2 celdas más allá tiene el
		/// bit 0x8000, ninguna otra plataforma queda a esa distancia por ruta de barcos y el relleno de 4 pasos por zonas con bit alto alcanza más celdas.</summary>
		public void HundirPlataformas()
		{
			int w = Mundo.Ancho, h = Mundo.Alto;
			var huellaRef = Datos.Edificios.Huella[5];

			Edificio Refineria(int x, int y) => new Edificio(5, x, y)
			{
				Variante = Logica.Construccion.Colocacion.Variante(new MapaColocacion(Mundo), Mundo.Envolver(x, y).X, Mundo.Envolver(x, y).Y, huellaRef)
			};

			void Rellenar(int radio, bool poner)
			{
				for (var y = 0; y < h; y++)
					for (var x = 0; x < w; x++)
					{
						if (!Cabe(5, x, y) || !Capas.ZonaValida(Mundo, x, y))
							continue;
						var pa = Refineria(x, y).PuntoAgua(Mundo);
						var r = new RellenoExe(w, h) { Predicado = AguaTransitable };
						r.Vaciar();
						r.Agregar(pa & 0xff, pa >> 8);
						while (true)
						{
							r.Anillo++;
							r.Tope = r.Cuenta;
							if (r.Anillo > radio)
								break;
							while (r.Siguiente(out var cx, out var cy))
							{
								if (poner) Mundo.Zonas.Poner(cx, cy, 0x8000);
								else Mundo.Zonas.Y(cx, cy, 0x7fff);
							}
						}
					}
			}

			Rellenar(14, true);
			Rellenar(8, false);

			var cuenta = 0x18;
			var distancia = 0x28;
			while ((short)distancia >= 0x18)
			{
				var mejor = 0;
				int mx = 0, my = 0;
				for (var y = 0; y < h; y++)
					for (var x = 0; x < w; x++)
					{
						if ((Mundo.Zonas.Cruda(x + 2, y + 2) & 0x8000) == 0 || !Cabe(11, x, y))
							continue;
						var proto = new Edificio(11, Mundo.Envolver(x, y).X, Mundo.Envolver(x, y).Y);
						var pa = proto.PuntoAgua(Mundo);
						var n = RellenoExe.Contar(w, h, pa & 0xff, pa >> 8, 4, (cx, cy) => Capas.BitAltoDeZona(Mundo, cx, cy) != 0);
						if (mejor < n && !PlataformaPorRutaDeBarcos(pa, distancia))
						{
							my = y; mx = x; mejor = n;
						}
					}

				if (mejor < 1)
				{
					distancia -= 8;
					continue;
				}

				CrearEdificio(11, 0xff, 0xff, mx, my);
				if (--cuenta == 0)
					break;
			}
		}

		/// <summary>FUN_00435b41 con el origen en el punto de agua: ¿otra plataforma sin dueño a la que llegue una ruta de barcos (tipo 0x13) de costo menor que el tope?</summary>
		bool PlataformaPorRutaDeBarcos(int origen, int tope) => RutaAOtroEdificio(origen, 0x13, tope, 11, true);

		/// <summary>FUN_00435b41: ¿algún edificio sin dueño del tipo dado tiene una ruta del tipo de unidad <paramref name="tipoRuta"/> de costo menor que el tope desde
		/// <paramref name="origen"/> hasta su punto de agua (<paramref name="agua"/>) o su entrada?</summary>
		bool RutaAOtroEdificio(int origen, int tipoRuta, int tope, int tipo, bool agua) =>
			Edificios.Any(e => e.Tipo == tipo && e.Dueno == 0xff && Mundo.CostoRuta(tipoRuta, origen, agua ? e.PuntoAgua(Mundo) : e.Entrada(Mundo), tope, out _));
	}
}
