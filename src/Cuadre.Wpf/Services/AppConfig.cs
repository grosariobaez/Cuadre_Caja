using System;

namespace Cuadre.Wpf.Services;

public static class AppConfig
{
    public static string EasyPosConnectionString =>
        Environment.GetEnvironmentVariable("CUADRE_EASYPOS_CONN")
        ?? @"Server=.\sqlexpress;Database=EasyPOS;User Id=soporte;Password=Alamna192230@;TrustServerCertificate=True;";

    public static string CuadreConnectionString =>
        Environment.GetEnvironmentVariable("CUADRE_CONN")
        ?? Environment.GetEnvironmentVariable("CUADRE_EASYPOS_CONN")
        ?? @"Server=.\sqlexpress;Database=EasyPOS;User Id=soporte;Password=Alamna192230@;TrustServerCertificate=True;";
}
