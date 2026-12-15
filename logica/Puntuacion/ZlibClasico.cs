using System;
using System.IO;

namespace OpenArsenal.Logica.Puntuacion
{
	// COMPRESOR zlib CLÁSICO (deflate.c + trees.c de zlib 1.2.x), nivel 6, ventana 15, memLevel 8, estrategia por omisión, de una sola
	// llamada con Z_FINISH: el que reproduce byte a byte los .apf del original. La libz del sistema no sirve: en Linux .NET usa la de la
	// distribución y zlib-ng (CachyOS) comprime distinto. Entrada de hasta 64 KB (la ventana nunca se desliza; un perfil mide < 1 KB).
	public static class ZlibClasico
	{
		const int MinMatch = 3, MaxMatch = 258, WSize = 1 << 15, WMask = WSize - 1, MinLookahead = MaxMatch + MinMatch + 1;
		const int MaxDist = WSize - MinLookahead, HashBits = 15, HashSize = 1 << HashBits, HashMask = HashSize - 1;
		const int HashShift = (HashBits + MinMatch - 1) / MinMatch, TooFar = 4096;
		const int GoodLength = 8, MaxLazy = 16, NiceLength = 128, MaxChain = 128;   // nivel 6 (configuration_table)
		const int LitBufSize = 1 << (8 + 6);
		const int LengthCodes = 29, Literals = 256, LCodes = Literals + 1 + LengthCodes, DCodes = 30, BlCodes = 19;
		const int HeapSize = 2 * LCodes + 1, MaxBits = 15, MaxBlBits = 7, EndBlock = 256, Rep3_6 = 16, RepZ3_10 = 17, RepZ11_138 = 18;

		static readonly int[] ExtraLBits = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 };
		static readonly int[] ExtraDBits = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 };
		static readonly int[] ExtraBlBits = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 3, 7 };
		static readonly int[] BlOrder = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };
		static readonly byte[] DistCode = new byte[512], LengthCode = new byte[MaxMatch - MinMatch + 1];
		static readonly int[] BaseLength = new int[LengthCodes], BaseDist = new int[DCodes];
		// árboles: fc = Freq/Code, dl = Dad/Len (las uniones de ct_data)
		static readonly int[] StaticLFc = new int[LCodes + 2], StaticLDl = new int[LCodes + 2], StaticDFc = new int[DCodes], StaticDDl = new int[DCodes];

		static ZlibClasico()   // tr_static_init
		{
			int length = 0, code;
			for (code = 0; code < LengthCodes - 1; code++)
			{
				BaseLength[code] = length;
				for (var n = 0; n < 1 << ExtraLBits[code]; n++)
					LengthCode[length++] = (byte)code;
			}

			LengthCode[length - 1] = (byte)code;
			var dist = 0;
			for (code = 0; code < 16; code++)
			{
				BaseDist[code] = dist;
				for (var n = 0; n < 1 << ExtraDBits[code]; n++)
					DistCode[dist++] = (byte)code;
			}

			dist >>= 7;
			for (; code < DCodes; code++)
			{
				BaseDist[code] = dist << 7;
				for (var n = 0; n < 1 << (ExtraDBits[code] - 7); n++)
					DistCode[256 + dist++] = (byte)code;
			}

			var blCount = new int[MaxBits + 1];
			for (var n = 0; n <= 287; n++)
			{
				StaticLDl[n] = n <= 143 ? 8 : n <= 255 ? 9 : n <= 279 ? 7 : 8;
				blCount[StaticLDl[n]]++;
			}

			GenCodes(StaticLFc, StaticLDl, LCodes + 1, blCount);
			for (var n = 0; n < DCodes; n++)
			{
				StaticDDl[n] = 5;
				StaticDFc[n] = BiReverse(n, 5);
			}
		}

		static int BiReverse(int code, int len)
		{
			var res = 0;
			do
			{
				res |= code & 1;
				code >>= 1;
				res <<= 1;
			} while (--len > 0);
			return res >> 1;
		}

		static void GenCodes(int[] fc, int[] dl, int maxCode, int[] blCount)
		{
			var next = new int[MaxBits + 1];
			var code = 0;
			for (var bits = 1; bits <= MaxBits; bits++)
				next[bits] = code = (code + blCount[bits - 1]) << 1;
			for (var n = 0; n <= maxCode; n++)
			{
				var len = dl[n];
				if (len != 0)
					fc[n] = BiReverse(next[len]++, len);
			}
		}

		static int DCode(int dist) => dist < 256 ? DistCode[dist] : DistCode[256 + (dist >> 7)];

		/// <summary>compress2(nivel 6): cabecera 0x78 0x9c, deflate y adler32.</summary>
		public static byte[] Comprimir(byte[] datos)
		{
			if (datos.Length > 2 * WSize - MinLookahead)
				throw new ArgumentException("ZlibClasico: entrada de más de 64 KB");
			var e = new Estado(datos);
			e.Deflate();
			var o = new MemoryStream();
			o.WriteByte(0x78);
			o.WriteByte(0x9c);
			var z = e.Salida.ToArray();
			o.Write(z, 0, z.Length);
			uint a = 1, b = 0;
			foreach (var x in datos)
			{
				a = (a + x) % 65521;
				b = (b + a) % 65521;
			}

			var ad = b << 16 | a;
			o.WriteByte((byte)(ad >> 24));
			o.WriteByte((byte)(ad >> 16));
			o.WriteByte((byte)(ad >> 8));
			o.WriteByte((byte)ad);
			return o.ToArray();
		}

		sealed class Arbol
		{
			public readonly int[] Fc, Dl;
			public readonly int[] SFc, SDl, Extra;
			public readonly int Base, Elems, MaxLength;
			public int MaxCode;

			public Arbol(int tam, int[] sfc, int[] sdl, int[] extra, int @base, int elems, int maxLength)
			{
				(Fc, Dl, SFc, SDl, Extra, Base, Elems, MaxLength) = (new int[tam], new int[tam], sfc, sdl, extra, @base, elems, maxLength);
			}
		}

		sealed class Estado
		{
			readonly byte[] window = new byte[2 * WSize];
			readonly int[] head = new int[HashSize], prev = new int[WSize];
			int insH, strstart, lookahead, matchLength, prevLength, matchStart, prevMatch, blockStart;
			bool matchAvailable;
			readonly int total;

			readonly Arbol l, d, bl;
			readonly int[] heap = new int[HeapSize], depth = new int[HeapSize], blCount = new int[MaxBits + 1];
			int heapLen, heapMax;
			long optLen, staticLen;
			readonly int[] symDist = new int[LitBufSize], symLc = new int[LitBufSize];
			int symNext;
			public readonly MemoryStream Salida = new();
			uint biBuf;
			int biValid;

			public Estado(byte[] datos)
			{
				Array.Copy(datos, window, datos.Length);
				total = datos.Length;
				l = new Arbol(HeapSize, StaticLFc, StaticLDl, ExtraLBits, Literals + 1, LCodes, MaxBits);
				d = new Arbol(2 * DCodes + 1, StaticDFc, StaticDDl, ExtraDBits, 0, DCodes, MaxBits);
				bl = new Arbol(2 * BlCodes + 1, null, null, ExtraBlBits, 0, BlCodes, MaxBlBits);
				InitBlock();
			}

			void UpdateHash(int c) => insH = ((insH << HashShift) ^ c) & HashMask;

			int InsertString(int str)
			{
				UpdateHash(window[str + MinMatch - 1]);
				var h = prev[str & WMask] = head[insH];
				head[insH] = str;
				return h;
			}

			public void Deflate()
			{
				// fill_window con toda la entrada
				lookahead = total;
				if (lookahead >= MinMatch)
				{
					insH = window[0];
					UpdateHash(window[1]);
				}

				matchLength = prevLength = MinMatch - 1;
				for (;;)
				{
					if (lookahead == 0)
						break;
					var hashHead = 0;
					if (lookahead >= MinMatch)
						hashHead = InsertString(strstart);
					prevLength = matchLength;
					prevMatch = matchStart;
					matchLength = MinMatch - 1;
					if (hashHead != 0 && prevLength < MaxLazy && strstart - hashHead <= MaxDist)
					{
						matchLength = LongestMatch(hashHead);
						if (matchLength <= 5 && matchLength == MinMatch && strstart - matchStart > TooFar)
							matchLength = MinMatch - 1;
					}

					if (prevLength >= MinMatch && matchLength <= prevLength)
					{
						var maxInsert = strstart + lookahead - MinMatch;
						var flush = Tally(strstart - 1 - prevMatch, prevLength - MinMatch);
						lookahead -= prevLength - 1;
						prevLength -= 2;
						do
						{
							if (++strstart <= maxInsert)
								InsertString(strstart);
						} while (--prevLength != 0);
						matchAvailable = false;
						matchLength = MinMatch - 1;
						strstart++;
						if (flush)
							FlushBlock(false);
					}
					else if (matchAvailable)
					{
						if (Tally(0, window[strstart - 1]))
							FlushBlock(false);
						strstart++;
						lookahead--;
					}
					else
					{
						matchAvailable = true;
						strstart++;
						lookahead--;
					}
				}

				if (matchAvailable)
				{
					Tally(0, window[strstart - 1]);
					matchAvailable = false;
				}

				FlushBlock(true);
			}

			int LongestMatch(int curMatch)
			{
				var chain = MaxChain;
				var scan = strstart;
				var bestLen = prevLength;
				var nice = NiceLength;
				var limit = strstart > MaxDist ? strstart - MaxDist : 0;
				var strend = strstart + MaxMatch;
				var scanEnd1 = window[scan + bestLen - 1];
				var scanEnd = window[scan + bestLen];
				if (prevLength >= GoodLength)
					chain >>= 2;
				if (nice > lookahead)
					nice = lookahead;
				do
				{
					var match = curMatch;
					if (window[match + bestLen] != scanEnd || window[match + bestLen - 1] != scanEnd1 || window[match] != window[scan]
						|| window[match + 1] != window[scan + 1])
						continue;
					var s = scan + 2;
					var m = match + 2;
					while (s < strend && window[s] == window[m])
					{
						s++;
						m++;
					}

					var len = MaxMatch - (strend - s);
					if (len > bestLen)
					{
						matchStart = curMatch;
						bestLen = len;
						if (len >= nice)
							break;
						scanEnd1 = window[scan + bestLen - 1];
						scanEnd = window[scan + bestLen];
					}
				} while ((curMatch = prev[curMatch & WMask]) > limit && --chain != 0);

				return bestLen <= lookahead ? bestLen : lookahead;
			}

			bool Tally(int dist, int lc)
			{
				symDist[symNext] = dist;
				symLc[symNext] = lc;
				symNext++;
				if (dist == 0)
					l.Fc[lc]++;
				else
				{
					dist--;
					l.Fc[LengthCode[lc] + Literals + 1]++;
					d.Fc[DCode(dist)]++;
				}

				return symNext == LitBufSize - 1;
			}

			void InitBlock()
			{
				Array.Clear(l.Fc, 0, LCodes);
				Array.Clear(d.Fc, 0, DCodes);
				Array.Clear(bl.Fc, 0, BlCodes);
				l.Fc[EndBlock] = 1;
				optLen = staticLen = 0;
				symNext = 0;
			}

			void FlushBlock(bool last)
			{
				var storedLen = strstart - blockStart;
				BuildTree(l);
				BuildTree(d);
				var maxBlIndex = BuildBlTree();
				var optLenB = (optLen + 3 + 7) >> 3;
				var staticLenB = (staticLen + 3 + 7) >> 3;
				if (staticLenB <= optLenB)
					optLenB = staticLenB;
				if (storedLen + 4 <= optLenB)
				{
					SendBits(last ? 1 : 0, 3);
					BiWindup();
					PutShort(storedLen);
					PutShort(~storedLen & 0xffff);
					Salida.Write(window, blockStart, storedLen);
				}
				else if (staticLenB == optLenB)
				{
					SendBits((1 << 1) + (last ? 1 : 0), 3);
					CompressBlock(StaticLFc, StaticLDl, StaticDFc, StaticDDl);
				}
				else
				{
					SendBits((2 << 1) + (last ? 1 : 0), 3);
					SendAllTrees(l.MaxCode + 1, d.MaxCode + 1, maxBlIndex + 1);
					CompressBlock(l.Fc, l.Dl, d.Fc, d.Dl);
				}

				InitBlock();
				if (last)
					BiWindup();
				blockStart = strstart;
			}

			bool Smaller(int[] fc, int n, int m) => fc[n] < fc[m] || (fc[n] == fc[m] && depth[n] <= depth[m]);

			void PqDownHeap(int[] fc, int k)
			{
				var v = heap[k];
				var j = k << 1;
				while (j <= heapLen)
				{
					if (j < heapLen && Smaller(fc, heap[j + 1], heap[j]))
						j++;
					if (Smaller(fc, v, heap[j]))
						break;
					heap[k] = heap[j];
					k = j;
					j <<= 1;
				}

				heap[k] = v;
			}

			void BuildTree(Arbol a)
			{
				int[] fc = a.Fc, dl = a.Dl;
				int maxCode = -1, n, m;
				heapLen = 0;
				heapMax = HeapSize;
				for (n = 0; n < a.Elems; n++)
				{
					if (fc[n] != 0)
					{
						heap[++heapLen] = maxCode = n;
						depth[n] = 0;
					}
					else
						dl[n] = 0;
				}

				while (heapLen < 2)
				{
					var node0 = heap[++heapLen] = maxCode < 2 ? ++maxCode : 0;
					fc[node0] = 1;
					depth[node0] = 0;
					optLen--;
					if (a.SDl != null)
						staticLen -= a.SDl[node0];
				}

				a.MaxCode = maxCode;
				for (n = heapLen / 2; n >= 1; n--)
					PqDownHeap(fc, n);
				var node = a.Elems;
				do
				{
					n = heap[1];
					heap[1] = heap[heapLen--];
					PqDownHeap(fc, 1);
					m = heap[1];
					heap[--heapMax] = n;
					heap[--heapMax] = m;
					fc[node] = fc[n] + fc[m];
					depth[node] = (byte)((depth[n] >= depth[m] ? depth[n] : depth[m]) + 1);
					dl[n] = dl[m] = node;
					heap[1] = node++;
					PqDownHeap(fc, 1);
				} while (heapLen >= 2);

				heap[--heapMax] = heap[1];
				GenBitLen(a);
				GenCodes(fc, dl, maxCode, blCount);
			}

			void GenBitLen(Arbol a)
			{
				int[] fc = a.Fc, dl = a.Dl;
				int h, n, m, bits, overflow = 0;
				for (bits = 0; bits <= MaxBits; bits++)
					blCount[bits] = 0;
				dl[heap[heapMax]] = 0;
				for (h = heapMax + 1; h < HeapSize; h++)
				{
					n = heap[h];
					bits = dl[dl[n]] + 1;
					if (bits > a.MaxLength)
					{
						bits = a.MaxLength;
						overflow++;
					}

					dl[n] = bits;
					if (n > a.MaxCode)
						continue;
					blCount[bits]++;
					var xbits = n >= a.Base ? a.Extra[n - a.Base] : 0;
					long f = fc[n];
					optLen += f * (bits + xbits);
					if (a.SDl != null)
						staticLen += f * (a.SDl[n] + xbits);
				}

				if (overflow == 0)
					return;
				do
				{
					bits = a.MaxLength - 1;
					while (blCount[bits] == 0)
						bits--;
					blCount[bits]--;
					blCount[bits + 1] += 2;
					blCount[a.MaxLength]--;
					overflow -= 2;
				} while (overflow > 0);

				for (bits = a.MaxLength; bits != 0; bits--)
				{
					n = blCount[bits];
					while (n != 0)
					{
						m = heap[--h];
						if (m > a.MaxCode)
							continue;
						if (dl[m] != bits)
						{
							optLen += ((long)bits - dl[m]) * fc[m];
							dl[m] = bits;
						}

						n--;
					}
				}
			}

			void ScanTree(int[] dl, int maxCode)
			{
				int prevlen = -1, nextlen = dl[0], count = 0, maxCount = 7, minCount = 4;
				if (nextlen == 0)
				{
					maxCount = 138;
					minCount = 3;
				}

				dl[maxCode + 1] = 0xffff;
				for (var n = 0; n <= maxCode; n++)
				{
					var curlen = nextlen;
					nextlen = dl[n + 1];
					if (++count < maxCount && curlen == nextlen)
						continue;
					if (count < minCount)
						bl.Fc[curlen] += count;
					else if (curlen != 0)
					{
						if (curlen != prevlen)
							bl.Fc[curlen]++;
						bl.Fc[Rep3_6]++;
					}
					else if (count <= 10)
						bl.Fc[RepZ3_10]++;
					else
						bl.Fc[RepZ11_138]++;
					count = 0;
					prevlen = curlen;
					if (nextlen == 0)
						(maxCount, minCount) = (138, 3);
					else if (curlen == nextlen)
						(maxCount, minCount) = (6, 3);
					else
						(maxCount, minCount) = (7, 4);
				}
			}

			int BuildBlTree()
			{
				ScanTree(l.Dl, l.MaxCode);
				ScanTree(d.Dl, d.MaxCode);
				BuildTree(bl);
				int maxBlIndex;
				for (maxBlIndex = BlCodes - 1; maxBlIndex >= 3; maxBlIndex--)
					if (bl.Dl[BlOrder[maxBlIndex]] != 0)
						break;
				optLen += 3 * ((long)maxBlIndex + 1) + 5 + 5 + 4;
				return maxBlIndex;
			}

			void SendCode(int c, int[] fc, int[] dl) => SendBits(fc[c], dl[c]);

			void SendTree(int[] dl, int maxCode)
			{
				int prevlen = -1, nextlen = dl[0], count = 0, maxCount = 7, minCount = 4;
				if (nextlen == 0)
					(maxCount, minCount) = (138, 3);
				for (var n = 0; n <= maxCode; n++)
				{
					var curlen = nextlen;
					nextlen = dl[n + 1];
					if (++count < maxCount && curlen == nextlen)
						continue;
					if (count < minCount)
					{
						do
							SendCode(curlen, bl.Fc, bl.Dl);
						while (--count != 0);
					}
					else if (curlen != 0)
					{
						if (curlen != prevlen)
						{
							SendCode(curlen, bl.Fc, bl.Dl);
							count--;
						}

						SendCode(Rep3_6, bl.Fc, bl.Dl);
						SendBits(count - 3, 2);
					}
					else if (count <= 10)
					{
						SendCode(RepZ3_10, bl.Fc, bl.Dl);
						SendBits(count - 3, 3);
					}
					else
					{
						SendCode(RepZ11_138, bl.Fc, bl.Dl);
						SendBits(count - 11, 7);
					}

					count = 0;
					prevlen = curlen;
					if (nextlen == 0)
						(maxCount, minCount) = (138, 3);
					else if (curlen == nextlen)
						(maxCount, minCount) = (6, 3);
					else
						(maxCount, minCount) = (7, 4);
				}
			}

			void SendAllTrees(int lcodes, int dcodes, int blcodes)
			{
				SendBits(lcodes - 257, 5);
				SendBits(dcodes - 1, 5);
				SendBits(blcodes - 4, 4);
				for (var rank = 0; rank < blcodes; rank++)
					SendBits(bl.Dl[BlOrder[rank]], 3);
				SendTree(l.Dl, lcodes - 1);
				SendTree(d.Dl, dcodes - 1);
			}

			void CompressBlock(int[] lfc, int[] ldl, int[] dfc, int[] ddl)
			{
				for (var i = 0; i < symNext; i++)
				{
					int dist = symDist[i], lc = symLc[i];
					if (dist == 0)
						SendCode(lc, lfc, ldl);
					else
					{
						var code = LengthCode[lc];
						SendCode(code + Literals + 1, lfc, ldl);
						var extra = ExtraLBits[code];
						if (extra != 0)
							SendBits(lc - BaseLength[code], extra);
						dist--;
						code = (byte)DCode(dist);
						SendCode(code, dfc, ddl);
						extra = ExtraDBits[code];
						if (extra != 0)
							SendBits(dist - BaseDist[code], extra);
					}
				}

				SendCode(EndBlock, lfc, ldl);
			}

			void SendBits(int value, int length)
			{
				biBuf |= (uint)value << biValid;
				biValid += length;
				while (biValid >= 16)
				{
					PutShort((int)biBuf & 0xffff);
					biBuf >>= 16;
					biValid -= 16;
				}
			}

			void PutShort(int w)
			{
				Salida.WriteByte((byte)w);
				Salida.WriteByte((byte)(w >> 8));
			}

			void BiWindup()
			{
				if (biValid > 8)
					PutShort((int)biBuf & 0xffff);
				else if (biValid > 0)
					Salida.WriteByte((byte)biBuf);
				biBuf = 0;
				biValid = 0;
			}
		}
	}
}
