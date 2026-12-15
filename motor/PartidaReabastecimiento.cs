using System.Collections.Generic;
using System.Linq;
using OpenArsenal.Motor.Unidades;

namespace OpenArsenal.Motor
{
	// FASE 4 DE LA IA = FUN_00424d00 (ronda 4 del despachador ~FUN_00426757): reabastecimiento de combustible entre unidades.
	public sealed partial class Partida
	{
		/// <summary>FUN_00424d00: con combustible del campamento (0x118(2)) ≥ 5000 recorre la lista de tierra (DAT_004c8d08) en orden. Las que
		/// reparten (0x54: Gas Truck 2 de tierra, Tanker 19 naval), suyas y ociosas (0x1a0 = FUN_00455926) son reabastecedoras; las que no,
		/// si 0xa0 del campamento (FUN_00454b1d: les falta combustible —0x9c = FUN_00419369, +0x52 bajo la mitad de su capacidad— y son
		/// suyas; con la opción 0x4c835b &amp; 8, aliadas) son necesitadas: con +0x22 &amp; 0x200 (0xf4) entran siempre, sin ella solo si no hay
		/// otra en la lista a 15 o menos en su zona (FUN_00424ae5); de tierra y navales (0x2c) por separado. Luego salen las que tienen
		/// +0x22 &amp; 0x200 (FUN_00424c33), se emparejan (FUN_00424c81: tierra tope 0x40, mar 0x60) y avisa al jugador local (FUN_004247e1:
		/// 0x4c8504 &amp; 0x400 → 0xf9 vida 0x3c; &amp; 0x1000 → 0x360 vida 0x50).</summary>
		public void Reabastecimiento(int dueno)
		{
			if (dueno is < 0 or >= 8 || (uint)Combustible[dueno] < 5000)
				return;
			List<object> repTierra = new(), repMar = new(), necTierra = new(), necMar = new();
			foreach (var o in Tierra.ToArray())
			{
				var tipo = TipoTierra(o);
				if (tipo is 2 or 19)
				{
					if (DuenoTierra(o) == dueno && Ocioso1a0(o))
						(tipo == 2 ? repTierra : repMar).Add(o);
					continue;
				}

				// 0x9c: FUN_00419369 (+0x52 bajo la mitad de la tabla +0xa); 0 en las defensas 39–43 (medido)
				if (tipo is >= 39 and <= 43 || !(CombustibleTierra(o) < Datos.Unidades.CostoCombustible[tipo] >> 1 && DuenoTierra(o) == dueno))
					continue;
				var lista = EsBarcoTipo(tipo) ? necMar : necTierra;
				if ((Palabra22Tierra(o) & 0x200) == 0 && HayCerca(lista, CeldaTierra(o)))
					continue;
				lista.Add(o);
			}

			necTierra.RemoveAll(o => (Palabra22Tierra(o) & 0x200) != 0);
			necMar.RemoveAll(o => (Palabra22Tierra(o) & 0x200) != 0);
			Emparejar(repTierra, necTierra, 0x40);
			AvisoReabastecer(dueno, necTierra, 0x400, 0xf9, 0x3c);
			Emparejar(repMar, necMar, 0x60);
			AvisoReabastecer(dueno, necMar, 0x1000, 0x360, 0x50);
		}

		// 0x2c de las unidades: falso en los barcos 19–28 (vtables medidas)
		static bool EsBarcoTipo(int tipo) => tipo is >= 19 and <= 28;

		// FUN_00424ae5 / FUN_00424b8c: a 15 o menos (~FUN_0043121b) y en la misma zona (~FUN_00430ce6) que la celda
		bool Cerca(object o, int celda)
		{
			var c = CeldaTierra(o);
			return (byte)Mundo.Distancia(celda & 0xff, celda >> 8, c & 0xff, c >> 8) <= 0xf && Mundo.Zonas.Misma(celda & 0xff, celda >> 8, c & 0xff, c >> 8);
		}

		bool HayCerca(List<object> lista, int celda) => lista.Any(o => Cerca(o, celda));

		/// <summary>FUN_00424c81: mientras queden de las dos, el par de menor costo (FUN_00424346); el reabastecedor aborta (0x1ac = TskAbort, que
		/// siempre devuelve 1), recibe la orden 0x2c8 (FUN_004193d3) y sale de su lista; se quitan las necesitadas cerca de la atendida.</summary>
		void Emparejar(List<object> reabastecedores, List<object> necesitadas, int tope)
		{
			while (necesitadas.Count != 0 && reabastecedores.Count != 0 && ParMasBarato(reabastecedores, necesitadas, tope) is var (r, n) && r != null)
			{
				var u = CuerpoTierra(r);
				Entrar(r, u);   // una unidad del archivo que no corre actúa por su cuerpo con las banderas del Quieto
				u.Abortar();
				if (PonerPalabra(n, 0x200))
				{
					u.Trabajos.Enlazar(3, n);
					u.Trabajos.Empujar(Unidad.TrabajoReabastecer);
				}
				else
					FronteraDespacho++;
				Salir(r, u);

				var celda = CeldaTierra(n);
				necesitadas.RemoveAll(x => Cerca(x, celda));
				reabastecedores.Remove(r);
			}
		}

		/// <summary>FUN_00424346: por cada reabastecedor y cada necesitada, en orden, a tiro por ruta (~FUN_0045c580 con su tipo, su celda, la
		/// +0x34 de la otra, su arma 0xb0 y el tope que baja al costo hallado); el de menor costo estricto, y corta con costo &lt; 2.</summary>
		(object R, object N) ParMasBarato(List<object> reabastecedores, List<object> necesitadas, int tope)
		{
			(object, object) mejor = (null, null);
			foreach (var r in reabastecedores)
			{
				var tipo = TipoTierra(r);
				var arma = Datos.Unidades.Arma[tipo];
				foreach (var n in necesitadas)
					if (arma != 0 && Mundo.ATiroPorRuta(tipo, CeldaTierra(r), CeldaTierra(n), Datos.Armas.Alcance[arma], tope, out var costo))
					{
						mejor = (r, n);
						tope = costo;
						if (costo < 2)
							return mejor;
					}
			}

			return mejor;
		}

		// FUN_004247e1: al jugador local con el bit del registro 0x4c8504, en la 0xbc de la primera de la lista que sea suya
		void AvisoReabastecer(int dueno, List<object> necesitadas, uint bit, int aviso, int vida)
		{
			if (dueno != JugadorLocalEfectivo || (Registro504[dueno] & bit) == 0)
				return;
			if (necesitadas.FirstOrDefault(o => DuenoTierra(o) == dueno) is { } n)
				Avisar(aviso, dueno, vida, CentroDe(n), 0);   // 0xbc: la celda de una unidad, el centro de un edificio
		}

		/// <summary>Para el diferencial: de cada Gas Truck o Tanker de la lista de tierra, por id: id, cima de la pila, id del enlace 3 y
		/// +0x30; luego, los ids (en orden) de las unidades de tierra con +0x22 &amp; 0x200.</summary>
		public IEnumerable<int> FilaReabastecimiento()
		{
			var rep = Tierra.Where(o => TipoTierra(o) is 2 or 19).OrderBy(o => IdDe(o)).SelectMany(o =>
			{
				int cima, b30;
				uint e3;
				b30 = Banderas30Tierra(o);
				if (CuerpoSiHay(o) is { } u)
					(cima, e3) = (u.Trabajos.Pila().FirstOrDefault(), u.Trabajos.Enlace<object>(3) is Camion c ? c.Id : IdDe(u.Trabajos.Enlace<object>(3)));
				else
				{
					var a = archivoQuietos[((Quieto)o).Id];
					(cima, e3) = (a.Trabajos.Count != 0 ? a.Trabajos[0] : 0, enlacesArchivo.TryGetValue(a.Id, out var la) ? la.FirstOrDefault(x => x.Rol == 3).Id : 0);
				}

				return new[] { (int)IdDe(o), cima, (int)e3, b30 };
			});
			var con200 = Tierra.Where(o => (Palabra22Tierra(o) & 0x200) != 0).Select(o => (int)(o is Camion c ? c.Id : IdDe(o))).OrderBy(i => i);
			return rep.Concat(new[] { -1 }).Concat(con200);
		}

		// lo de un objeto de la lista de tierra: el de su unidad si corre, el de su cuerpo si una unidad del archivo ya lo tiene, si no el del archivo
		Unidad CuerpoTierra(object o) => UnidadDe(o) ?? (o is Quieto q ? CuerpoDe(q) : null);
		Unidad CuerpoSiHay(object o) => UnidadDe(o) ?? (o is Quieto q && cuerpos.TryGetValue(q, out var c) ? c : null);
		int TipoTierra(object o) => o is Camion ? 1 : Tipo(o);
		int DuenoTierra(object o) => o is Camion c ? c.Cuerpo.Dueno : UnidadDe(o) is { } u ? u.Dueno : ((IPartidaFabrica)this).DuenoDe(o);
		int CeldaTierra(object o) => o is Camion c ? c.Movil.Celda : CeldaDe(o);

		int CombustibleTierra(object o) => CuerpoSiHay(o) is { } u ? u.Movil.Combustible : o is Quieto q ? q.Combustible : 0;

		// +0x30: el del Quieto en las del archivo que no corren (lo que escriben el empuje y los demás); si no, el de su unidad
		int Banderas30Tierra(object o) => o is Quieto q ? q.BanderasObjeto : CuerpoSiHay(o) is { } u ? (int)u.Movil.Banderas : 0;

		int Palabra22Tierra(object o) => CuerpoSiHay(o) is { } u ? u.Movil.Palabras.Anterior
			: o is Quieto q && archivoQuietos.TryGetValue(q.Id, out var a) ? a.Palabra22 : 0;

		// 0x1a0 = FUN_00455926: +0x30 &amp; 0x804004 en 0 y sin trabajo (0x1b4 = la cima de la pila +0x38) o con +0x31 &amp; 0x10
		bool Ocioso1a0(object o)
		{
			int trabajo;
			if (o is Camion cm)
				return ((int)cm.Movil.Banderas & 0x804004) == 0 && (cm.Trabajos.Pila().FirstOrDefault() == 0 || ((int)cm.Movil.Banderas & 0x1000) != 0);
			if (CuerpoSiHay(o) is { } u)
				trabajo = u.Trabajos.Pila().FirstOrDefault();
			else if (o is Quieto q && archivoQuietos.TryGetValue(q.Id, out var a))
				trabajo = a.Trabajos.Count != 0 ? a.Trabajos[0] : 0;
			else
				return false;
			var b30 = Banderas30Tierra(o);
			return (b30 & 0x804004) == 0 && (trabajo == 0 || (b30 & 0x1000) != 0);
		}
	}
}
