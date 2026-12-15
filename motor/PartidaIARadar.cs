using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	/// <summary>La 0x1a8 del radar (tipo 7) en el recuento.</summary>
	public sealed partial class Partida
	{
		/// <summary>El recuento corre la 0x1a8 de los radares (FUN_0040e3d7).</summary>
		public bool RadarEnRecuento;

		/// <summary>FUN_0040e3d7 (Logica.Edificios.Radar): fuera del editor, su espera +0x49 baja 1. Por cada objeto de la lista de vuelo
		/// (DAT_004c7e80), a menos de 50 del centro del radar (0xbc), no aliado del dueño (0xd8 = FUN_0045472d → FUN_004119d2) y con blanco
		/// (enlace 3) del dueño que no vuela (0x38) o sin dueño, estando él o su blanco a menos de 30: lo avista el campamento (~FUN_00422fa2);
		/// con la espera en 0 y bombardero (0x74: 50–52), el aviso de aviones enemigos (0xef, vida 0, en el centro; ~FUN_00442f75) y espera 45 (al
		/// local, el sonido 6 en su centro); con la bomba atómica (0x78: 52 con +0x30 &amp; 0x80000), "Atomic
		/// bomber approaching" (0x319, vida 20).</summary>
		void RadarRecuento(Edificio e)
		{
			if (e.Cantidad != 0)
				e.Cantidad--;
			var centro = e.Centro(Mundo);
			int cx = centro & 0xff, cy = centro >> 8;
			foreach (var a in Vuelo.ToArray())
			{
				var ca = CeldaDe(a);
				var d = (byte)Mundo.Distancia(cx, cy, ca & 0xff, ca >> 8);
				var da = DuenoDe(a);
				if (d >= Logica.Edificios.Radar.Alcance || da < 8 && (diplomacia[e.Dueno * 8 + da] & 1) != 0)
					continue;
				if (EnlaceSinCuerpo(a, 3) is not { } b)
					continue;
				var db = DuenoDe(b);
				if (!(db == e.Dueno && !(b is Avion || EsUnidad(b) && Datos30Tipo(b) >= 45) || db == 0xff))
					continue;
				var cb = CeldaDe(b);
				if (d >= Logica.Edificios.Radar.Cercania && (byte)Mundo.Distancia(cx, cy, cb & 0xff, cb >> 8) >= Logica.Edificios.Radar.Cercania)
					continue;
				AvistarObjeto(e.Dueno, a);
				var (tipo, _, banderas) = Datos30(a);
				if (e.Cantidad == 0 && Logica.Edificios.Radar.Bombardero(tipo))
				{
					Avisar(Logica.Edificios.Radar.AvisoAviones, e.Dueno, 0, centro, 0);
					if (e.Dueno == Local)
						SonarEn(6, centro);   // el sonido 6 en su punto 0xbc
					e.Cantidad = Logica.Edificios.Radar.Enfriamiento;
				}

				if (Unidad.BombaAtomica(tipo, (uint)banderas))
					Avisar(Logica.Edificios.Radar.AvisoAtomico, e.Dueno, Logica.Edificios.Radar.VidaAtomico, centro, 0);
			}
		}
	}
}
