using System.Collections.Generic;

namespace OpenArsenal.Logica.Economia
{
	// LIBRO de ingresos y gastos de un campamento, por recurso (ingreso 0x4c878c/87a0/87b4, gasto 0x4c8790/87a4/87b8, stride 0x68):
	//  · ingreso: toda suma por vslot 0x124 (FUN_00454987): casa, camiones, reembolsos.
	//  · gasto: toda VERIFICACIÓN por vslot 0x120 (FUN_00454909), alcance o no; si no alcanza, 0x11c (FUN_00454890) avisa
	//    "Insufficient finances/metals/fuel" (0xfe/0xfb/0xfc, vida 0x28, retardo 0). El cobro (0x128, FUN_00454964) no se anota.
	//  · cierre (FUN_0040eb82, cada 21 recuentos: DAT_004c83b0, 0x14 al iniciar): tendencia = (ingreso − gasto)/100 (la que dibuja el
	//    panel de recurso, ±17 px), ambos a 0; si tendencia < −(reserva/1000) avisa: finanzas 0x363 "Build more Housing" (retardo 0),
	//    combustible 0x364 "Build more Refineries" (5), metal 0x365 "Build more Furnaces" (10), todos con vida 100.
	public sealed class LibroRecursos
	{
		readonly int[] ingreso = new int[3], gasto = new int[3], tendencia = new int[3];



		public int Tendencia(Recurso r) => tendencia[(int)r];
		public int Ingreso(Recurso r) => ingreso[(int)r];
		public int Gasto(Recurso r) => gasto[(int)r];

		public void Ingresar(Recurso r, int cantidad) => ingreso[(int)r] += cantidad & 0xffff;

		/// <summary>Restaura el estado (partida guardada): ingreso, gasto y tendencia por recurso (finanzas, metal, combustible).</summary>
		public void Restaurar(int[] ing, int[] gas, int[] ten)
		{
			ing.CopyTo(ingreso, 0);
			gas.CopyTo(gasto, 0);
			ten.CopyTo(tendencia, 0);
		}

		// vslot 0x120: anota el gasto y dice si alcanza
		public bool Verificar(Recurso r, int cantidad, int reserva)
		{
			var n = cantidad & 0xffff;
			gasto[(int)r] += n;
			return reserva >= n;
		}

		// cierre del periodo: avisos (id de messages.eng, retardo) en el orden del exe
		public List<(int Id, int Retardo)> Cerrar(CajaRecursos caja)
		{
			var avisos = new List<(int, int)>();
			foreach (var (r, id, retardo) in new[] { (Recurso.Finanzas, 0x363, 0), (Recurso.Combustible, 0x364, 5), (Recurso.Metal, 0x365, 10) })
			{
				var i = (int)r;
				tendencia[i] = (ingreso[i] - gasto[i]) / 100;
				ingreso[i] = gasto[i] = 0;
				if (tendencia[i] < -(caja[r] / 1000))
					avisos.Add((id, retardo));
			}

			return avisos;
		}
	}
}
