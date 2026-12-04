using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Entidades.DTOs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Controladores.Integraciones
{
    /// <summary>
    /// Cliente ExerciseDB V2 vía RapidAPI.
    /// No persistimos resultados en DB (términos AscendAPI: fetch en vivo).
    /// </summary>
    public class ExerciseDbCliente : IExerciseDbCliente
    {
        private static readonly Dictionary<string, string> EtiquetasEs = new(StringComparer.OrdinalIgnoreCase)
        {
            ["chest"] = "Pecho",
            ["back"] = "Espalda",
            ["shoulders"] = "Hombros",
            ["upper arms"] = "Brazos (superior)",
            ["lower arms"] = "Antebrazos",
            ["upper legs"] = "Piernas (superior)",
            ["lower legs"] = "Pantorrillas",
            ["waist"] = "Abdomen / Cintura",
            ["cardio"] = "Cardio",
            ["neck"] = "Cuello",
            ["abs"] = "Abdomen",
            ["arms"] = "Brazos",
            ["legs"] = "Piernas",
            ["calves"] = "Pantorrillas",
        };

        private readonly HttpClient _http;
        private readonly ILogger<ExerciseDbCliente> _logger;
        private readonly string? _apiKey;

        public ExerciseDbCliente(
            HttpClient http,
            IConfiguration configuration,
            ILogger<ExerciseDbCliente> logger)
        {
            _http = http;
            _logger = logger;
            _apiKey = configuration["ExerciseDb:RapidApiKey"];
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                _apiKey = configuration["ExerciseDb__RapidApiKey"];
            }
        }

        public bool EstaConfigurado => !string.IsNullOrWhiteSpace(_apiKey);

        public async Task<IReadOnlyList<GrupoMuscularDto>> ListarGruposAsync(
            CancellationToken cancellationToken = default)
        {
            if (!EstaConfigurado)
            {
                return Array.Empty<GrupoMuscularDto>();
            }

            try
            {
                using var request = CrearRequest(HttpMethod.Get, "/api/v1/bodyparts");
                using var response = await _http.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "ExerciseDB bodyparts falló: {Status}", response.StatusCode);
                    return Array.Empty<GrupoMuscularDto>();
                }

                var payload = await response.Content.ReadFromJsonAsync<EdbLista<EdbBodyPart>>(
                    cancellationToken);

                var items = payload?.Data ?? new List<EdbBodyPart>();
                return items
                    .Where(b => !string.IsNullOrWhiteSpace(b.Name))
                    .Select(b => new GrupoMuscularDto
                    {
                        Id = b.Name!,
                        NombreOriginal = b.Name!,
                        Nombre = EtiquetaEs(b.Name!)
                    })
                    .OrderBy(g => g.Nombre)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron listar bodyparts de ExerciseDB.");
                return Array.Empty<GrupoMuscularDto>();
            }
        }

        public async Task<IReadOnlyList<EjercicioCatalogoDto>> BuscarAsync(
            string? q,
            string? bodyPart = null,
            CancellationToken cancellationToken = default)
        {
            if (!EstaConfigurado)
            {
                return Array.Empty<EjercicioCatalogoDto>();
            }

            try
            {
                var partes = new List<string> { "limit=25" };
                if (!string.IsNullOrWhiteSpace(bodyPart))
                {
                    partes.Add($"bodyParts={Uri.EscapeDataString(bodyPart.Trim())}");
                }

                if (!string.IsNullOrWhiteSpace(q))
                {
                    partes.Add($"name={Uri.EscapeDataString(q.Trim())}");
                }

                var path = $"/api/v1/exercises?{string.Join("&", partes)}";
                using var request = CrearRequest(HttpMethod.Get, path);
                using var response = await _http.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    var cuerpo = await response.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogWarning(
                        "ExerciseDB exercises falló: {Status} {Body}",
                        response.StatusCode,
                        Truncar(cuerpo, 300));
                    return Array.Empty<EjercicioCatalogoDto>();
                }

                var payload = await response.Content.ReadFromJsonAsync<EdbLista<EdbExercise>>(
                    cancellationToken);

                return (payload?.Data ?? new List<EdbExercise>())
                    .Select(Mapear)
                    .Where(e => !string.IsNullOrWhiteSpace(e.Nombre))
                    .OrderByDescending(e => !string.IsNullOrWhiteSpace(e.VideoUrl))
                    .ThenBy(e => e.Nombre)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo consultar ExerciseDB.");
                return Array.Empty<EjercicioCatalogoDto>();
            }
        }

        private HttpRequestMessage CrearRequest(HttpMethod method, string path)
        {
            var request = new HttpRequestMessage(method, path);
            request.Headers.TryAddWithoutValidation("X-RapidAPI-Key", _apiKey);
            request.Headers.TryAddWithoutValidation(
                "X-RapidAPI-Host",
                "edb-with-videos-and-images-by-ascendapi.p.rapidapi.com");
            return request;
        }

        private static string EtiquetaEs(string nombre) =>
            EtiquetasEs.TryGetValue(nombre.Trim(), out var es) ? es : Capitalizar(nombre);

        private static string Capitalizar(string valor)
        {
            var t = valor.Trim();
            if (t.Length == 0)
            {
                return t;
            }

            return char.ToUpperInvariant(t[0]) + t[1..].ToLowerInvariant();
        }

        private static EjercicioCatalogoDto Mapear(EdbExercise e)
        {
            var body = e.BodyParts?.FirstOrDefault();
            var musculos = string.Join(", ",
                (e.TargetMuscles ?? Enumerable.Empty<string>())
                    .Concat(e.SecondaryMuscles ?? Enumerable.Empty<string>())
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct());
            var equipo = string.Join(", ",
                (e.Equipments ?? Enumerable.Empty<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x)));

            var imagen = e.ImageUrls?.P360
                ?? e.ImageUrls?.P480
                ?? e.ImageUrl;

            return new EjercicioCatalogoDto
            {
                Id = e.ExerciseId ?? string.Empty,
                Nombre = e.Name?.Trim() ?? string.Empty,
                Categoria = string.IsNullOrWhiteSpace(body) ? null : EtiquetaEs(body),
                CategoriaId = body,
                Musculos = string.IsNullOrWhiteSpace(musculos) ? null : musculos,
                Equipamiento = string.IsNullOrWhiteSpace(equipo) ? null : equipo,
                ImagenUrl = string.IsNullOrWhiteSpace(imagen) ? null : imagen,
                VideoUrl = string.IsNullOrWhiteSpace(e.VideoUrl) ? null : e.VideoUrl
            };
        }

        private static string Truncar(string texto, int max) =>
            texto.Length <= max ? texto : texto[..max] + "…";

        private sealed class EdbLista<T>
        {
            [JsonPropertyName("success")]
            public bool Success { get; set; }

            [JsonPropertyName("data")]
            public List<T>? Data { get; set; }
        }

        private sealed class EdbBodyPart
        {
            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("imageUrl")]
            public string? ImageUrl { get; set; }
        }

        private sealed class EdbExercise
        {
            [JsonPropertyName("exerciseId")]
            public string? ExerciseId { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("equipments")]
            public List<string>? Equipments { get; set; }

            [JsonPropertyName("bodyParts")]
            public List<string>? BodyParts { get; set; }

            [JsonPropertyName("targetMuscles")]
            public List<string>? TargetMuscles { get; set; }

            [JsonPropertyName("secondaryMuscles")]
            public List<string>? SecondaryMuscles { get; set; }

            [JsonPropertyName("imageUrl")]
            public string? ImageUrl { get; set; }

            [JsonPropertyName("imageUrls")]
            public EdbImageUrls? ImageUrls { get; set; }

            [JsonPropertyName("videoUrl")]
            public string? VideoUrl { get; set; }
        }

        private sealed class EdbImageUrls
        {
            [JsonPropertyName("360p")]
            public string? P360 { get; set; }

            [JsonPropertyName("480p")]
            public string? P480 { get; set; }

            [JsonPropertyName("720p")]
            public string? P720 { get; set; }

            [JsonPropertyName("1080p")]
            public string? P1080 { get; set; }
        }
    }
}
