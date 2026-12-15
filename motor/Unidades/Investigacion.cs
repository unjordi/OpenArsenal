using System.Collections.Generic;
using Recurso = OpenArsenal.Logica.Economia.Recurso;

namespace OpenArsenal.Motor.Unidades
{
	/// <summary>Avisos de la partida: FUN_00442f90 (con el filtro de la vista).</summary>
	public interface IPartidaAvisos
	{
		void AvisarCerca(int id, int dueno, int vida, int lugar);
	}

	/// <summary>Lo que la investigación del HQ pide de la partida además de <see cref="IPartidaFabrica"/>.</summary>
	public interface IPartidaInvestigacion
	{
		/// <summary>Bit de lo investigable por el dueño según el escenario (DAT_004d40f8 + dueño·16).</summary>
		bool Investigable(int dueno, int tecnologia);
		/// <summary>Lo investigado por el dueño (DAT_004d4178 + dueño·16), como bits.</summary>
		ulong InvestigadoDe(int dueno);
		/// <summary>FUN_00454516 sobre DAT_004d4178 + dueño·16.</summary>
		void AltaInvestigado(int dueno, int tecnologia);
		/// <summary>vslot 0xe8 = FUN_004547b5: registro +1 del dueño (CPU).</summary>
		bool Cpu(int dueno);
		/// <summary>vslot 0x118(0): las finanzas del dueño.</summary>
		uint Finanzas(int dueno);
		/// <summary>Registro +0x3e del dueño (altruismo; con 0 la CPU no investiga las armas especiales 30–33).</summary>
		int Altruismo(int dueno);
		/// <summary>Registro 0x4c8504 del dueño.</summary>
		uint Registro504(int dueno);
		/// <summary>Los edificios en el orden de la lista DAT_004c83a0.</summary>
		IReadOnlyList<Edificio> EdificiosEnOrden { get; }
		/// <summary>El generador del exe (FUN_00471b0f).</summary>
		Logica.IAzar Azar { get; }
		/// <summary>FUN_00442d1c(id, dueño, vida, lugar, retardo).</summary>
		void Avisar(int id, int dueno, int vida, int lugar, int retardo);
		/// <summary>Con un objeto enfocado (DAT_004d6674) y el dueño local (DAT_004c835c), su vslot 0x198: rearma su recuadro.</summary>
		void RearmarEnfocada(int dueno) { }
	}

	/// <summary>Investigación del HQ (tipo 10): sus vslots 0x304 = FUN_0046207b (arranque) y 0x2ec = FUN_00461eba (paso) dentro del despacho
	/// FUN_0040c178. +0x48 = la tecnología elegida (0xff = ninguna); variables 0xd (tecnología en curso), 9 (pasos que faltan), 10 (pasos), 0xf
	/// (lo pagado) y 0x1d (cuenta del aviso de HQ ocioso del humano).</summary>
	public static class Investigacion
	{
		public const int Total = Datos.Investigacion.Total;

		/// <summary>FUN_0046202a: no está en <paramref name="s"/>, es investigable por el dueño y sus prerrequisitos están en <paramref name="s"/>.</summary>
		static bool Disponible(IPartidaInvestigacion p, int dueno, ulong s, int i) =>
			(s >> i & 1) == 0 && p.Investigable(dueno, i) && (Datos.Investigacion.Prerrequisitos[i] & ~s) == 0;

		/// <summary>FUN_0046202a para el menú del HQ: la tecnología <paramref name="tema"/> está disponible para su dueño (con lo investigado y su nación; el menú no mira lo que investigan los otros HQ).</summary>
		public static bool PuedeInvestigar(Edificio hq, int tema, IPartidaInvestigacion p) =>
			Disponible(p, hq.Dueno, p.InvestigadoDe(hq.Dueno) | 1UL << (hq.Variante + 0x27), tema);

		/// <summary>FUN_0046207b (vslot 0x304 del HQ): marca 0x100 en la celda de salida (0xc0) de la rejilla; sin el registro 0x4c8504 &amp; 0x10 y
		/// siendo CPU elige tecnología (Ground Units 0 → Navy Units 2 → Defense Weapons 1, la primera disponible; si no, con finanzas ≥ 10000, al
		/// azar entre copias por peso, la lista A antes que la B; sin ninguna, registro |= 0x10); el humano sin elegir cuenta la var 0x1d (60;
		/// −1 por recuento con finanzas &gt; 10000; en 0 vuelve a 45 con el aviso 0x36b) o, sin nada disponible, registro |= 0x10. Con tecnología
		/// arranca: var 0xd = ella, 9 y 10 = su tiempo (0x230), 0xf = 0, +0x30 = (+0x30 &amp; ~0x40000000) | 0x10000000 y empuja 0x21.</summary>
		public static void Arrancar(Edificio e, IPartidaFabrica pf, IPartidaInvestigacion p)
		{
			var m = pf.Mundo;
			if (m != null)
			{
				var c = e.Salida(m);
				var (x, y) = (c & 0xff, c >> 8);
				m.PonerCelda(x, y, m.Celda(x, y) | 0x100);   // FUN_00430e46(DAT_004ca1c0, x, y, 0x100)
			}

			var d = e.Dueno;
			var t = e.Trabajos;
			var s = p.InvestigadoDe(d) | 1UL << (e.Variante + 0x27);
			if ((p.Registro504(d) & 0x10) == 0 && p.Cpu(d))
			{
				foreach (var o in p.EdificiosEnOrden)
					if (o.Tipo == 10 && o.Dueno == d && o != e && o.Encargo != 0xff)
						s |= 1UL << o.Encargo;
				var primera = new[] { 0, 2, 1 };
				foreach (var i in primera)
					if (Disponible(p, d, s, i))
					{
						e.Encargo = i;
						Empezar(e, pf);
						return;
					}

				if (p.Finanzas(d) < 10000)
					return;
				var a = new List<int>();
				var b = new List<int>();
				for (var i = 0; i < Total; i++)
					if (Disponible(p, d, s, i))
						Pesos(i, e.Variante, p.Altruismo(d), a, b);
				var lista = a.Count > 0 ? a : b;
				if (lista.Count == 0)
					pf.MarcarRegistro504(d, 0x10);
				else
					e.Encargo = lista[p.Azar.Siguiente(lista.Count)];   // FUN_00454340(lista, 0)
			}

			if (e.Encargo == 0xff)
			{
				if ((p.Registro504(d) & 0x10) != 0 || p.Cpu(d))
					return;
				var hay = false;
				for (var i = 0; i < Total && !hay; i++)
					hay = Disponible(p, d, s, i);
				if (!hay)
				{
					pf.MarcarRegistro504(d, 0x10);
					return;
				}

				var cuenta = t.TryLeer(0x1d, out var v) ? v : 0x3c;   // vslot 0x1d8 con 0x3c de antemano
				if (p.Finanzas(d) > 10000)
					cuenta = (cuenta + 0xffff) & 0xffff;
				if ((short)cuenta == 0)
				{
					cuenta = 0x2d;
					if (m != null)
						p.Avisar(0x36b, d, 0, e.Centro(m), 0);   // FUN_00442f75: el HQ está ocioso
				}
				t.Fijar(0x1d, cuenta);
				return;
			}

			t.Borrar(0x1d);
			Empezar(e, pf);
		}

		// listas A y B de FUN_0046207b (tabla de saltos @0x4624f5): cada tecnología entra n copias (FUN_0045430a; capacidad 100 → 99 copias)
		static void Pesos(int i, int nacion, int altruismo, List<int> a, List<int> b)
		{
			void Poner(List<int> l, int n)
			{
				for (; n > 0 && l.Count < 99; n--)
					l.Add(i);
			}

			switch (i)
			{
				case 3: case 21: Poner(a, 4); break;
				case 6: case 9: Poner(a, 6); break;
				case 7: case 11: Poner(a, 2); break;
				case 8: Poner(nacion == 1 ? a : b, 3); break;
				case 10:
					if (nacion is 1 or 4)
						Poner(a, 3);
					Poner(b, 3);
					break;
				case 12: Poner(b, nacion == 3 ? 3 : 1); break;
				case 13: case 16: Poner(b, 6); break;
				case 14: case 15: Poner(b, nacion == 2 ? 3 : 1); break;
				case 18: case 19: Poner(b, nacion == 0 ? 3 : 1); break;
				case 22: case 23: case 25: case 26: case 27: Poner(b, 3); break;
				case 30: case 31: case 32: case 33:
					if (altruismo != 0)
						Poner(b, 3);
					break;
				default: Poner(b, 1); break;
			}
		}

		static void Empezar(Edificio e, IPartidaFabrica pf)
		{
			var t = e.Trabajos;
			t.Fijar(0xd, (byte)e.Encargo);
			var tiempo = Datos.Investigacion.Tiempo[e.Encargo];
			Fabrica.FijarPasos(pf, t, e.Dueno, tiempo);   // 0x230 = FUN_00455c98
			t.Fijar(0xf, 0);
			e.Banderas = e.Banderas & ~0x40000000u | 0x10000000;
			t.Empujar(Fabrica.Producir);			pf.Rearmar(e);
		}

		/// <summary>FUN_00461eba (vslot 0x2ec del HQ): con la tecnología de la var 0xd ya investigada, termina (0x338). Si +0x48 ya no es ella,
		/// +0x33 &amp;= ~0x10, reembolsa lo pagado (var 0xf) y aborta (0x1ac). Si no: con la var 9 &lt; el tiempo cobra costo / tiempo de finanzas
		/// (sin alcance: +0x33 |= 0x40 y espera), sumándolo a la var 0xf; con la var 9 ≠ 0 la baja; en 0 la da de alta en lo investigado con sus
		/// llaves (27 → 44 · 30 → 44 y 45 · 31, 33 → 45) y termina. Devuelve si avanzó.</summary>
		public static bool Paso(Edificio e, IPartidaFabrica pf, IPartidaInvestigacion p)
		{
			var t = e.Trabajos;
			var d = e.Dueno;
			var tech = (byte)t.Leer(0xd);
			if ((p.InvestigadoDe(d) >> tech & 1) != 0)
			{
				Terminar(e, p);
				return false;
			}

			var pagado = t.Leer(0xf);
			if ((byte)e.Encargo != tech)
			{
				e.Banderas33 &= 0xef;
				pf.Abonar(d, Recurso.Finanzas, pagado);
				t.Reiniciar((e.Banderas & 0x800) != 0);   // 0x1ac = FUN_00455d68
				return false;
			}

			var n = (ushort)t.Leer(9);
			var tiempo = Datos.Investigacion.Tiempo[tech];
			var porPaso = Datos.Investigacion.Costo[tech] / tiempo;
			if (n < tiempo)
			{
				if (!pf.Verificar(d, Recurso.Finanzas, porPaso))
				{
					e.Banderas33 |= 0x40;
					return false;
				}

				e.Banderas33 &= 0xbf;
				pf.Cobrar(d, Recurso.Finanzas, porPaso);
				t.Fijar(0xf, porPaso + pagado);
			}

			if (n != 0)
			{
				t.Fijar(9, n - 1);
				return true;
			}

			p.AltaInvestigado(d, tech);
			switch (tech)
			{
				case 27: p.AltaInvestigado(d, 0x2c); break;
				case 30: p.AltaInvestigado(d, 0x2c); p.AltaInvestigado(d, 0x2d); break;
				case 31: case 33: p.AltaInvestigado(d, 0x2d); break;
			}

			p.Avisar(0xe5, d, 0, e.X | e.Y << 8, 0);   // FUN_00442f75: "Research completed" en su celda (+0x34)
			Terminar(e, p);
			return true;
		}

		/// <summary>0x338 del HQ = FUN_00461e88: +0x33 &amp;= ~0x10, +0x48 = 0xff, aborta (0x1ac) y, si el HQ es del jugador local, rearma el
		/// recuadro del objeto enfocado (0x198).</summary>
		static void Terminar(Edificio e, IPartidaInvestigacion p)
		{
			e.Banderas33 &= 0xef;
			e.Encargo = 0xff;
			e.Trabajos.Reiniciar((e.Banderas & 0x800) != 0);
			p.RearmarEnfocada(e.Dueno);
		}
	}
}
