using System.Collections.Generic;

namespace OpenArsenal.Motor.Unidades
{
	/// <summary>Lo que el movimiento consulta de quien está en una celda: vslot 0x24 (¿unidad?), dueño +0x1c, banderas +0x30 y el empuje
	/// (vslot 0x18c).</summary>
	public interface IOcupante
	{
		bool EsUnidad { get; }
		int Dueno { get; }
		int BanderasObjeto { get; }
		void Empujar(int dir);
	}

	// REJILLA DE OCUPACIÓN (DAT_004d3578; FUN_00455e57 consultar, FUN_00455e85 poner): un valor por celda — un objeto, o −1 = reservada
	// por quien va entrando; poner un objeto pisa lo que hubiera.
	public sealed class Ocupacion
	{
		static readonly object Reserva = new();
		// FUN_004592e6: la rejilla nace a cero (vacía)
		readonly Dictionary<int, object> celdas = new();

		/// <summary>Tamaño del mundo (DAT_004ca1b8 × DAT_004c9834); 0 = sin envoltura.</summary>
		public int Ancho, Alto;

		// FUN_00431164 antes de cada lectura y escritura de la rejilla: UNA envoltura por eje (&lt; 0 suma el tamaño, ≥ tamaño lo resta). Una celda
		// 129 de un mundo de 128 es la 1: el ejército de un HQ ausente (255, 255) ocupa celdas envueltas.
		int K(int celda)
		{
			if (Ancho == 0)
				return celda;
			int x = celda & 0xff, y = celda >> 8 & 0xff;
			x = x >= Ancho ? x - Ancho : x;
			y = y >= Alto ? y - Alto : y;
			return x | y << 8;
		}

		public void Poner(int celda, object quien) => celdas[K(celda)] = quien;

		/// <summary>Quita a <paramref name="quien"/> si es él quien está en la celda.</summary>
		public void Quitar(int celda, object quien)
		{
			celda = K(celda);
			if (celdas.TryGetValue(celda, out var o) && o == quien)
				celdas.Remove(celda);
		}

		public void Reservar(int celda) => celdas[K(celda)] = Reserva;

		/// <summary>FUN_00455e85(…, 0) sobre una celda reservada (−1): la deja libre.</summary>
		public void QuitarReserva(int celda)
		{
			celda = K(celda);
			if (celdas.TryGetValue(celda, out var o) && o == Reserva)
				celdas.Remove(celda);
		}

		public void Limpiar() => celdas.Clear();

		/// <summary>FUN_00455e85(…, 0): la celda queda vacía, haya lo que haya.</summary>
		public void Vaciar(int celda) => celdas.Remove(K(celda));

		/// <summary>Celdas no vacías: (celda, objeto) con objeto null = reserva.</summary>
		public IEnumerable<(int Celda, object Objeto)> Todas()
		{
			foreach (var (c, o) in celdas)
				yield return (c, o == Reserva ? null : o);
		}

		// ocupada por otro (objeto ajeno o reserva)
		public bool Ocupada(int celda, object yo) => celdas.TryGetValue(K(celda), out var o) && o != yo;

		/// <summary>El objeto de la celda; null si está vacía o reservada.</summary>
		public object En(int celda) => celdas.TryGetValue(K(celda), out var o) && o != Reserva ? o : null;

		/// <summary>Reservada (FUN_00455e57 == −1).</summary>
		public bool EsReserva(int celda) => celdas.TryGetValue(K(celda), out var o) && o == Reserva;

		/// <summary>Sin objeto ni reserva (FUN_00455e57 == 0).</summary>
		public bool Libre(int celda) => !celdas.ContainsKey(K(celda));
	}

	/// <summary>Objeto que ocupa celdas sin moverse por sí mismo en la partida: edificio (no es unidad), defensa o avión en vuelo (unidad
	/// sin empuje, vslot 0x18c vacía) o vehículo que aún no corre en el Motor (empuje FUN_0042c79c).</summary>
	public sealed class Quieto : IOcupante
	{
		public uint Id { get; set; }
		public bool EsUnidad { get; init; }
		public bool Empujable { get; init; }
		public int Dueno { get; set; }                    // +0x1c (la casa convertida lo cambia)
		public int BanderasObjeto { get; set; }
		public int Campo68;
		public int Tipo { get; init; }                    // de unidad o de edificio (según EsUnidad)
		/// <summary>vslot 0x8: el nombre de su clase en el exe (Datos.Clases).</summary>
		public string Clase => EsUnidad ? Datos.Clases.Unidad[Tipo] : Datos.Clases.Edificio[Tipo];
		public int Px { get; set; }                       // +0x10
		public int Py { get; set; }                       // +0x12
		public int Celda { get; set; }                    // +0x34 (unidades del archivo)
		public int Siguiente { get; set; }                // +0x5c (unidades del archivo con vehículo; si no, la celda)
		/// <summary>+0x5c tal como lo trae el archivo: el vehículo si lo tiene y, si no, 0 (la unidad no se mueve). Es el centro de la reubicación (FUN_0042c44d).</summary>
		public int Base5c { get; set; }
		public int Rumbo { get; init; }                   // +0x4d
		public int Velocidad { get; set; }                // +0x6f (aviones en vuelo)
		public int Combustible { get; set; }              // +0x52 (unidades del archivo)

		public void Empujar(int dir)
		{
			if (!Empujable || (BanderasObjeto & 0x1110000) != 0)
				return;
			BanderasObjeto |= 0x1000000;
			Campo68 = dir;
		}
	}
}
