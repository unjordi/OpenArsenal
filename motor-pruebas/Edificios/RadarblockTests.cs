using System.Linq;
using Xunit;

namespace OpenArsenal.Motor.Tests.Edificios
{
	/// <summary>Banco edificio/radarblock (docs/tabla-edificios.csv idx 7). FUN_0040e3d7 (la 0x1a8 del radar): el bombardero 2418 (tipo 50, dueño 2,
	/// en vuelo) con el radar 1552 del dueño 7 en su enlace 3; la espera +0x49 del radar llega a 0 y el recuento avisa el aviso de aviones enemigos
	/// (0xef) al dueño 7. Los ticks de cada aviso en 900 ticks, con el bombardero apuntando al radar o sin apuntar, son los del exe
	/// (datos/edificios.json, diferencial/captura_edificios.py).</summary>
	public class RadarblockTests
	{
		[ConRecursosFact]
		public void ElRadarAvisaSoloDelBombarderoQueApuntaASuDuenoComoElExe()
		{
			foreach (var apunta in new[] { true, false })
			{
				var exe = CapturaEdificios.Radar(apunta);
				var p = Partida04.Cargar();
				p.RadarEnRecuento = true;
				p.Cuerpo(2418).Vida = 1000;   // el del archivo trae 3 de vida y lo derriba el combate aéreo antes del recuento 831: se mide el radar
				if (apunta)
					p.Cuerpo(2418).Trabajos.Enlazar(3, p.PorId(1552));
				var avisos = new System.Collections.Generic.List<int>();
				for (var t = 0; t < 900; t++)
				{
					p.Tick();
					if (p.AvisosDelTick.Any(a => a.Item1 == 0xef && a.Item2 == 7))
						avisos.Add(t);
				}

				Assert.Equal(exe, avisos);
				Assert.Equal(apunta, exe.Length > 0);   // el escenario distingue las dos direcciones: sin blanco sobre el radar no hay aviso
			}
		}
	}
}
