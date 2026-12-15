using System.Collections.Generic;

namespace OpenArsenal.Motor
{
	/// <summary>Canal de sonidos del Motor: lo que el exe manda al mezclador (FUN_0047b19e, FUN_0046b1ca, FUN_0046b1e6) en el punto y con la
	/// condición en que lo manda, y el estado de juego que esas voces tocan (el enfriamiento DAT_004c8e7a y el rand() del CRT).</summary>
	public sealed partial class Partida
	{
		/// <summary>Un sonido pedido en este tick. <c>Clase</c>: 0 = sonido en un lugar (FUN_0047b19e: <c>Id</c> del banco, <c>Lugar</c> = la
		/// palabra celda (x | y &lt;&lt; 8) o píxel del exe, <c>Extra</c> = su tercer argumento); 3 = un sonido pedido directo al mezclador con el estéreo de su lugar (FUN_0046b1ca con un id de sonido: el fuego); 1 = voz de una unidad (vslot 0x27c =
		/// FUN_00418d48, FUN_0046b1ca) y 2 = acuse de orden (vslot 0x280 = FUN_00418dcc, FUN_0046b1e6): <c>Clip</c> el nombre del clip de
		/// speech.eng que salió del conjunto, <c>Lugar</c> la celda de quien habla y <c>Espera</c> el enfriamiento que el exe le pasa al
		/// mezclador.</summary>
		public readonly record struct Sonido(int Clase, int Id, string Clip, int Lugar, int Extra, int Espera);

		/// <summary>Los sonidos pedidos en este tick, en orden (los reproduce la presentación; el volumen estéreo de cada uno sale de su lugar
		/// y de la vista: FUN_0047b05d).</summary>
		public readonly List<Sonido> SonidosDelTick = new();

		/// <summary>DAT_004c8e7a: el enfriamiento global de las voces (−2 por tick en FUN_0041c084; +15 por cada voz que el mezclador acepta).</summary>
		public int EnfriamientoVoz;

		/// <summary>FUN_0047affc: la cercanía (100 = en el centro de la vista) de una celda a la vista del jugador local. NOTA DEL REMAKE: el
		/// Motor no tiene vista; sin esta función vale 0 (como el exe con DAT_004d6700 &lt; 2), y la presentación pone la suya.</summary>
		public System.Func<int, int> CercaniaVista;

		/// <summary>La misma cercanía para los avisos que se callan a la vista (<see cref="AvisarCerca"/>); sin ella, <see cref="CercaniaVista"/>.</summary>
		public System.Func<int, int> CercaniaAvisos;

		/// <summary>Si el mezclador (FUN_0046b0c1) acepta el sonido: la presentación lo decide con sus canales y el volumen de su lugar; el
		/// exe sube el enfriamiento solo con las voces que acepta. Sin función, siempre.</summary>
		public System.Func<Sonido, bool> AceptaSonido;

		/// <summary>Un clip al azar del conjunto (FUN_00454340 con 1: rand() del CRT = FUN_00471bd9, que con menos de 2 no sortea) y su id;
		/// null si no hay conjunto o está vacío (FUN_004542d8).</summary>
		string ClipDeConjunto(string[] conjunto) => conjunto == null || conjunto.Length == 0 ? null : conjunto[Crt.Siguiente(conjunto.Length)];

		/// <summary>FUN_0046b1ca(id, estéreo del lugar, 0, 0x1c) con un id de sonido (no de voz): el fuego de un edificio (Clase 3).</summary>
		void SonarFuego(int id, int lugar) => SonidosDelTick.Add(new Sonido(3, id, null, lugar, 0x1c, 0));

		/// <summary>FUN_0047b19e(id, lugar, extra): un sonido en un lugar.</summary>
		public void SonarEn(int id, int lugar, int extra = 0) => SonidosDelTick.Add(new Sonido(0, id, null, lugar, extra, 0));

		/// <summary>FUN_00418d48 (vslot 0x27c): la voz de una unidad. Solo de una unidad del jugador local, con el enfriamiento por debajo
		/// de 0x2e, la cercanía de su celda al menos el umbral y el conjunto no vacío: un clip al azar suena con el enfriamiento como espera
		/// y, si el mezclador lo acepta, el enfriamiento sube 15.</summary>
		public void Decir(int dueno, int celda, int umbral, string[] conjunto)
		{
			if (dueno != Local || EnfriamientoVoz >= 0x2e)
				return;
			if (umbral > (CercaniaVista?.Invoke(celda) ?? 0))
				return;
			var clip = ClipDeConjunto(conjunto);
			if (clip == null)
				return;
			Hablar(new Sonido(1, 0, clip, celda, 0, EnfriamientoVoz));
		}

		/// <summary>El sonido del arma tras lanzarla (tabla de armas +0xe: 0x4bc3d0 + arma·0x1e), en la celda de quien dispara.</summary>
		internal void SonidoArma(int arma, int celda) => SonarEn(Datos.Armas.Registro[arma][0xe], celda);

		/// <summary>El sonido del impacto de un proyectil (tabla de armas +0x10: 0x4bc3d2 + arma·0x1e) en la celda de su punto (FUN_0047adf4).</summary>
		void SonidoImpacto(Disparo d) =>
			SonarEn(Datos.Armas.Registro[d.Arma][0x10], ((short)d.P.X / 0x18 & 0xff) | ((short)d.P.Y / 0x18 & 0xff) << 8);

		/// <summary>vslot 0x27c de quien habla (el golpe: la víctima con 10, el atacante que mata con 0x4b).</summary>
		void VozDe(Unidades.IAtacante a, int umbral, string[] conjunto) => Decir(a.Dueno, a.CeldaAtacante, umbral, conjunto);

		/// <summary>FUN_00418dcc (vslot 0x280), la parte de la voz: de una unidad del jugador local sin +0x30 &amp; 0x4000 (con él es el aviso
		/// 0x367, <see cref="AcuseDeOrden"/>), con el enfriamiento ≤ 0x2d: n = 0 el conjunto de mover, n = 1 el de atacar (otro n, nada); un
		/// clip al azar suena con el enfriamiento como espera y el mismo +15.</summary>
		void AcuseVoz(int celda, int n, string[] mover, string[] atacar)
		{
			if (EnfriamientoVoz >= 0x2e)
				return;
			var clip = ClipDeConjunto(n == 0 ? mover : n == 1 ? atacar : null);
			if (clip == null)
				return;
			Hablar(new Sonido(2, 0, clip, celda, 0, EnfriamientoVoz));
		}

		void Hablar(Sonido s)
		{
			SonidosDelTick.Add(s);
			if (AceptaSonido?.Invoke(s) ?? true)
				EnfriamientoVoz += 0xf;
		}
	}
}
