using Xunit;

namespace OpenArsenal.Motor.Tests
{
	// Banco unidad/hvartillery (tipo 7).
	public class HvArtilleryTests
	{
		/// <summary>Nace con la torreta y el vacío que el constructor del exe le deja.</summary>
		[Fact]
		public void NaceConLaTorretaDelConstructor() => NaceDelConstructor.Torreta(7);

		/// <summary>Creada en la partida nace con la vida, el combustible y el sprite de la tabla de unidades del exe.</summary>
		[ConRecursosFact]
		public void NaceConLaVidaElCombustibleYElSpriteDeSuTabla() => NaceDelConstructor.Tabla(7);

		/// <summary>Pasa por los tiles que su conjunto del exe admite y por ningún otro.</summary>
		[ConRecursosFact]
		public void PasaDondeElExe() => NaceDelConstructor.Pasabilidad(7);

		/// <summary>En un duelo contra un tanque (celdas 13 y 15 de la fila 8, dueños 4 y 3, en guerra) dispara, se mueve, recibe daño, gana experiencia y muere
		/// como el exe: la fila «unidades» de los dos cada 25 ticks hasta el 300.</summary>
		[ConRecursosFact]
		public void DueloContraUnTanqueComoElExe() => DueloDeTierra.Verificar(7);

		/// <summary>Sin enemigo y con la orden de ir a la celda (20, 12) se pone en marcha, avanza por su terreno y llega como el exe: la fila «unidades» cada 15 ticks hasta el 150.</summary>
		[ConRecursosFact]
		public void VaALaCeldaQueSeLeOrdenaComoElExe() => DueloDeTierra.Verificar(7, ir: true);

		/// <summary>Con la orden de ir a un bosque (13, 11), a un muro (13, 7) y al agua (21, 9) pasa, se detiene o rodea como el exe según los tiles de su conjunto: la fila «unidades» cada 15 ticks hasta el 150.</summary>
		[ConRecursosFact]
		public void VaAlBosqueAlMuroYAlAguaComoElExe()
		{
			DueloDeTierra.Verificar(7, terreno: "bosque", dx: 13, dy: 11);
			DueloDeTierra.Verificar(7, terreno: "muro", dx: 13, dy: 7);
			DueloDeTierra.Verificar(7, terreno: "agua", dx: 21, dy: 9);
		}

		/// <summary>Desde tres celdas de origen distintas, con la orden de ir a un bosque, a un muro y al agua cercanos a cada una, pasa, se detiene o rodea como el exe: la fila «unidades» cada 15 ticks hasta el 150.</summary>
		[ConRecursosFact]
		public void VaDeVariosOrigenesAlBosqueAlMuroYAlAguaComoElExe()
		{
			DueloDeTierra.Verificar(7, terreno: "bosque", dx: 3, dy: 14, ox: 4, oy: 12, archivo: "7-0-bosque.json");
			DueloDeTierra.Verificar(7, terreno: "muro", dx: 1, dy: 12, ox: 4, oy: 12, archivo: "7-0-muro.json");
			DueloDeTierra.Verificar(7, terreno: "agua", dx: 4, dy: 22, ox: 4, oy: 12, archivo: "7-0-agua.json");
			DueloDeTierra.Verificar(7, terreno: "bosque", dx: 0, dy: 33, ox: 3, oy: 31, archivo: "7-1-bosque.json");
			DueloDeTierra.Verificar(7, terreno: "muro", dx: 2, dy: 29, ox: 3, oy: 31, archivo: "7-1-muro.json");
			DueloDeTierra.Verificar(7, terreno: "agua", dx: 1, dy: 30, ox: 3, oy: 31, archivo: "7-1-agua.json");
			DueloDeTierra.Verificar(7, terreno: "bosque", dx: 19, dy: 2, ox: 24, oy: 2, archivo: "7-2-bosque.json");
			DueloDeTierra.Verificar(7, terreno: "muro", dx: 25, dy: 6, ox: 24, oy: 2, archivo: "7-2-muro.json");
			DueloDeTierra.Verificar(7, terreno: "agua", dx: 26, dy: 6, ox: 24, oy: 2, archivo: "7-2-agua.json");
		}

		/// <summary>Contra un barco (Destroyer), un avión posado (Fighter) y un submarino, en guerra y con el blanco fijado: dispara solo a los que su arma admite y ellos le responden como el exe, tick a tick hasta el 300 (fila «unidades» cada 25).</summary>
		[ConRecursosFact]
		public void DueloContraBarcoAvionYSubmarinoComoElExe()
		{
			foreach (var b in new[] { 22, 30, 21 })
				DueloDeTierra.Verificar(7, carpeta: "blancos", archivo: "7-" + b + ".json");
		}

		/// <summary>Con 300 de combustible y la orden de ir a la refinería 759 de su dueño (celda 107, 101) va, repone el combustible y sale como el exe, tick a tick hasta el 300 (fila «unidades» cada 25).</summary>
		[ConRecursosFact]
		public void RepostaEnLaRefineriaComoElExe() => DueloDeTierra.Verificar(7, ox: 107, oy: 101, refineria: 759, combustible: 300);

		/// <summary>En guerra con un enemigo a dos celdas y sin blanco fijado, lo halla por su barrido, apunta, dispara y recibe como el exe, tick a tick hasta el 300 (fila «unidades» y efectos cada 25).</summary>
		[ConRecursosFact]
		public void HallaSuBlancoPorSuBarridoComoElExe() => DueloDeTierra.Verificar(7, sinEnlace: true);

		/// <summary>Dos como ella del mismo dueño reciben la orden de mover (0x2a) y la de girar (0x29) en formación a la celda (20, 12) al empezar el tick 5: el líder (bandera 0x2000), los puestos y el rumbo quedan como en el exe, tick a tick hasta el 300 (fila «unidades» cada 25).</summary>
		[ConRecursosFact]
		public void FormaEnFormacionComoElExe()
		{
			DueloDeTierra.Verificar(7, formacion: 0x2a);
			DueloDeTierra.Verificar(7, formacion: 0x29);
		}

		/// <summary>En otros tres claros, con otros dueños y el enemigo a 5, 9 y 2 celdas, halla su blanco por su barrido, dispara, se mueve, recibe daño, muere y deja lo que deja como el exe durante 600 ticks (fila «unidades» y efectos cada 50).</summary>
		[ConRecursosFact]
		public void AdquiereYMuereEnOtrosEscenariosComoElExe()
		{
			for (var i = 0; i < 3; i++)
				DueloDeTierra.Verificar(7, escenario: i, sinEnlace: true);
		}

		/// <summary>El duelo contra un tanque seguido hasta el tick 900 (fila «unidades» y efectos cada 75): lo que queda tras la muerte —humo, escombros, fuego, lo que la partida produce después— sigue siendo el del exe.</summary>
		[ConRecursosFact]
		public void LoQueQuedaDespuesDeMorirComoElExe() => DueloDeTierra.Verificar(7, carpeta: "duelos-largos");

		/// <summary>Con las 15 órdenes del jugador (atacar, mover, abordar, explotar la mina, repostar, ir a un edificio, descargar, girar…) dadas a una unidad creada de su tipo con otra del mismo dueño al lado, acepta las suyas y rechaza las ajenas como el exe: pila, variables, enlaces y movimiento 100 ticks (fila «unidades» cada 20).</summary>
		[ConRecursosFact]
		public void RespondeALasOrdenesDelJugadorComoElExe()
		{
			foreach (var orden in new[] { "0x07,B,5", "0x08,64573,5", "0x0a,B,5", "0x0c,B,5", "0x0e,802,5", "0x11,15,5", "0x12,802,5", "0x13,802,5", "0x14,B,5", "0x15,163,5", "0x24,802,5", "0x25,B,5", "0x26,802,5", "0x27,B,5", "0x28,64573,5" })
				DueloDeTierra.Verificar(7, orden: orden);
		}

		/// <summary>Con el trabajo GoGroup y su puesto (16, 10) y rumbo 10 —lo que la orden de formación deja en un líder del archivo— va a su puesto, gira y se detiene como el exe, tick a tick hasta el 300 (fila «unidades» cada 25).</summary>
		[ConRecursosFact]
		public void VaASuPuestoDeFormacionComoElExe() => DueloDeTierra.Verificar(7, grupo: true);

		/// <summary>Con las dos del jugador local, la orden de mover (0x2a) y la de girar (0x29) en formación a la celda (20, 12) en el tick 5 empujan GoGroup, y van a sus puestos, giran y se detienen como el exe, tick a tick hasta el 300.</summary>
		[ConRecursosFact]
		public void FormaEnFormacionComoElJugadorComoElExe()
		{
			DueloDeTierra.Verificar(7, formacion: 0x2a, humano: true);
			DueloDeTierra.Verificar(7, formacion: 0x29, humano: true);
		}

		/// <summary>Con más de dos unidades creadas (un aliado, dos enemigos, uno a 12 y otro a 15 celdas) y sin blanco fijado, elige su blanco por su barrido y se comporta como el exe durante 600 ticks (fila «unidades» y efectos cada 50), en tres claros con otros dueños.</summary>
		[ConRecursosFact]
		public void ConVariasUnidadesYEnemigosLejanosComoElExe()
		{
			for (var i = 0; i < 3; i++)
				DueloDeTierra.Verificar(7, multi: i, sinEnlace: true);
		}

		/// <summary>Las órdenes 0x14, 0x24, 0x25 y 0x27 dejan en el objeto destino las palabras +0x20/+0x22 que deja el exe (visibles en la 0x24 sobre un edificio: 0x400), y la 0x15 sobre el HQ propio (148) y sobre el de un aliado (163, dueños 5 y 6 aliados) se comporta como el exe, tick a tick.</summary>
		[ConRecursosFact]
		public void PalabraDelDestinoYHQPropioYAliadoComoElExe()
		{
			foreach (var (orden, archivo, alianza) in new[] { ("0x14,B,5", "0x14", null), ("0x24,802,5", "0x24", null), ("0x25,B,5", "0x25", null), ("0x27,B,5", "0x27", null), ("0x15,148,5", "0x15p", null), ("0x15,163,5", "0x15a", "5,6") })
				DueloDeTierra.Verificar(7, orden: orden, carpeta: "ordenes2", archivo: $"7-{archivo}.json", alianza: alianza);
		}

		/// <summary>Las mismas órdenes del jugador con el dueño 3 en (24, 164): unidad de A, refinería 901, HQ 118, mina 15 y B a dos celdas, 100 ticks, fila cada 20.</summary>
		[ConRecursosFact]
		public void RespondeALasOrdenesEnOtroClaroComoElExe()
		{
			foreach (var o in new[] { "0x07,B", "0x08,42014", "0x0a,B", "0x0c,B", "0x0e,901", "0x11,15", "0x12,901", "0x13,901", "0x14,B", "0x15,118", "0x24,901", "0x25,B", "0x26,901", "0x27,B", "0x28,42014" })
				DueloDeTierra.Verificar(7, orden: o + ",5", carpeta: "ordenes3", archivo: $"7-{o.Split(',')[0]}.json");
		}

		/// <summary>La orden de abordar (0xc) a un Transport (25) o a un Hovercraft (28) del mismo dueño en el agua frente a un muelle, con la unidad en tierra junto a él: sus trabajos, el rumbo y la posición del abordaje son los del exe 300 ticks (fila cada 20), en los muelles (100, 2) y (183, 11).</summary>
		[ConRecursosFact]
		public void AbordaUnTransporteDesdeUnMuelleComoElExe()
		{
			foreach (var (i, ox, oy, bx, by) in new[] { (0, 100, 5, 100, 1), (1, 183, 8, 183, 12), (2, 100, 5, 100, 1) })
				DueloDeTierra.Verificar(7, orden: "0xc,B,5", carpeta: "abordar", archivo: $"7-{i}.json", ox: ox, oy: oy, celdaB: bx | by << 8);
		}

		/// <summary>Abordar (0xc) un Transport lleno (cuatro adentro: las palabras +0x20 y +0x22 en 4) no hace nada, y uno ya atracado (+0x30 &amp; 0x20000000 y su variable 1) lleva a la unidad por su variable 1: los trabajos, el rumbo y la posición son los del exe 200 ticks (fila cada 20), frente al muelle (100, 2).</summary>
		[ConRecursosFact]
		public void NoAbordaUnTransporteLlenoYAbordaUnoAtracadoComoElExe()
		{
			DueloDeTierra.Verificar(7, orden: "0xc,B,5", carpeta: "abordar-estado", archivo: "7-lleno.json", ox: 100, oy: 5, celdaB: 100 | 1 << 8, estadoB: "0:4:0");
			DueloDeTierra.Verificar(7, orden: "0xc,B,5", carpeta: "abordar-estado", archivo: "7-atracado.json", ox: 100, oy: 5, celdaB: 100 | 1 << 8, estadoB: "0x20000000:0:26882");
		}
	}
}
