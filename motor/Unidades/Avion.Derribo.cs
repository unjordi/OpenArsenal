using System.Linq;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Derribo: muerte del avión en vuelo y su caída.
	public sealed partial class Avion
	{
		/// <summary>0x244 = FUN_00407b4d: no muere en el acto. +0x32 &amp;= 0xdfbf; si se detiene (0x1ac): todos sueltan sus enlaces a él salvo
		/// los de rol 7 y 0x12 (FUN_00455f2c) y pasa al modo 3, CAYENDO (0x3e8); luego la voz 10 de derribado (0x278 = FUN_00404e13: la fila del conjunto de voces del tipo en la tabla 0x4b7688; 0x27c).</summary>
		public void Morir()
		{
			Banderas &= ~0x20400000u;
			if (!Detener())
				return;
			p.SoltarAvion(this);
			CambiarModo(3);
			Voz(10, Datos.Voces.Derribado[Tipo]);   // 0x278 / 0x27c
		}

		/// <summary>vslot 0x27c(umbral, conjunto) del avión (Partida.Decir).</summary>
		void Voz(int umbral, string[] conjunto) => p.Decir(Dueno, Celda, umbral, conjunto);

		// 0x39c = FUN_00407ad1: +0x32 &amp;= 0x9fbf; FUN_00418b98(1): se detiene (0x1ac) y va a la cola de bajas (0x248 = FUN_00455ff5: +0x30
		// |= 4) y el aviso de su muerte; la puntuación (FUN_00462d1d) y 0x22c (~FUN_00455c8d, partes) no se modelan; Partida.EstrellarAvion: el proyectil del
		// choque, 0x264 y el cráter
		void Estrellarse()
		{
			Banderas &= ~0x60400000u;
			Detener();
			Banderas |= 4;
			p.EstrellarAvion(this);
		}

		// 0x3d4 = FUN_00405afa: velocidad de la tabla, +0x30 &amp; 0xfe5dffff | 0x10000 (recto)
		void Enderezar()
		{
			Velocidad = (byte)VelocidadTabla;
			Banderas = Banderas & 0xfe5dffff | 0x10000;
		}
	}
}
