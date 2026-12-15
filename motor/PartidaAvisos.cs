using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// LOS AVISOS DE LA PARTIDA: cola, texto, cercanía y su paso por tick.
	public sealed partial class Partida
	{
		public int Local => Humano < 0 ? 0 : Humano;   // DAT_004c835c

		// 0x11c(2, costo) = FUN_00454890: ¿falta? (avisa)
		bool FaltaCombustible(int dueno, int costo)
		{
			if ((uint)Combustible[dueno & 7] >= (uint)costo)
				return false;
			Falta(dueno, Logica.Economia.Recurso.Combustible);
			return true;
		}

		/// <summary>FUN_00442f90: solo si FUN_0047affc(lugar) ≤ 10 (cercanía de la celda a la vista de la cámara del local: <see cref="CercaniaVista"/>).
		/// Sin vista el Motor avisa siempre (como el exe con DAT_004d6700 &lt; 2: FUN_0047affc = 0).</summary>
		public void AvisarCerca(int id, int dueno, int vida, int lugar)
		{
			if (((CercaniaAvisos ?? CercaniaVista)?.Invoke(lugar) ?? 0) <= 10)
				Avisar(id, dueno, vida, lugar, 0);
		}

		/// <summary>FUN_00442d1c (por FUN_00442f50 / FUN_00442f75): se anota en <see cref="AvisosDelTick"/>; si es del jugador local (y fuera del
		/// editor) y ya hay uno con ese id, con retardo &lt; 0 le reinicia el retardo; si no, entra al final con retardo máx(0, retardo).</summary>
		public void Avisar(int id, int dueno, int vida, int lugar, int retardo)
		{
			AvisosDelTick.Add((id, dueno, vida, lugar, retardo));
			if (dueno != Local || ModoEditor)
				return;
			var i = ColaAvisos.FindIndex(a => a.Id == id);
			if (i >= 0)
			{
				cursorAvisos = i;
				if (retardo < 0)
					ColaAvisos[i].Retardo = 0;
				return;
			}

			ColaAvisos.Add(new Aviso { Id = id, Vida = vida, Retardo = System.Math.Max(0, retardo), Lugar = lugar });
			cursorAvisos = ColaAvisos.Count - 1;
		}

		/// <summary>El cursor de la lista DAT_004ca3c8 (−1 = el centinela del fin): lo dejan la búsqueda de Avisar y el ciclo, y el mensaje de
		/// texto entra tras él (FUN_004438e5).</summary>
		int cursorAvisos = -1;

		/// <summary>FUN_00442f0c: fuera del editor, un mensaje de texto (a lo más 49 caracteres) con su color entra al final de la cola sin id,
		/// vida ni retardo y sin lugar (DAT_004c2800 = 0xffff): se dice en el siguiente ciclo y se quita.</summary>
		public void AvisarTexto(string texto, uint color)
		{
			if (ModoEditor)
				return;
			if (texto != null && texto.Length > 49) texto = texto[..49];
			cursorAvisos = (cursorAvisos < 0 ? ColaAvisos.Count - 1 : cursorAvisos) + 1;
			ColaAvisos.Insert(cursorAvisos, new Aviso { Lugar = 0xffff, Texto = texto ?? "", Color = color });
		}

		/// <summary>FUN_00443611 (de la interfaz): suena la siguiente voz de la cola si no hay una sonando; verdadero si queda una sonando. Sin
		/// sonido (las pruebas), nulo = falso.</summary>
		public System.Func<bool> VozOcupada;

		/// <summary>~FUN_0044364d (de la interfaz): decir el aviso: su texto (el del id en messages.eng, o el propio) al registro de mensajes y sus
		/// voces ($n) a la cola de voces.</summary>
		public System.Action<Aviso> DecirAviso;

		// FUN_004436e4 (al final del tick): cada 26 ticks (DAT_004ca47c = 0x19), con la voz (FUN_00443611) mirada al empezar, cada aviso: con retardo,
		// lo baja; si no se ha dicho y hay voz sonando, espera; si no, lo dice (~FUN_0044364d) y vuelve a mirar la voz; luego baja su vida hasta quitarlo.
		public void TickAvisos()
		{
			var ocupada = VozOcupada?.Invoke() ?? false;
			if (ContadorAvisos != 0)
			{
				ContadorAvisos--;
				return;
			}

			ContadorAvisos = 0x19;
			cursorAvisos = -1;   // el recorrido acaba en el centinela del fin
			foreach (var a in ColaAvisos.ToArray())
			{
				if (a.Retardo != 0)
				{
					a.Retardo--;
					continue;
				}

				if (!a.Mostrado)
				{
					if (ocupada)
						continue;
					DecirAviso?.Invoke(a);
					ocupada = VozOcupada?.Invoke() ?? false;
				}

				a.Mostrado = true;
				if (a.Vida == 0)
					ColaAvisos.Remove(a);
				else
					a.Vida--;
			}
		}

		/// <summary>Variables de los objetos del archivo que no corren en el Motor (Quieto) que el Motor escribe (la plaza de los aviones posados,
		/// var 2): id → (clave → valor).</summary>
		public readonly Dictionary<uint, Dictionary<int, int>> VariablesQuietos = new();
	}
}
