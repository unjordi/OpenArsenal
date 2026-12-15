using System.Linq;
using OpenArsenal.Motor.Unidades;
using Xunit;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor.Tests
{
	public class TransportTests
	{
		// RAMPA DEL TRANSPORTE (25; DUELO_EN=205,40 DUELO_PILA_A=0x1d,0x24 prueba_duelo.py 1500 25 27): nace vacío (+0x30 = 0x40). El
		// trabajo 0x24 (FUN_00466dfd) abre la rampa: sprite base + 0x22, +0x30 |= 0x40000008. Desde el tick 2 su 0x380 (FUN_00466add) se
		// inmoviliza y anima la rampa cada 3 ticks (+0x70, espera +0x4e); WtBoard (0x428 = FUN_00466e59) sin nadie subiendo la cierra
		// (+0x30 |= 0x80000000) y queda en ocio (FUN_004675f5: +0x33 |= 2); en el tick 8 baja al cuadro 0 y vuelve al sprite base.
				// Datos: DUELO_CELDA=205,40 DUELO_PILA_A=0x1d,0x24 VOLCAR=motor-pruebas/datos/duelos-mar/transport-rampa.json VOLCAR_TICKS=1,2,3,7,8 diferencial/prueba_duelo.py EXE 8 25 27
[ConRecursosFact]
		public void ElTransporteAbreYCierraLaRampaComoElExe()
		{
			var (p, a, _) = PartidaDelExe.Duelo(25, 27, 205 | 40 << 8);
			a.Trabajos.Empujar(0x1d);
			a.Trabajos.Empujar(0x24);
			DueloDelExe.Verificar(p, "transport-rampa");
		}

		// Mover un transporte a tierra (8 → 0x290 = FUN_00467423; diferencial CORREN=950,2368,954 ORDEN=5,8,950,24161;5,8,2368,63549;
		// 5,8,954,41080): el 950 cargado, mandado a (97, 94), busca un muelle cerca de donde acaba su ruta por mar y va a desembarcar ahí:
		// destino = el frente (92, 112), GoBoard/AlignBch/rampa/descarga, variable 1 = el muelle (91, 112) y 2 = el destino pedido, ambos con
		// los bytes cruzados. El 954 vacío solo se mueve. Valores del exe tras la orden.
				// Datos: CORREN=950,954 ORDEN="5,8,950,24161;5,8,954,41080" VOLCAR_UNIDADES=motor-pruebas/datos/duelos-mar/transport-orden.json VOLCAR_UNIDADES_TICKS=6 diferencial/prueba_partida_todos.py EXE 6
[ConRecursosFact]
		public void ElTransporteCargadoVaADesembarcarAlMuelleYElVacioSoloSeMueve()
		{
			var p = PartidaDelExe.ConOrden(q =>
			{
				q.OrdenMover(q.PorId(950), 97 | 94 << 8);
				q.OrdenMover(q.PorId(954), 120 | 160 << 8);
			}, new uint[] { 950, 954 });
			DueloDelExe.Verificar(p, "transport-orden", 950, 954);
		}

		// BARCOS DEL ARCHIVO con cuerpo (21, 25, 26, 28: golpe 0x178 y muerte de tierra; el 0x1ac del transporte = FUN_00467695): una Hv
		// Artillery (7) del dueño 3 junto a los transportes del dueño 2 en (99, 150) (prueba_duelo.py con DUELO_EN=99,150 DUELO_DUENOS=3,2
		// 1500 7 9): en el tick 414 su impacto alcanza a los transportes 1702 (150 → 135) y 837 (113 → 108), sin frontera.
		[ConRecursosFact]
		public void LosTransportesDelArchivoRecibenElGolpeComoElExe()
		{
			var (p, _, _) = PartidaDelExe.Duelo(7, 9, 101 | 148 << 8, 3, 2);
			for (var t = 0; t < 413; t++)
				p.Tick();
			Assert.Equal((150, 113), (p.VidaDelArchivo(1702), p.VidaDelArchivo(837)));
			p.Tick();
			Assert.Equal((150, 113), (p.VidaDelArchivo(1702), p.VidaDelArchivo(837)));
			Assert.Equal(0, p.FronteraCombate);
		}

		// El mismo transporte 950, en el muelle, descarga (0x20 = FUN_00466ebe) a la unidad 2337 que trae el archivo a bordo (su enlace 7
		// es el transporte del archivo): en el tick 1217 sale a tierra y el transporte sigue en la descarga, como en el exe.
				// Datos: CORREN=950 ORDEN=5,8,950,24161 VOLCAR_UNIDADES=motor-pruebas/datos/duelos-mar/transport-descarga.json VOLCAR_UNIDADES_TICKS=1216,1217 diferencial/prueba_partida_todos.py EXE 1217 (a bordo en el 1216, fuera en el 1217: su fila aparece)
[ConRecursosFact]
		public void ElTransporteDescargaASuPasajeroDelArchivo()
		{
			var p = PartidaDelExe.ConOrden(q => q.OrdenMover(q.PorId(950), 97 | 94 << 8), new uint[] { 950 });
			DueloDelExe.Verificar(p, "transport-descarga", 950, 2337);
		}
	}
}
