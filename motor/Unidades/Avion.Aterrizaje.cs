using System.Linq;
using OpenArsenal.Logica.Unidades;

namespace OpenArsenal.Motor.Unidades
{
	// Aterrizaje: volver a la base y posarse; despacho y ocio en vuelo.
	public sealed partial class Avion
	{
		// 0x3f0 = FUN_0040615c(base): si se detiene, aterriza en ella (0x2a0)
		void Volver(object b)
		{
			if (Detener())
				AterrizarEn(b);
		}

		// 0x2a0 = FUN_004074ff (los tipos 47 y 50: FUN_00407bf7, que con un edificio hace lo mismo): +0x32 |= 0x40, enlace 4 = la base, empuja
		// 3 y 0x16; el punto de entrada = el de la etapa final del modo 1 (0x4b78ae = (−198, −240)) girado por el rumbo 0 + el centro de la celda
		// (x, y + 2) de la base (+0x34/+0x35, también la de una unidad), con x + (giro − 1)·velocidad − 1 de la tabla; 0x3c4 con rumbo 0 y la
		// cima pasa a 0x1c (0x1c0)
		void AterrizarEn(object b)
		{
			if (Tipo is 47 or 50 && b is not Edificio)
			{
				AterrizarEnUnidad(b);
				return;
			}

			var c = b is Edificio e ? e.X | e.Y << 8 : p.CeldaDe(b);
			Banderas |= 0x400000;
			Trabajos.Enlazar(4, b);
			Trabajos.Empujar(3);
			Trabajos.Empujar(0x16);
			// FUN_0040519a con las constantes de 67,5° que calcula FUN_0040516d al arrancar (Trig.RotarPorRumbo)
			var (rx, ry) = Trig.RotarPorRumbo(0, Datos.VueloModos.PosX[1][18], Datos.VueloModos.PosY[1][18]);
			var x = (short)((c & 0xff) * 24 + 12 + rx + (GiroTabla - 1) * VelocidadTabla - 1);
			var y = (short)(((c >> 8 & 0xff) + 2) * 24 + 12 + ry);
			FijarPunto(x, y, 0);
			Trabajos.Reemplazar(0x1c);
		}

		// 0x2a0 de los tipos 47 y 50 = FUN_00407bf7 con una base unidad (el portaaviones): con menos de 8 a bordo (0x108 = FUN_004190b4) sube
		// su contador (0x100), enlace 4 = la base, +0x32 |= 0x40, empuja 3 y 0x16; el punto = el de la etapa final del modo 1 girado por el rumbo
		// 0 + el centro de su celda siguiente (+0x5c/+0x5d), con x + (giro − 1)·velocidad − 0xe e y + 1; 0x3c4 con rumbo 0 y la cima pasa a 0x1c.
		// Con 8 o más, nada.
		bool AterrizarEnUnidad(object b)
		{
			if (p.ABordo(b) >= 8)
				return false;
			p.ContadorBase(b, true);
			Trabajos.Enlazar(4, b);
			Banderas |= 0x400000;
			Trabajos.Empujar(3);
			Trabajos.Empujar(0x16);
			var (rx, ry) = Trig.RotarPorRumbo(0, Datos.VueloModos.PosX[1][18], Datos.VueloModos.PosY[1][18]);
			var s = p.SiguienteDe(b);
			var x = (short)((s & 0xff) * 24 + 12 + rx + (GiroTabla - 1) * VelocidadTabla - 0xe);
			var y = (short)((s >> 8 & 0xff) * 24 + 12 + 1 + ry);
			FijarPunto(x, y, 0);
			Trabajos.Reemplazar(0x1c);
			return true;
		}

		// la base del enlace 4 (0x1f4(4)): un edificio o una unidad (el portaaviones), cuyas palabras +0x20/+0x22 da la partida
		object BaseDeAterrizaje() => Trabajos.Enlace<object>(4);

		// 0x43c = FUN_00407624: sin base muere (0x244); con una unidad de base, su 0x100 (sube el contador); con rumbo 0, giro 1 y la pista
		// libre (0xf4(0x80) de la base: palabra +0x22) la ocupa (0xf8(0x80)), modo 1 (aterrizando) y saca
		void LlegarABase()
		{
			var b = BaseDeAterrizaje();
			if (b == null)
			{
				Morir();
				return;
			}

			if (b is not Edificio)
				p.ContadorBase(b, true);
			if (Rumbo != 0 || Giro != 1)
				return;
			var w = p.PalabrasBase(b);
			if (w.Tiene(0x80))
				return;
			w.Poner(0x80);
			p.FijarPalabrasBase(b, w);
			CambiarModo(1);
			Trabajos.Sacar();
		}

		// 0x440 = FUN_004076ad: sin base muere (0x244); ocupa la pista (0xf8(0x80)); con una unidad de base, su 0x100; al terminar el modo
		// (+0x30 &amp; 0x200000): &amp;= 0x87bfffff y se posa: en el aeródromo, el estacionado (Partida.Posar); en una unidad (el portaaviones),
		// entra a ella (Partida.EntrarEnPortaaviones)
		void Aterrizar()
		{
			var b = BaseDeAterrizaje();
			if (b == null)
			{
				Morir();
				return;
			}

			var w = p.PalabrasBase(b);
			w.Poner(0x80);
			p.FijarPalabrasBase(b, w);
			if (b is not Edificio)
				p.ContadorBase(b, true);
			if ((Banderas & 0x200000) == 0)
				return;
			Banderas &= 0x87bfffff;
			if (b is Edificio)
				p.Posar(this);
			else
				p.EntrarEnPortaaviones(this, b);
		}

		// 0x438 = FUN_004075d5: sin base, +0x32 &amp;= ~0x40 y se detiene (0x1ac); con ella (una unidad: su 0x100), la espera 0x394
		void EsperarBase()
		{
			var b = BaseDeAterrizaje();
			if (b == null)
			{
				Banderas &= ~0x400000u;
				Detener();
				return;
			}

			if (b is not Edificio)
				p.ContadorBase(b, true);
			Espera();
		}

		// 0x1a8 = FUN_004079fc: 0 ocio (0x398), 1 espera (0x394), 0x16 / 3 / 0x1c el aterrizaje; los demás trabajos, sin portar
		void Despacho()
		{
			switch (Trabajos.Actual)
			{
				case 0: Ocio(); break;
				case 1: Espera(); break;
				case 0x16: LlegarABase(); break;   // 0x43c
				case 3: Aterrizar(); break;         // 0x440
				case 0x1c: EsperarBase(); break;   // 0x438
				case 0x17: Duelo(); break;          // 0x420
				case 0x18: Pasada(); break;         // 0x434
				case 0x19: IrAAtacar(); break;      // 0x428
				case 8: Rafaga(); break;            // 0x424
				case 0x1b: Bombardear(); break;     // 0x42c
				case 2: AproximarBombardeo(); break;   // 0x430
				case 0x34: if (Tipo == 45) Explorar(); else IrAlPunto(); break;   // 0x2b4 = FUN_00406842 (45) / FUN_004067ed
				default: p.FronteraCombate++; break;
			}
		}

		// 0x398 = FUN_0040797a: sin volver ya (+0x32 &amp; 0x40): servicio (0x41c); buscar y atacar (0x418: el 45 no hace nada); si no, cuenta la variable 8 (250 si falta) y en 0 vuelve a su base (enlace 4).
		void Ocio()
		{
			if ((B32 & 0x40) != 0 || IrAServicio())
				return;
			if (Tipo != 45 && (Tipo is 51 or 52 ? AdquirirBombardero() : Adquirir()))
				return;

			var v = Trabajos.TryLeer(8, out var x) ? x : 0xfa;
			if ((short)v == 0)
			{
				if (Trabajos.Enlace<object>(4) is { } b)
					Volver(b);
			}
			else
				Trabajos.Fijar(8, v - 1);
		}
	}
}
