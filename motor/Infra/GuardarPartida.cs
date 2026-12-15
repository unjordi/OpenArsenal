using System.IO;
using System.Text;
using OpenArsenal.Motor.Archivos;

namespace OpenArsenal.Motor.Infra
{
	/// <summary>Escritor de escenario y partida del exe, simétrico al cargador (<see cref="Escenario.Leer(byte[])"/>).</summary>
	public static class GuardarPartida
	{
		/// <summary>Escritor de escenario y partida del exe (FUN_00432e95), simétrico al cargador FUN_00433008:
		/// versión (12 B), cabecera del mapa (FUN_00432d41), rejilla (FUN_00430fd6), jugador local (FUN_00402584), id siguiente (FUN_004025a2),
		/// investigación (FUN_004610cf), campamentos (FUN_004109aa), efectos (FUN_004464a2), edificios (FUN_0040e804), unidades por lista
		/// (FUN_0041b2d0), ids por celda (FUN_0045923f), misiles (FUN_00445a39), árboles (FUN_00472af2), diplomacia (FUN_004119b0) y el estado
		/// del azar (FUN_00471bfe). Devuelve el contenido sin empaquetar; el exe lo empaqueta al cerrar (FUN_004026c2 → FUN_004028c6).</summary>
		/// <param name="partida">null: la cabecera tal como se cargó. Si no, lo que FUN_00432e95 hace antes de escribir con su segundo
		/// argumento: escenario (false) pone el bit 8 del quinto byte de la cabecera (DAT_004ca120); partida (true) lo quita y, con
		/// <paramref name="autor"/> (el nombre del jugador DAT_004d4062, que el exe usa cuando DAT_004ca36c es 3), el cuarto texto pasa a
		/// ser ese nombre (hasta 29, FUN_00471a41) ofuscado sumando 'c' hasta su 0 (FUN_004719dc); lo que sigue al 0 queda.</param>
		// medido igual al exe (docs/diferenciales.tsv): FUN_00402593 (AdfObj: u16); FUN_004025b1 (AdfObj: u32 en dos de 2); FUN_004025d4 (AdfObj: u16 en dos de 1); FUN_00403871 (avión posado: +0x70…+0x72); FUN_0040e794 (edificio: +0x48, +0x49); FUN_00423111 (miembros de campamento y grupo); FUN_00458f22 (objeto base)
		public static byte[] Escribir(Escenario e, bool? partida = null, string autor = null)
		{
			var ms = new MemoryStream();
			var w = new BinaryWriter(ms);
			var cabecera = (byte[])e.Bytes24.Clone();
			var textos = (byte[])e.Textos.Clone();
			if (partida == false)
				cabecera[4] |= 8;
			else if (partida == true)
			{
				cabecera[4] &= 0xf7;
				if (autor != null)
				{
					var b = Encoding.Latin1.GetBytes(autor.Length > 29 ? autor[..29] : autor);
					var n = System.Array.IndexOf(b, (byte)0);
					if (n >= 0)
						b = b[..n];
					for (var i = 0; i < b.Length; i++)
						textos[90 + i] = (byte)(b[i] + 'c');
					textos[90 + b.Length] = 0;
				}
			}
			w.Write(e.Firma);
			w.Write(e.PunteroRejilla);
			w.Write((uint)e.Ancho);
			w.Write((uint)e.Alto);
			w.Write(cabecera);
			w.Write(textos);
			foreach (var c in e.Celda)
				w.Write(c);
			w.Write((byte)e.JugadorLocal);
			w.Write(e.SiguienteId);
			foreach (var x in e.Investigable)
				w.Write(x);
			foreach (var x in e.Investigado)
				w.Write(x);
			foreach (var j in e.Jugadores)
				Jugador(w, j);
			w.Write((ushort)e.Efectos.Length);
			foreach (var x in e.Efectos)
				w.Write(x);
			w.Write((ushort)e.Edificios.Count);
			foreach (var b in e.Edificios)
				Edificio(w, b);
			for (var lista = 0; lista < 4; lista++)   // FUN_0041b268 sobre tierra, vuelo, sumergidos y adentro: cuántos (u16) y cada uno con su tipo
			{
				var n = 0;
				foreach (var u in e.Unidades)
					if (u.Lista == lista)
						n++;
				w.Write((ushort)n);
				foreach (var u in e.Unidades)
					if (u.Lista == lista)
						Unidad(w, u);
			}

			foreach (var id in e.IdsObjeto)
				w.Write(id);
			w.Write((ushort)e.Misiles.Length);
			foreach (var x in e.Misiles)
				w.Write(x);
			w.Write((ushort)e.Arboles.Count);
			foreach (var a in e.Arboles)   // por árbol: FUN_00472202 (planta: +0x1c…+0x24) sobre FUN_0046f8d9 (posición y sprite: +0x10, +0x14) y la raíz FUN_00468e85
			{
				w.Write(a.Raiz);
				w.Write((ushort)a.Px);
				w.Write((ushort)a.Py);
				w.Write((ushort)a.Sprite);
				w.Write(a.Especie);
				w.Write(a.Etapa);
				w.Write(a.Cuadro);
				w.Write(a.B1f);
				w.Write(a.Vaiven);
				w.Write(a.Espera);
				w.Write(a.Celda);
			}

			w.Write(e.Diplomacia);
			w.Write(e.Azar);
			return ms.ToArray();
		}

		// char[n] del exe: los bytes leídos si los hay (conservan lo que sigue al 0); si no, la cadena rellena con ceros
		static void Cadena(BinaryWriter w, byte[] crudo, string s, int n)
		{
			if (crudo != null && Encoding.Latin1.GetString(crudo).Split('\0')[0] == s)
			{
				w.Write(crudo);
				return;
			}

			var b = new byte[n];
			Encoding.Latin1.GetBytes(s, 0, System.Math.Min(s.Length, n), b, 0);
			w.Write(b);
		}

		// FUN_0045c7a2: la ruta (lista de celdas): cuántas en u16 y cada celda en u16
		static void Ruta(BinaryWriter w, System.Collections.Generic.List<ushort> ruta)
		{
			w.Write((ushort)ruta.Count);
			foreach (var c in ruta)
				w.Write(c);
		}

		// FUN_004109aa: registro de cada campamento
		static void Jugador(BinaryWriter w, Jugador j)
		{
			w.Write(j.Presente);
			w.Write(j.Cpu);
			w.Write(j.Color);
			w.Write(j.Nacion);
			w.Write(j.Comandante);
			w.Write(j.BaseNombres);
			Cadena(w, j.NacionalidadCruda, j.Nacionalidad, 15);
			Cadena(w, j.NombreCrudo, j.Nombre, 20);
			w.Write(j.Finanzas);
			w.Write(j.Metal);
			w.Write(j.Combustible);
			w.Write(j.R38);
			w.Write(j.B3c);
			w.Write(j.B40);
			w.Write(j.B48);
			w.Write(j.Banderas);
			w.Write(j.B50);
			Cadena(w, j.CiudadCruda, j.Ciudad, 18);
			w.Write(j.CiudadPos);
			w.Write(j.CiudadPos2);
			w.Write((ushort)j.Plan.Count);
			foreach (var (t, v, p) in j.Plan)
			{
				w.Write(t);
				w.Write(v);
				w.Write(p);
			}

			w.Write((ushort)j.Lista2.Count);
			foreach (var (a, b) in j.Lista2)
			{
				w.Write(a);
				w.Write(b);
			}
		}

		// raíz FUN_00468ec6 + posición FUN_0046f902 + FUN_00458fd3 (listas del objeto: GuardadoObjeto)
		static void Base(BinaryWriter w, Objeto o)
		{
			w.Write(o.Raiz);
			w.Write((ushort)o.Px);
			w.Write((ushort)o.Py);
			w.Write((ushort)o.Sprite);
			w.Write((byte)o.Dueno);
			w.Write((byte)o.DuenoOriginal);
			w.Write((byte)o.NivelOf);
			w.Write(o.Palabra20);
			w.Write(o.Palabra22);
			w.Write((ushort)o.XpOf);
			w.Write((ushort)o.Vida);
			w.Write((ushort)o.Nombre);
			w.Write(o.Id);
			w.Write(o.Banderas);
			w.Write((ushort)(o.X | o.Y << 8));
			// el exe da de alta al cargar cada variable y cada enlace al frente (vslots 0x1dc/0x1fc) y los escribe desde la cabeza
			// (FUN_00458de8/FUN_00458e77): salen en orden inverso al del archivo que se cargó
			var e = new EscrituraDeBinario(w);
			GuardadoObjeto.EscribirTrabajos(e, o.Trabajos);
			GuardadoObjeto.EscribirVariables(e, System.Linq.Enumerable.ToList(System.Linq.Enumerable.Reverse(o.Variables)));
			GuardadoObjeto.EscribirEnlaces(e, System.Linq.Enumerable.ToList(System.Linq.Enumerable.Reverse(o.Enlaces)));
		}

		// FUN_0040e804: edificio, campamento (13) o grupo de la IA (14)
		static void Edificio(BinaryWriter w, Edificio e)
		{
			w.Write((byte)e.Tipo);
			Base(w, e);
			w.Write((byte)e.B48);
			w.Write((byte)e.B49);
			if (e.Tipo == 3 || e.Tipo == 5 || e.Tipo == 10)
				w.Write((byte)e.Extra.Value);
			if (e.Tipo == 13 || e.Tipo == 14)
			{
				w.Write((uint)e.Miembros.Count);
				foreach (var m in e.Miembros)
					w.Write(m);
			}

			if (e.Tipo == 14)   // la 0xc del grupo = FUN_00426918: la base y la lista de miembros (FUN_004231c4), el cupo, los 7 puntos, +0x86 y la ruta
			{
				w.Write(e.Cupo);
				foreach (var c in e.Reunion)
					w.Write(c);
				w.Write(e.Fuerza86);
				Ruta(w, e.Ruta);
			}
		}

		// FUN_0041b2d0: base de unidad (FUN_0041b1be) + lo propio de su clase
		static void Unidad(BinaryWriter w, Unidad u)
		{
			w.Write((byte)u.Tipo);
			Base(w, u);
			w.Write(u.U48);
			w.Write(u.U4a);
			w.Write(u.B4c);   // FUN_0041b110: la base del objeto y +0x4c…+0x51
			w.Write((ushort)u.Combustible);
			w.Write(u.U54);
			w.Write((ushort)u.XpDef);
			w.Write(u.U58);
			if (u.Tipo >= 39 && u.Tipo <= 43)
				return;
			if (u.Tipo >= 45 && u.Tipo <= 53)
			{
				w.Write(u.Vuelo);   // FUN_004053a4: +0x5c…+0x68 (4 × u32) y +0x6c…+0x73, +0x74
				w.Write(u.Vuelo74);
				return;
			}

			// vehículo FUN_0042c246 (+0x5c…+0x66, +0x68, +0x69, la ruta FUN_0045c7a2); lo propio de la clase, en Propio: transporte
			// FUN_00466a31 (+0x70), submarino FUN_0046fdd6 (+0x70, +0x72), barcos de guerra FUN_00467913 (+0x70…+0x75) y FUN_00467d00 (+0x78),
			// torreta FUN_00470ff5 (+0x70, +0x71) y súper tanque FUN_004711e0 (FUN_00470ff5 y +0x74, u16)
			foreach (var v in u.Vehiculo)
				w.Write(v);
			w.Write(u.B68);
			w.Write(u.B69);
			Ruta(w, u.Ruta);
			w.Write(u.Propio);
		}
	}
}
