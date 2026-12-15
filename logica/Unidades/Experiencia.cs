using System;

namespace OpenArsenal.Logica.Unidades
{
	// EXPERIENCIA + BLINDAJE de una unidad (docs/diseno-juego.md §Experiencia). Del exe:
	//  · daño efectivo (vslot 0x350 = FUN_004196ee) = (100 − blindaje) × daño / ((nivel_def + 5) × 20).
	//  · bono OFENSIVO del atacante (vslot 0x34c, BonoOfensivo): daño × nivel_of / 5, que se SUMA al daño del arma (~FUN_0044520a) y
	//    la ficha muestra como "+%i" (~FUN_00419c33).
	//  · al recibir un golpe (FUN_00419724): si sobrevive, xp_def += daño_ef (vslot 0x378); si el atacante es enemigo,
	//    xp_of del atacante += fuerza_víctima × daño_ef / 100 (vslot 0x374, SumarOf), también al morir.
	//  · subida: tope 9999; si nivel < 5 y xp > umbral << nivel → nivel + 1. Umbral def = base (+17 de la tabla); umbral of = fuerza.
	//  · fuerza (vslot 0x110, Fuerza) = b + b·(nivel_def + nivel_of)/10, con b = base, +b/4 si la unidad está MEJORADA (+0x31 & 0x80).
	//  · UI: "XP %i of %i" = xp_def de (base << nivel_def); "Armor: %i" + "+%i" = 100 − blindaje − daño_ef(100).
	public sealed class Experiencia
	{
		public const int NivelMax = 5, Tope = 9999;

		public int Base { get; }
		public int Blindaje { get; }
		public bool Mejorada { get; set; }
		public int XpDef { get; private set; }
		public int NivelDef { get; private set; }
		public int XpOf { get; private set; }
		public int NivelOf { get; private set; }

		public Experiencia(int baseXp, int blindaje)
		{
			Base = baseXp;
			Blindaje = blindaje;
		}

		int BaseEfectiva => Mejorada ? Base + (Base >> 2) : Base;
		// FUN_004196dc (vslot 0x34c)
		public int BonoOfensivo(int danio) => NivelOf * danio / 5;

		// FUN_00419907 (vslot 0x110)
		public int Fuerza => (NivelDef + NivelOf) * BaseEfectiva / 10 + BaseEfectiva;
		public int UmbralDef => Base << NivelDef;
		public int UmbralOf => Fuerza << NivelOf;

		public int DanioEfectivo(int danio) => (100 - Blindaje) * danio / ((NivelDef + 5) * 20);
		public int BonoBlindaje => 100 - Blindaje - DanioEfectivo(100);

		// FUN_0041994e (vslot 0x378 de las 54 clases): +0x56 += puntos, tope 9999; nivel +0x51 < 5 y (base << nivel) < xp → nivel + 1
		public void SumarDef(int puntos)
		{
			XpDef = Math.Min(Tope, XpDef + puntos);
			if (NivelDef < NivelMax && XpDef > UmbralDef)
				NivelDef++;
		}

		// FUN_004199a0 (vslot 0x374)
		public void SumarOf(int puntos)
		{
			XpOf = Math.Min(Tope, XpOf + puntos);
			if (NivelOf < NivelMax && XpOf > UmbralOf)
				NivelOf++;
		}

		// FUN_00419ada: una unidad que llega con nivel (campaña, rango) arranca con el XP mínimo de ese nivel
		public void FijarNiveles(int def, int of)
		{
			NivelDef = Math.Clamp(def, 0, NivelMax);
			NivelOf = Math.Clamp(of, 0, NivelMax);
			if (NivelOf > 0)
				XpOf = Fuerza << (NivelOf - 1);
			if (NivelDef > 0)
				XpDef = Base << (NivelDef - 1);
		}

		// estado guardado del escenario (FUN_00458fd3 +0x1e/+0x24, FUN_0041b1be +0x51/+0x56)
		public void Restaurar(int nivelDef, int xpDef, int nivelOf, int xpOf)
		{
			NivelDef = Math.Clamp(nivelDef, 0, NivelMax);
			NivelOf = Math.Clamp(nivelOf, 0, NivelMax);
			XpDef = Math.Clamp(xpDef, 0, Tope);
			XpOf = Math.Clamp(xpOf, 0, Tope);
		}


		// FUN_00419b1f: especialidad de cada COMANDANTE (tabla 0x4c35f0, 4 bytes por comandante 0–57: retrato 8 + n, dominio, nivel_of,
		// nivel_def); el exe la indexa directo con el registro +4 del dueño.
		static readonly int[,] Especialidad =
		{
			{ 4, 1, 1 }, { 4, 0, 2 }, { 4, 2, 0 }, { 1, 0, 2 }, { 1, 2, 0 }, { 1, 1, 1 }, { 2, 1, 1 }, { 2, 2, 0 }, { 3, 2, 0 },
			{ 4, 1, 1 }, { 4, 0, 2 }, { 1, 1, 1 }, { 2, 1, 1 }, { 1, 0, 2 }, { 3, 0, 2 }, { 2, 0, 2 }, { 3, 1, 1 }, { 4, 2, 0 },
			{ 2, 1, 1 }, { 1, 1, 1 }, { 1, 2, 0 }, { 3, 2, 0 }, { 1, 1, 1 }, { 3, 1, 1 }, { 2, 1, 1 }, { 2, 2, 0 }, { 2, 1, 1 },
			{ 3, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 },
			{ 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 }, { 4, 1, 1 }, { 1, 0, 2 }, { 2, 0, 2 }, { 1, 2, 0 },
			{ 2, 2, 0 }, { 3, 2, 0 }, { 4, 2, 0 }, { 1, 1, 1 }, { 3, 2, 0 }, { 1, 1, 1 }, { 4, 0, 2 }, { 4, 1, 1 }, { 1, 1, 1 },
			{ 3, 0, 2 }, { 2, 1, 1 }, { 2, 1, 1 }, { 3, 0, 2 }
		};

		// AYUDA DEL RETRATO del comandante en el menú (FUN_0045f374, vslot 0xf8 de FaceObj): "%s\rweapon %+i\rarmor %+i" con el texto del
		// dominio y los niveles ofensivo y defensivo de la fila del retrato (su +0x40, 0..27).
		public static string TextoComandante(string dominio, int fila)
		{
			static string ConSigno(int v) => v >= 0 ? "+" + v : v.ToString();
			return $"{dominio}\rweapon {ConSigno(Especialidad[fila, 1])}\rarmor {ConSigno(Especialidad[fila, 2])}";
		}

		/// <summary>Fila de la tabla 0x4c35f0 (dominio, nivel ofensivo y defensivo).</summary>
		public static (int Dominio, int Of, int Def) Comandante(int fila) => (Especialidad[fila, 0], Especialidad[fila, 1], Especialidad[fila, 2]);

		// niveles iniciales por el comandante: solo si su dominio coincide; el ofensivo solo lo reciben las unidades armadas (vslot 0x8c)
		public void AplicarComandante(int comandante, int dominio, bool armada)
		{
			var c = comandante;
			if (c < 0 || c >= Especialidad.GetLength(0) || Especialidad[c, 0] != dominio)
				return;
			FijarNiveles(Especialidad[c, 2], armada ? Especialidad[c, 1] : NivelOf);
		}
	}
}
