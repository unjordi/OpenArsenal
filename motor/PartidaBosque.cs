using System.Collections.Generic;

namespace OpenArsenal.Motor
{
	/// <summary>El bosque del generador de mapas ("plant forest"): FUN_00472a3f siembra un árbol por celda según el tile y lo hace crecer.</summary>
	public sealed partial class Partida
	{
		/// <summary>FUN_00472873: en una celda de bosque (conjuntos 0x4c97f0 = 0x56–0x5e, 0x4c9800 = 0x97–0x9e, 0x4c97e0 = 0xb0–0xb7) sortea con
		/// el rand() del CRT (FUN_00471bd9(200)) la especie del árbol: 0–9 nace uno, el resto nada; entra al final de la lista de plantas.</summary>
		public void SembrarArbol(int x, int y)
		{
			var tile = Mundo.Celda(x, y) & 0xff;
			int especie;
			if (tile is >= 0x56 and <= 0x5e)
			{
				var r = Crt.Siguiente(200);
				if (r > 9) return;
				especie = r == 0 ? 2 : r < 3 ? 1 : 0;
			}
			else if (tile is >= 0x97 and <= 0x9e)
			{
				var r = Crt.Siguiente(200);
				if (r > 9) return;
				especie = r < 2 ? 0 : r < 4 ? 2 : 1;
			}
			else if (tile is >= 0xb0 and <= 0xb7)
			{
				var r = Crt.Siguiente(200);
				if (r > 9) return;
				especie = r == 0 ? 0 : r < 3 ? 1 : 2;
			}
			else
				return;

			Plantas.Add(Nacer(x, y, especie));
		}

		/// <summary>FUN_0047299d: 150 vueltas de FUN_00472531 sobre la lista (la planta nueva no corre en la vuelta en que nace; la que muere sale) y
		/// luego D = 0xea6 y la espera de cada planta = rand() % D + D.</summary>
		public void CrecerBosque(int vueltas = 0x96)
		{
			for (var vuelta = 0; vuelta < vueltas; vuelta++)
				for (var i = 0; i < Plantas.Count;)
				{
					var p = Plantas[i];
					var nueva = Crecer(p);
					if ((p.B1f & 8) != 0)
					{
						Plantas.RemoveAt(i);   // FUN_0041c277
						continue;
					}

					if (nueva != null)
					{
						Plantas.Insert(i + 1, nueva);
						i += 2;
					}
					else
						i++;
				}

			DPlantas = EsperaPlantas;
			foreach (var p in Plantas)
				p.Espera = (short)(Crt.Siguiente(DPlantas) + DPlantas);
		}

		/// <summary>FUN_00472a3f: D = 10, un árbol por celda (fila a fila), el crecimiento, y la erosión de cada celda (FUN_0043d32f = FUN_00432823 en todas).</summary>
		public void PlantarBosque()
		{
			DPlantas = 10;
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
					SembrarArbol(x, y);
			CrecerBosque();
			terreno ??= new Logica.Terreno.TerrenoMutable(new MapaMundo(Mundo));
			for (var y = 0; y < Mundo.Alto; y++)
				for (var x = 0; x < Mundo.Ancho; x++)
					terreno.Marcar(x, y);
		}
	}
}
