using System;
using System.IO;
using System.Linq;
using OpenArsenal.Logica.Puntuacion;
using OpenArsenal.Motor;
using OpenArsenal.Motor.Infra;
using Xunit;

namespace OpenArsenal.Motor.Tests
{
	public class ArchivoRecordsTests
	{
		[Fact]
		public void SinArchivo_CargaElLibroPorOmision_Y_LoDejaGuardado()
		{
			using var tmp = new CarpetaTemporal();
			var ruta = Path.Combine(tmp.Ruta, "datos", "records");   // la carpeta «datos» aún no existe
			var libro = ArchivoRecords.Cargar(ruta);
			Assert.NotEmpty(libro.Entradas);
			Assert.True(File.Exists(ruta));
			Assert.Equal(LibroRecords.Predeterminado().Escribir(), File.ReadAllBytes(ruta));
		}

		[Fact]
		public void UnaAltaGuardada_VuelveALeerseConSuPuesto_Y_ConLosDemasIntactos()
		{
			using var tmp = new CarpetaTemporal();
			var ruta = Path.Combine(tmp.Ruta, "datos", "records");   // la carpeta «datos» aún no existe
			var antes = ArchivoRecords.Cargar(ruta);
			var nuevo = LibroRecords.Crear("Jugador", 3, 2, "Madrid", Carrera.Grado(30000), Carrera.Estrellas(30000), 30000);
			var puesto = antes.Alta(nuevo);
			ArchivoRecords.Guardar(ruta, antes);

			var despues = ArchivoRecords.Cargar(ruta);   // otra lectura, otro libro
			Assert.Equal(antes.Entradas.Count, despues.Entradas.Count);
			Assert.Equal(puesto, despues.Entradas.FindIndex(e => e.Puntos == 30000));
			Assert.Equal("Jugador", System.Text.Encoding.Latin1.GetString(despues.Entradas[puesto].Nombre).TrimEnd('\0'));
			Assert.Equal(antes.Escribir(), despues.Escribir());
			Assert.Equal(antes.Entradas.Select(e => e.Puntos), despues.Entradas.Select(e => e.Puntos));
		}

		[Fact]
		public void UnArchivoTruncado_SeRechaza_Y_VuelveElLibroPorOmision()
		{
			using var tmp = new CarpetaTemporal();
			var ruta = Path.Combine(tmp.Ruta, "datos", "records");   // la carpeta «datos» aún no existe
			ArchivoRecords.Guardar(ruta, LibroRecords.Predeterminado());
			File.WriteAllBytes(ruta, File.ReadAllBytes(ruta).Take(30).ToArray());   // el contador declara 10 y no están
			var libro = ArchivoRecords.Cargar(ruta);
			Assert.NotEmpty(libro.Entradas);
			Assert.Equal(LibroRecords.Predeterminado().Escribir(), File.ReadAllBytes(ruta));   // y lo repara
		}

		[Fact]
		public void MasDeCienEntradas_SoloSeEscribenCien()
		{
			using var tmp = new CarpetaTemporal();
			var ruta = Path.Combine(tmp.Ruta, "datos", "records");   // la carpeta «datos» aún no existe
			var libro = LibroRecords.Predeterminado();
			for (var i = 0; i < 120; i++)
				libro.Alta(LibroRecords.Crear("J" + i, 1, 1, "C", 1, 0, 1000 + i));
			ArchivoRecords.Guardar(ruta, libro);
			Assert.Equal(100, ArchivoRecords.Cargar(ruta).Entradas.Count);
		}
	}
}
