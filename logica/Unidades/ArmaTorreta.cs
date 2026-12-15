using System;
using System.Collections.Generic;

namespace OpenArsenal.Logica.Unidades
{
	// ARMA CON TORRETA de las unidades (vslots 0x318 y 0x324 de la clase base, los usan casi todas):
	// · Paso (Tick, vslot 0x318): descuenta la recarga; con espera de giro > 0 solo la descuenta. Con blanco en el enlace del arma:
	//   a tiro (vslot 0x168) → si el rumbo hacia él (FUN_0041a9f8) es válido, gira la torreta un paso (Rumbo.Paso); ya alineada →
	//   dispara (vslot 0x33c, con la recarga); girando → espera 2. Fuera de tiro suelta el enlace y, como sin blanco, gira la torreta un
	//   paso hacia el rumbo del casco (+0x4d) con espera 2 si se movió.
	//   El camión antiaéreo tiene el MISMO paso en su vslot 0x31c (FUN_004710ff) con su torreta (+0x70), su espera (+0x71) y disparo
	//   por vslot 0x330: Tick con esos campos.
	// · BuscarEnFrente (FUN_0041a462, vslot 0x324): entre los candidatos terrestres (vslot 0x28) a < alcance · 24 + 1 px y justo en el
	//   rumbo del casco: un armado (vslot 0x8c) acorta el tope a su distancia; uno desarmado no reemplaza a uno armado. Liga el último
	//   elegido en el enlace pedido.
	public static class ArmaTorreta
	{
		// TICK DE LAS DEFENSAS (FUN_00416ac0, vslot 0x380 de Battery/Defense/Flak/Katucha…): tira (vslot 0x31c), busca blanco (vslot 0x328)
		// y pone el bit 0x100 de su celda en la rejilla (FUN_00430e46).
		public const int MarcaDefensa = 0x100;  // bit de la rejilla DAT_004ca1c0
		public static void TickDefensa(Action tirar, Action buscar, Action<int> marcarCelda)
		{
			tirar();
			buscar();
			marcarCelda(MarcaDefensa);
		}


		// ARMA DEL TANQUE (FUN_004711a8, vslot 0xb0 de Tank/TankLt/TankMed): mejorado (+0x30 & 0x8000) → 9; si no, la de su tipo (tabla de
		// unidades +0x28). DISPARO (FUN_00471088, vslot 0x330 de Tank/TankBig/SuperTank): con blanco en el enlace 0 dispara (vslot 0x33c) esa
		// arma desde su posición hacia la del blanco con el rumbo de su torreta (+0x70) y la boca de su tipo (tabla de unidades +0x2a, 3 bytes).
		public const int ArmaTanqueMejorado = 9;
		public static int ArmaTanque(int banderas30, int armaTabla) => (banderas30 & 0x8000) != 0 ? ArmaTanqueMejorado : (byte)armaTabla;

		// BÚSQUEDA DE LA ARTILLERÍA (FUN_00470f82, vslot 0x328 de Artillery/ArtilleryHv): fuera del editor, cada 51 ticks (cuenta +0x4f: en
		// 0 vuelve a 50 y busca; si no, baja 1): junta candidatos (vslot 0x14c) y, si hay, los filtra (vslot 0x154) y elige en frente
		// (0x324 = FUN_0041a462 = BuscarEnFrente); el blanco elegido queda en el ENLACE 0xf.
		public const int CadaBusquedaArtilleria = 0x32, EnlaceArtilleria = 0xf;
		public static bool BusquedaArtilleria(bool editor, ref int cuenta)
		{
			if (editor)
				return false;
			if ((byte)cuenta != 0)
			{
				cuenta = (byte)(cuenta - 1);
				return false;
			}

			cuenta = CadaBusquedaArtilleria;
			return true;
		}


		public const int EsperaGiro = 2;

		public enum Paso { Esperando, Disparar, Girando, Soltar, Nada }

		// FUN_0041a374 (vslot 0x318)
		public static Paso Tick(ref int recarga, ref int espera, bool hayBlanco, bool aTiro, int rumboAlBlanco, ref int torreta,
			int rumboCasco)
		{
			if ((short)recarga != 0)
				recarga = (short)(recarga - 1);
			if ((byte)espera != 0)
			{
				espera = (byte)(espera - 1);
				return Paso.Esperando;
			}
			var res = Paso.Nada;
			if (hayBlanco)
			{
				if (aTiro)
				{
					if (rumboAlBlanco > 0xf)
						return Paso.Nada;
					if (!Rumbo.Paso(ref torreta, rumboAlBlanco))
						return Paso.Disparar;
					espera = EsperaGiro;
					return Paso.Girando;
				}
				res = Paso.Soltar;
			}
			if (Rumbo.Paso(ref torreta, rumboCasco))
				espera = EsperaGiro;
			return res;
		}

		// ARMA FIJA (FUN_0041a566, vslot 0x31c; bombarderos y unidades sin torreta): descuenta la recarga; con blanco en el enlace 0:
		// fuera de tiro (0x168) lo suelta; con rumbo válido hacia él: si el casco (+0x4d) ya lo mira dispara (vslot 0x330); si no y no
		// se mueve (+0x32 & 0x13), gira el casco un paso cada giro + 1 ticks (espera +0x4e, giro de la tabla de unidades +0x12).
		public enum PasoFija { Nada, Soltar, Disparar, Gira, Espera }

		public static PasoFija ArmaFija(ref int recarga, bool hayBlanco, bool aTiro, int rumboAlBlanco, ref int casco, int banderas32,
			ref int espera, int giroTabla)
		{
			if ((short)recarga != 0)
				recarga = (short)(recarga - 1);
			if (!hayBlanco)
				return PasoFija.Nada;
			if (!aTiro)
				return PasoFija.Soltar;
			if (rumboAlBlanco == Rumbo.Ninguno)
				return PasoFija.Nada;
			if (rumboAlBlanco == (byte)casco)
				return PasoFija.Disparar;
			if ((banderas32 & 0x13) != 0)
				return PasoFija.Nada;
			if ((byte)espera == 0)
			{
				Rumbo.Paso(ref casco, rumboAlBlanco);
				espera = (byte)giroTabla;
				return PasoFija.Gira;
			}
			espera = (byte)(espera - 1);
			return PasoFija.Espera;
		}

		public static T BuscarEnFrente<T>(IEnumerable<T> candidatos, int alcanceCeldas, int rumboCasco, Func<T, int> distancia,
			Func<T, bool> terrestre, Func<T, int> rumboHacia, Func<T, bool> armado) where T : class
		{
			T elegido = null;
			var tope = (short)((byte)alcanceCeldas * 0x18 + 1);
			foreach (var c in candidatos)
			{
				var d = (short)distancia(c);
				if (!terrestre(c) || d >= tope || rumboHacia(c) != rumboCasco)
					continue;
				if (!armado(c) && elegido != null && armado(elegido))
					continue;
				elegido = c;
				if (armado(c))
					tope = d;
			}
			return elegido;
		}
	}
}
