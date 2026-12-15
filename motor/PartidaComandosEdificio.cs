using System.Linq;
namespace OpenArsenal.Motor
{
	public sealed partial class Partida
	{
		/// <summary>Vslot 0x2e0 del edificio (el acuse: sonido del encargo o de la investigación): lo pone la presentación.</summary>
		public System.Action<Unidades.Edificio> AcuseDeEdificio = _ => { };
		/// <summary>Vslot 0x198 del edificio (rearma su recuadro): lo pone la presentación.</summary>
		public System.Action<Unidades.Edificio> RearmarEdificio = _ => { };

		/// <summary>Receptor del comando de red 2 (FUN_00456abf): +0x48 = el tipo, y luego el acuse (0x2e0) y el rearme del recuadro (0x198).</summary>
		public void OrdenEncargo(Unidades.Edificio e, int tipo)
		{
			e.Encargo = (byte)tipo;
			AcuseDeEdificio(e);
			RearmarEdificio(e);
		}

		/// <summary>FUN_00422401 del recuento (los grupos de control del jugador, en la interfaz): la llama el recuento tras la cola de
		/// diplomacia.</summary>
		public System.Action RecuentoGruposDeControl;

		/// <summary>FUN_0043121b sobre las celdas +0x34 de dos objetos.</summary>
		public int DistanciaEntre(object a, object b)
		{
			int ca = CeldaDe(a), cb = CeldaDe(b);
			return Mundo.Distancia(ca & 0xff, ca >> 8 & 0xff, cb & 0xff, cb >> 8 & 0xff);
		}

		/// <summary>Comandos 10 (FUN_004223c0) por recibir: [objeto, poner].</summary>
		public readonly System.Collections.Generic.List<(object Objeto, bool Poner)> GuiasPendientes = new();

		/// <summary>FUN_004223c0: manda el comando 10; la sesión local lo recibe al empezar el ciclo siguiente.</summary>
		public void EnviarGuia(object o, bool poner) => GuiasPendientes.Add((o, poner));

		/// <summary>FUN_0044ded1 (receptor del comando 10) sobre cada pendiente, en orden: +0x31 |= 0x20 o &amp;= ~0x20 del objeto.</summary>
		public void RecibirGuias()
		{
			if (GuiasPendientes.Count == 0)
				return;
			var l = GuiasPendientes.ToArray();
			GuiasPendientes.Clear();
			foreach (var (o, poner) in l)
				Mod30(o, poner ? ~0 : ~0x2000, poner ? 0x2000 : 0);
		}

		/// <summary>Receptor del comando de red 3 (FUN_00456b32): +0x49 = la cantidad y el rearme del recuadro (0x198).</summary>
		public void OrdenCantidad(Unidades.Edificio e, int cantidad)
		{
			e.Cantidad = (byte)cantidad;
			RearmarEdificio(e);
		}

		/// <summary>Receptor del comando de red 5 (FUN_0044df0d) sobre un edificio: su vslot 0x244 con 1 (la destrucción con explosión).</summary>
		public void OrdenDestruir(Unidades.Edificio e) => Destruir(e, true);

		/// <summary>Receptor del comando de red 5 (FUN_0044df0d) sobre un objeto de la rejilla: su vslot 0x244 con 1 (edificio o grupo: la destrucción
		/// con explosión; unidad: su muerte con explosión). Los ids del archivo se repiten, por eso la orden lleva el objeto y no su id.</summary>
		public void OrdenDestruirOcupante(Unidades.IOcupante o)
		{
			if (o is Unidades.Quieto q)
			{
				if (Edificios.FirstOrDefault(b => b.Objeto == q) is { } e)
					Destruir(e, true);
				else if (q.EsUnidad && q.Tipo is >= 39 and <= 43)
					MuereArmaMontada(q, true);
				else if (CuerpoDe(q) is { } u)
					MorirSegunTipo(u);
			}
			else if (o is Unidades.Movil m && Unidades.FirstOrDefault(x => x.Movil == m) is { } v)
				MorirSegunTipo(v);
		}

		// 0x244(1) de la unidad: defensa montada FUN_00416a1e (la base recupera sus celdas), sumergido FUN_00470a39, el resto la de tierra
		void MorirSegunTipo(Unidades.Unidad u)
		{
			if (u.Tipo is >= 39 and <= 43)
				MuereArmaMontada(u, true);
			else if (u.Tipo == 44)
				MorirSumergido(u, true);
			else
				Morir(u, true);
		}

		/// <summary>FUN_004258fa: el grupo (punto de reunión) del edificio en la lista del jugador local, o nada.</summary>
		public uint? GrupoDeReunion(Unidades.Edificio b) => GrupoDe(b.Dueno, b) is { } g ? g.Id : null;

		/// <summary>La tecnología <paramref name="tema"/> la puede investigar este HQ (FUN_0046202a).</summary>
		public bool PuedeInvestigar(Unidades.Edificio hq, int tema) => OpenArsenal.Motor.Unidades.Investigacion.PuedeInvestigar(hq, tema, this);

		/// <summary>El campamento del dueño ya tiene la tecnología (DAT_004d40f8 + dueño·0x10).</summary>
		public bool Investigado(int dueno, int tema) => dueno < 8 && (((OpenArsenal.Motor.Unidades.IPartidaInvestigacion)this).InvestigadoDe(dueno) >> tema & 1) != 0;
	}
}
