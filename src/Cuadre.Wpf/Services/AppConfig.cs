using System;
using System.IO;
using System.Text.Json;

namespace Cuadre.Wpf.Services;

public static class AppConfig
{
    private static readonly string ConfigPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
    private static AppSettings? _settings;

    private static AppSettings Settings
    {
        get
        {
            if (_settings is null)
            {
                var json = File.Exists(ConfigPath) ? File.ReadAllText(ConfigPath) : "{}";
                try
                {
                    _settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
                catch (JsonException ex)
                {
                    throw new InvalidOperationException(
                        $"El archivo de configuración '{ConfigPath}' no tiene un formato JSON válido. " +
                        "Revise que las barras invertidas de la cadena de conexión estén escapadas (\\\\) o reinstale la aplicación.",
                        ex);
                }
            }
            return _settings;
        }
    }

    public static string EasyPosConnectionString =>
        Resolver("CUADRE_EASYPOS_CONN", "EasyPOS", Settings.EasyPos.ConnectionString);

    public static string CuadreConnectionString =>
        Resolver("CUADRE_CONN", "Cuadre", Settings.Cuadre.ConnectionString, Settings.EasyPos.ConnectionString);

    private static string Resolver(string variable, string nombre, params string?[] candidatos)
    {
        var env = Environment.GetEnvironmentVariable(variable);
        if (!string.IsNullOrWhiteSpace(env))
            return env!;

        foreach (var candidato in candidatos)
        {
            if (!string.IsNullOrWhiteSpace(candidato))
                return candidato!;
        }

        throw new InvalidOperationException(
            $"No hay cadena de conexión configurada para '{nombre}'. " +
            $"Configure appsettings.json junto al ejecutable o la variable de entorno '{variable}'.");
    }
}

public class AppSettings
{
    public ConnectionConfig EasyPos { get; set; } = new();
    public ConnectionConfig Cuadre { get; set; } = new();
}

public class ConnectionConfig
{
    public string? ConnectionString { get; set; }
}
