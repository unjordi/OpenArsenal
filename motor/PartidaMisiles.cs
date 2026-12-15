using OpenArsenal.Motor.Archivos;
using OpenArsenal.Motor.Unidades;
using Unidad = OpenArsenal.Motor.Unidades.Unidad;

namespace OpenArsenal.Motor
{
	// MISILES EN VUELO del archivo (FUN_00445a89 → FUN_00445920, 51 B c/u) y su escritura (FUN_00445a39 → FUN_00445811): raíz (0–7; el 4.º = capa),
	// px, py, sprite (8, 10, 12: u16), arma (14, +0x1c), 15 (+0x1d), rumbo, velocidad, espera de la aceleración, cuadro, 20 (+0x22), escalón
	// (i8), estela (22–24: 3 × i8), restante (25), total (27), espera (29, +0x2c), sprite 2 (31), error (33), altura (35), amplitud (37), altura
	// del arco (39) (i16), ax (41) y ay (43) (u16), sx, sy (45, 46: i8) y el id del atacante, o del blanco regado (47).
	public sealed partial class Partida
	{
		// Con `misilesDelArchivo` (encendido por omisión) la partida corre los misiles en vuelo que trae el archivo, como el exe. Apagado, un arnés
		// que no los siembre arranca sin ellos.
		void CargarMisiles(Escenario esc)
		{
			foreach (var b in esc.Misiles ?? System.Array.Empty<byte[]>())
			{
				short S(int i) => (short)(b[i] | b[i + 1] << 8);
				var arma = b[14];
				var v = new int[]
				{
					S(8), S(10), S(12), S(31), b[16], b[17], b[18], b[19], (sbyte)b[21], (sbyte)b[22], (sbyte)b[23], (sbyte)b[24],
					S(25), S(27), S(33), S(35), S(37), S(39), (ushort)S(41), (ushort)S(43), (sbyte)b[45], (sbyte)b[46], b[3], 0,
				};
				var id = System.BitConverter.ToUInt32(b, 47);
				var d = new Disparo
				{
					P = Logica.Unidades.Proyectil.Importar(Datos.Armas.Proyectil(arma), v, Mundo.Ancho * 24, Mundo.Alto * 24), Arma = arma,
					Espera = S(29), Raiz = b[..8], B1d = b[15], B22 = b[20], IdAtacante = id,
				};
				if (id != 0)
				{
					var o = PorId(id);
					if (arma == 0x2d && (o as Unidades.Edificio ?? (o is Quieto { EsUnidad: false } qe ? ObjetoDeRejilla(qe) as Unidades.Edificio : null)) is { } ed)
						d.Regado = ed;
					else if (o is Avion av)
						d.AtacanteAvion = av;
					else
						d.Atacante = UnidadDe(o) ?? (o is Quieto { EsUnidad: true } q ? CuerpoDe(q) : null);
				}

				Proyectiles.Add(d);
			}
		}

		/// <summary>Los 51 B de un proyectil en vuelo como los escribe el exe (FUN_00445811).</summary>
		static byte[] EscribirMisil(Disparo d)
		{
			var b = new byte[51];
			var v = d.P.Exportar();   // X, Y, Sprite, Sprite2, Rumbo, Vel, EsperaAcel, Cuadro, Escalon, EstelaX, EstelaY, EstelaZ, Restante, Total, Err, Alt, Amplitud, Altura, Ax, Ay, Sx, Sy, Capa, Dato
			var raiz = d.Raiz ?? new byte[] { (byte)Datos.Clases.CodigoMisil, (byte)(Datos.Clases.CodigoMisil >> 8), 0, 0, 0, 0, 0, 0 };
			System.Array.Copy(raiz, b, 8);
			b[3] = (byte)v[22];
			void U16(int o, int x)
			{
				b[o] = (byte)x;
				b[o + 1] = (byte)(x >> 8);
			}

			U16(8, v[0]);
			U16(10, v[1]);
			U16(12, v[2]);
			b[14] = (byte)d.Arma;
			b[15] = d.Raiz != null ? d.B1d : (byte)(d.Regado?.Dueno ?? d.Atacante?.Dueno ?? d.AtacanteAvion?.Dueno ?? 0);   // +0x1d de uno nuevo: el dueño de su atacante
			(b[16], b[17], b[18], b[19], b[20], b[21]) = ((byte)v[4], (byte)v[5], (byte)v[6], (byte)v[7], d.B22, (byte)v[8]);
			(b[22], b[23], b[24]) = ((byte)v[9], (byte)v[10], (byte)v[11]);
			U16(25, v[12]);
			U16(27, v[13]);
			U16(29, d.Espera);
			U16(31, v[3]);
			U16(33, v[14]);
			U16(35, v[15]);
			U16(37, v[16]);
			U16(39, v[17]);
			U16(41, v[18]);
			U16(43, v[19]);
			(b[45], b[46]) = ((byte)v[20], (byte)v[21]);
			System.BitConverter.GetBytes(d.Regado?.Id ?? d.Atacante?.Id ?? d.AtacanteAvion?.Id ?? d.IdAtacante).CopyTo(b, 47);
			return b;
		}
	}
}
