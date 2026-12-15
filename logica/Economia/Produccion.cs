using System;

namespace OpenArsenal.Logica.Economia
{
	public readonly struct CostoProduccion
	{
		public readonly int Pasos, Finanzas, Metal, Combustible;
		public CostoProduccion(int pasos, int finanzas, int metal, int combustible)
		{
			Pasos = pasos;
			Finanzas = finanzas;
			Metal = metal;
			Combustible = combustible;
		}
	}

	public static class Asequibilidad
	{
		// FUN_0040ae3a (fábrica, lo usa la IA al elegir y el reinicio de producción ~FUN_0041665e): tipo válido (≠ 255), permitido por
		// investigación (vslot 0x138) y el dueño tiene ESTRICTAMENTE MÁS de cada costo: metal (+10 de la tabla vs recurso 1), combustible
		// (+8 vs recurso 2) y finanzas (+6 vs recurso 0), vía vslot 0x118. Con el costo justo NO alcanza.
		public static bool Asequible(int tipo, bool permitido, CostoProduccion costo, int finanzas, int metal, int combustible) =>
			tipo != 255 && permitido && costo.Metal < metal && costo.Combustible < combustible && costo.Finanzas < finanzas;
	}


	// PRODUCCIÓN de la fábrica (docs/diseno-juego.md §Producción). UN tipo a la vez (+0x48, null = nada) y una CANTIDAD (+0x49, 1–9,
	// arranca en 1: constructor ~FUN_00409cc9).
	//  · paso (FUN_0040aead): T pasos, cada uno cobra 1/T de cada costo (el último, el remanente) y lo suma a lo PAGADO (vars 0xf–0x11);
	//    si falta un recurso el paso espera. Si el tipo cambió o se quitó, el siguiente tick REEMBOLSA lo pagado (vslot 0x124).
	//  · al terminar (vslot 0x2e4 = 0x40b0e8): entrega la unidad; cantidad > 1 → cantidad−1 y sigue; si no → para. La cantidad no baja de 1.
	//  · menú (FUN_004579cd): el mismo tipo lo detiene, otro lo reemplaza; teclado 1–9 = cantidad. IA (FUN_00425c57): parar SIN reembolso.
	// ARRANCAR UN ENCARGO de un edificio (FUN_0040b42b, vslot 0x304; FUN_0040c781 es un thunk a ella). Apaga +0x33 & 0x40.
	// · Producir (sin +0x33 & 4): con encargo (+0x48 ≠ 0xff): variable 0xc = tipo, vslot 0x230(pasos de producción del tipo, tabla de
	//   unidades +4), variables 0x10/0xf/0x11 = 0, apila ShutDoor 0x25, Delivery 0x23, OpenDoor 0x24, Produce 0x21 (corre primero) y
	//   +0x33 |= 0x10. Sin encargo no hace nada.
	// · Reparar (+0x33 & 4): variable 0xc = el encargo, +0x48 = 0xff y apila 0x25, 0x23, 0x24, Repair 0x42, 0x25, IniRepai 0x40, 0x24.
	// En los dos casos arranca (vslot 0x198).
	public static class Encargo
	{
		public static readonly int[] TrabajosProducir = { 0x25, 0x23, 0x24, 0x21 };
		public static readonly int[] TrabajosReparar = { 0x25, 0x23, 0x24, 0x42, 0x25, 0x40, 0x24 };

		// INICIO DE LA REPARACIÓN en el EDIFICIO (trabajo 0x40 IniRepai, FUN_0040b3c2 = vslot 0x300): quita +0x30 & 0xc000000. Si la unidad
		// ya entró (+0x30 & 0x2000000 previo) saca el trabajo (Entro). Si no y nadie viene (contador del estado, nibble 0xf, en 0): con
		// +0x30 & 0x4000000 previo marca +0x33 |= 8 (Marca); sin él aborta: encargo (+0x48) = variable 0xc, vacía los trabajos (0x1ac) y
		// apila ShutDoor 0x25 (Abortar). Con alguien en camino, espera.
		public enum IniRepaiEdificio { Espera, Entro, Marca, Abortar }
		public static IniRepaiEdificio IniRepai(ref int banderas30, bool alguienViene, ref int banderas33, ref int encargo, int variable0c)
		{
			var antes = banderas30;
			banderas30 &= unchecked((int)0xf3ffffff);
			if ((antes & 0x2000000) != 0)
				return IniRepaiEdificio.Entro;
			if (alguienViene)
				return IniRepaiEdificio.Espera;
			if ((antes & 0x4000000) != 0)
			{
				banderas33 |= 8;
				return IniRepaiEdificio.Marca;
			}

			encargo = (byte)variable0c;
			return IniRepaiEdificio.Abortar;
		}


		// ENTREGA EN LA ROTONDA (FUN_0041688d, vslot 0x2e4 de la Rotonde): rumbo = el de la defensa que ocupa su celda (una unidad, vslot
		// 0x24), que se desaloja (su vslot 0x248 y el 0x330 del edificio); si no hay, el guardado en su efecto 0x7f (+0x22, que se quita;
		// sin él, 0). La unidad del encargo nace en el punto de la rotonda para ese rumbo (vslot 0xc0) con ese rumbo; si nace: aviso
		// "disponible" de su tipo, encargo = 0xff y limpia variables (0x1f0). Devuelve el rumbo o null si no nació.
		public static int? EntregaRotonda(bool ocupanteEsUnidad, int rumboOcupante, Action desalojar, int? rumboEfecto, Action quitarEfecto,
			Func<int, bool> crear, ref int encargo)
		{
			var rumbo = 0;
			if (ocupanteEsUnidad)
			{
				rumbo = (byte)rumboOcupante;
				desalojar();
			}
			else if (rumboEfecto is int r)
			{
				rumbo = (byte)r;
				quitarEfecto();
			}

			if (!crear(rumbo))
				return null;
			encargo = 0xff;
			return rumbo;
		}

		public static int[] Arrancar(ref int banderas33, ref int encargo, out bool limpiarCostos)
		{
			banderas33 &= 0xbf;
			limpiarCostos = false;
			if ((banderas33 & 4) != 0)
			{
				encargo = 0xff;
				return TrabajosReparar;
			}
			if ((byte)encargo == 0xff)
				return null;
			limpiarCostos = true;
			banderas33 |= 0x10;
			return TrabajosProducir;
		}


	}

}
