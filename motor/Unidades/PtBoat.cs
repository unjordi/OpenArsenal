namespace OpenArsenal.Motor.Unidades
{
	// PT BOAT (27): su asalto en grupo (trabajo 0x37) y su Attack (trabajo 8), que embiste.
	public sealed partial class Unidad
	{
		/// <summary>Su muerte 0x244(1) (la partida: Partida.Morir = FUN_0042c17d).</summary>
		public System.Action<Unidad> MorirPorSi = _ => { };

		// 0x418 = FUN_00467847 (trabajo 0x37): +0x33 |= 2; necesita reparación (0x344) → vuelve a la base (0x490). Sin grupo (0x12) o con el
		// grupo sin asalto (+0x33 &amp; 0x10) aborta (0x1ac). Si no, busca (0x484) con radio 15: con blanco, 0x2f4 (FUN_00419cf0: enlace 3 y
		// Attack 8); si no y no avanza a la variable 2 (0x458), gira hacia el rumbo de la variable 0x1c (0x388).
		void AsaltoPtBoat()
		{
			Movil.Banderas |= Movil.Estado.Ocioso;
			if (NecesitaReparar())
			{
				VolverABase();
				return;
			}

			if (Trabajos.Enlace<object>(0x12) is not Edificio g || (g.Banderas33 & 0x10) == 0)
			{
				Abortar();
				return;
			}

			if (Buscar(15) is { } b)
			{
				Trabajos.Enlazar(3, b);
				Trabajos.Empujar(8);
				return;
			}

			if (!AvanzarAlDestino() && Trabajos.TryLeer(0x1c, out var rumbo))
				GiroEnSitio(rumbo);
		}

		// 0x40c = FUN_00467780 (trabajo 8): con un blanco común (0x28) en el enlace 3, a tiro (0x168) la voz 10 (0x27c) y MUERE (0x244(1)):
		// embiste; si no, si la meta (+0x5e) quedó a más de 2 de él, para y meta = su celda, y avanza (0x3dc). Sin blanco o sin avanzar: borra
		// la variable 0x18, suelta el 3, para y saca el trabajo.
		void AtaquePtBoat()
		{
			if (Trabajos.Enlace<object>(3) is { } b && TerrestreDe(b))
			{
				if (ATiro(this, b))
				{
					Voz(10, Datos.Voces.Danio[Tipo]);   // 0x270 / 0x27c
					MorirPorSi(this);
					return;
				}

				var celda = CeldaDe(b);
				if (DistanciaCeldas(Movil.Destino, celda) > 2)
				{
					Movil.Detener();
					Movil.Destino = celda;
				}

				if (Movil.Seguir() != Movil.Seguimiento.Fallo)
					return;
			}

			Trabajos.Borrar(0x18);
			Trabajos.Desenlazar(3);
			Movil.Detener();
			Trabajos.Sacar();
		}
	}
}
