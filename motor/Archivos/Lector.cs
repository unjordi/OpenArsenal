using System;
using System.Text;

namespace OpenArsenal.Motor.Archivos
{
	// Lectura secuencial little-endian de un archivo del juego (escenario .agf / partida .gam).
	public sealed class Lector
	{
		readonly byte[] d;
		public int Pos { get; set; }

		public Lector(byte[] datos, int pos = 0)
		{
			d = datos;
			Pos = pos;
		}

		public int Largo => d.Length;
		public byte U8() => d[Pos++];
		public ushort U16() { var v = BitConverter.ToUInt16(d, Pos); Pos += 2; return v; }
		public uint U32() { var v = BitConverter.ToUInt32(d, Pos); Pos += 4; return v; }
		public ulong U64() { var v = BitConverter.ToUInt64(d, Pos); Pos += 8; return v; }
		public byte[] Bytes(int n) { var v = new byte[n]; Array.Copy(d, Pos, v, 0, n); Pos += n; return v; }
		public void Saltar(int n) => Pos += n;

		// cadena de largo fijo, cortada en el primer 0 (latin-1)
		public string Cadena(int n)
		{
			var b = Bytes(n);
			var fin = Array.IndexOf(b, (byte)0);
			return Encoding.Latin1.GetString(b, 0, fin < 0 ? n : fin);
		}
	}
}
