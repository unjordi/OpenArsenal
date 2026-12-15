using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenArsenal.Logica.Economia
{
	public enum Recurso { Finanzas, Metal, Combustible }

	// Las TRES cajas de recursos de un campamento (finanzas, metal, combustible); valor inicial por defecto del exe 5000 c/u.
	// Tope (0x4c8784/8798/87ac): en cada recuento vuelve a TopeBase y cada edificio suma lo que almacena (FUN_0040a2ac, tabla de edificios:
	// casa 1000/1000/1000, fundición 0/20000/0…), hasta TopeMax. Recalcular el tope NO recorta la reserva: solo se recorta al SUMAR
	// (vslot 0x124 = FUN_00454987; tope 0 = aún sin recuento → TopeMax). Nunca bajan de 0.
	public sealed class CajaRecursos
	{
		public const int TopeBase = 5000, TopeMax = 999999;
		readonly int[] valor = new int[3], tope = new int[3];

		public CajaRecursos(int finanzas = 5000, int metal = 5000, int combustible = 5000)
		{
			valor[0] = finanzas; valor[1] = metal; valor[2] = combustible;
		}

		public int this[Recurso r]
		{
			get => valor[(int)r];
			set => valor[(int)r] = Math.Max(0, value);
		}

		public int Tope(Recurso r) => tope[(int)r];


		public void Sumar(Recurso r, int cantidad)
		{
			var i = (int)r;
			var v = Math.Max(0, valor[i] + cantidad);
			if (cantidad > 0)
				v = Math.Min(v, tope[i] == 0 ? TopeMax : tope[i]);
			valor[i] = v;
		}

		public static Recurso Parse(string nombre) => nombre switch
		{
			"Finanzas" => Recurso.Finanzas,
			"Metal" => Recurso.Metal,
			"Combustible" => Recurso.Combustible,
			_ => throw new ArgumentException($"Recurso desconocido: {nombre}")
		};
	}

	// Edificio productor: entrega cada Intervalo + 1 recuentos. CASAS (FUN_00461377): la entrega es civiles × PorCivil y los civiles crecen +1
	// por ciclo hasta CivilesMax (la entrega usa los civiles de ANTES de crecer).
	public sealed class Productor
	{
		public int Intervalo { get; }
		public int Cantidad { get; }
		public int CivilesMax { get; }
		public int PorCivil { get; }
		public bool EsCasa { get; }
		public int Civiles { get; set; }
		int espera;

		public Productor(int cantidad, int intervalo, int civilesIniciales = 0, int civilesMax = 20, int porCivil = 50, int? esperaInicial = null,
			bool? esCasa = null)
		{
			Cantidad = cantidad; Intervalo = intervalo; CivilesMax = civilesMax; PorCivil = porCivil;
			EsCasa = esCasa ?? civilesIniciales > 0; Civiles = civilesIniciales; espera = esperaInicial ?? intervalo;
		}

		/// <summary>Recuentos que faltan para la próxima entrega (var 0x14 de la casa).</summary>
		public int Espera => espera;

		/// <summary>Restaura espera y civiles (partida guardada).</summary>
		public void Restaurar(int esperaGuardada, int civiles)
		{
			espera = esperaGuardada;
			Civiles = civiles;
		}

		// contaminación tóxica de la casa (FUN_004611e1): mueren sus civiles (vslot 0x330(1) = FUN_00461202: el adaptador emite el evento 9
		// con los que había y el grito) y su temporizador de ciclo pasa a n. Devuelve los civiles que murieron.
		public int Contaminar(int n)
		{
			var muertos = Civiles;
			Civiles = 0;
			espera = n;
			return muertos;
		}

		// avanza un recuento (vslot 0x1a8, var 0x14 de la casa: FUN_00461377): en 0 entrega y vuelve a Intervalo; si no, −1 → un ciclo
		// cada Intervalo + 1 recuentos. La casa nace con 10 (~FUN_004611b3). Devuelve true al entregar (la casa revisa antes su conversión).
		public bool Tick()
		{
			if (espera != 0)
			{
				espera--;
				return false;
			}
			espera = Intervalo;
			return true;
		}

		// la entrega de este ciclo (y el crecimiento de civiles de la casa)
		public int Entregar()
		{
			if (!EsCasa)
				return Cantidad;
			var c = Civiles * PorCivil;
			if (Civiles < CivilesMax)
				Civiles++;
			return c;
		}
	}

}
