using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace Cuadre.IntegrationTests;

internal static class ConexionPruebas
{
    public static readonly string? Cadena = Resolver();

    public static bool Disponible => !string.IsNullOrWhiteSpace(Cadena);

    private static string? Resolver()
    {
        var env = Environment.GetEnvironmentVariable("CUADRE_EASYPOS_CONN")
                  ?? Environment.GetEnvironmentVariable("CUADRE_CONN");
        if (EsUsable(env))
            return env;

        foreach (var inicio in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var dir = new DirectoryInfo(inicio);
            for (var nivel = 0; nivel < 8 && dir is not null; nivel++, dir = dir.Parent)
            {
                foreach (var relativo in new[] { "publish/appsettings.json", "src/Cuadre.Wpf/appsettings.json" })
                {
                    var ruta = Path.Combine(dir.FullName, relativo.Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(ruta))
                        continue;

                    try
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(ruta));
                        if (doc.RootElement.TryGetProperty("EasyPos", out var easyPos) &&
                            easyPos.TryGetProperty("ConnectionString", out var cs))
                        {
                            var valor = cs.GetString();
                            if (EsUsable(valor))
                                return valor;
                        }
                    }
                    catch (JsonException)
                    {
                        // Configuración local inválida: continuar con la siguiente ubicación.
                    }
                }
            }
        }

        return null;
    }

    private static bool EsUsable(string? cadena)
    {
        if (string.IsNullOrWhiteSpace(cadena))
            return false;

        try
        {
            var builder = new SqlConnectionStringBuilder(cadena);
            if (string.IsNullOrWhiteSpace(builder.DataSource) || string.IsNullOrWhiteSpace(builder.InitialCatalog))
                return false;

            return builder.IntegratedSecurity ||
                   (!string.IsNullOrWhiteSpace(builder.UserID) && !string.IsNullOrWhiteSpace(builder.Password));
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
