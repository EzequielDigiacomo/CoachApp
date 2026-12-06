using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Entidades.DTOs;
using Microsoft.Extensions.Logging;

namespace Controladores.Integraciones
{
    /// <summary>
    /// ExerciseDB V1 free (oss.exercisedb.dev): GIFs sin API key.
    /// Uso no comercial / prototipo según términos AscendAPI.
    /// </summary>
    public class ExerciseDbCliente : IExerciseDbCliente
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private static readonly Dictionary<string, string> EtiquetasEs = new(StringComparer.OrdinalIgnoreCase)
        {
            ["chest"] = "Pecho",
            ["back"] = "Espalda",
            ["shoulders"] = "Hombros",
            ["upper arms"] = "Brazos",
            ["lower arms"] = "Antebrazos",
            ["forearms"] = "Antebrazos",
            ["upper legs"] = "Piernas",
            ["lower legs"] = "Pantorrillas",
            ["calves"] = "Pantorrillas",
            ["waist"] = "Abdomen",
            ["abs"] = "Abdomen",
            ["abdomen / cintura"] = "Abdomen",
            ["cardio"] = "Cardio",
            ["neck"] = "Cuello",
            ["biceps"] = "Bíceps",
            ["triceps"] = "Tríceps",
            ["quadriceps"] = "Cuádriceps",
            ["hamstrings"] = "Isquiotibiales",
            ["thighs"] = "Muslos",
            ["hips"] = "Caderas",
            ["glutes"] = "Glúteos",
            ["face"] = "Cara",
            ["feet"] = "Pies",
            ["hands"] = "Manos",
            ["full body"] = "Cuerpo completo",
            ["fullbody"] = "Cuerpo completo",
        };

        private static readonly string[] GruposFallback =
        [
            "chest", "back", "shoulders", "upper arms", "lower arms",
            "upper legs", "lower legs", "waist", "cardio", "neck"
        ];

        private readonly HttpClient _http;
        private readonly ILogger<ExerciseDbCliente> _logger;

        public ExerciseDbCliente(HttpClient http, ILogger<ExerciseDbCliente> logger)
        {
            _http = http;
            _logger = logger;
        }

        public async Task<IReadOnlyList<GrupoMuscularDto>> ListarGruposAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                using var response = await _http.GetAsync("/api/v1/bodyparts", cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("ExerciseDB bodyparts {Status}", response.StatusCode);
                    return GruposPorDefecto();
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                var nombres = ExtraerNombresBodyParts(doc.RootElement);
                if (nombres.Count == 0)
                {
                    return GruposPorDefecto();
                }

                return nombres
                    .Select(n => new GrupoMuscularDto
                    {
                        Id = n,
                        NombreOriginal = n,
                        Nombre = EtiquetaEs(n)
                    })
                    .OrderBy(g => g.Nombre)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron listar bodyparts de ExerciseDB free.");
                return GruposPorDefecto();
            }
        }

        public async Task<IReadOnlyList<EjercicioCatalogoDto>> BuscarAsync(
            string? q,
            string? bodyPart = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                string path;
                if (!string.IsNullOrWhiteSpace(bodyPart) && string.IsNullOrWhiteSpace(q))
                {
                    var segmento = Uri.EscapeDataString(bodyPart.Trim());
                    path = $"/api/v1/bodyparts/{segmento}/exercises?limit=25&offset=0";
                }
                else if (!string.IsNullOrWhiteSpace(q) && string.IsNullOrWhiteSpace(bodyPart))
                {
                    path =
                        $"/api/v1/exercises/search?q={Uri.EscapeDataString(q.Trim())}&limit=25&offset=0&threshold=0.3";
                }
                else
                {
                    var partes = new List<string> { "limit=25", "offset=0" };
                    if (!string.IsNullOrWhiteSpace(q))
                    {
                        partes.Add($"search={Uri.EscapeDataString(q.Trim())}");
                    }

                    if (!string.IsNullOrWhiteSpace(bodyPart))
                    {
                        partes.Add($"bodyParts={Uri.EscapeDataString(bodyPart.Trim())}");
                    }

                    path = $"/api/v1/exercises/filter?{string.Join("&", partes)}";
                }

                using var response = await _http.GetAsync(path, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("ExerciseDB buscar {Status} path={Path}", response.StatusCode, path);
                    if (!string.IsNullOrWhiteSpace(bodyPart))
                    {
                        return await BuscarFiltroSimpleAsync(q, bodyPart, cancellationToken);
                    }

                    return Array.Empty<EjercicioCatalogoDto>();
                }

                var payload = await response.Content.ReadFromJsonAsync<EdbLista<EdbExercise>>(
                    JsonOpts, cancellationToken);

                return MapearLista(payload?.Data);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo consultar ExerciseDB free.");
                return Array.Empty<EjercicioCatalogoDto>();
            }
        }

        private async Task<IReadOnlyList<EjercicioCatalogoDto>> BuscarFiltroSimpleAsync(
            string? q,
            string bodyPart,
            CancellationToken cancellationToken)
        {
            try
            {
                var path =
                    $"/api/v1/exercises/bodyparts?bodyParts={Uri.EscapeDataString(bodyPart.Trim())}&limit=25";
                using var response = await _http.GetAsync(path, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    return Array.Empty<EjercicioCatalogoDto>();
                }

                var payload = await response.Content.ReadFromJsonAsync<EdbLista<EdbExercise>>(
                    JsonOpts, cancellationToken);
                var lista = MapearLista(payload?.Data);
                if (string.IsNullOrWhiteSpace(q))
                {
                    return lista;
                }

                var termino = q.Trim();
                return lista
                    .Where(e => e.Nombre.Contains(termino, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Fallback bodyparts de ExerciseDB falló.");
                return Array.Empty<EjercicioCatalogoDto>();
            }
        }

        private static List<EjercicioCatalogoDto> MapearLista(List<EdbExercise>? data) =>
            (data ?? new List<EdbExercise>())
                .Select(Mapear)
                .Where(e => !string.IsNullOrWhiteSpace(e.Nombre))
                .OrderByDescending(e => !string.IsNullOrWhiteSpace(e.ImagenUrl))
                .ThenBy(e => e.Nombre)
                .ToList();

        private static List<string> ExtraerNombresBodyParts(JsonElement root)
        {
            var nombres = new List<string>();
            JsonElement data = root;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out var d))
            {
                data = d;
            }

            if (data.ValueKind != JsonValueKind.Array)
            {
                return nombres;
            }

            foreach (var item in data.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var s = item.GetString();
                    if (!string.IsNullOrWhiteSpace(s))
                    {
                        nombres.Add(s.Trim());
                    }
                }
                else if (item.ValueKind == JsonValueKind.Object)
                {
                    if (item.TryGetProperty("name", out var name) ||
                        item.TryGetProperty("bodyPart", out name) ||
                        item.TryGetProperty("bodyPartName", out name))
                    {
                        var s = name.GetString();
                        if (!string.IsNullOrWhiteSpace(s))
                        {
                            nombres.Add(s.Trim());
                        }
                    }
                }
            }

            return nombres.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static IReadOnlyList<GrupoMuscularDto> GruposPorDefecto() =>
            GruposFallback
                .Select(n => new GrupoMuscularDto
                {
                    Id = n,
                    NombreOriginal = n,
                    Nombre = EtiquetaEs(n)
                })
                .ToList();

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

            var gif = e.GifUrl;
            return new EjercicioCatalogoDto
            {
                Id = e.ExerciseId ?? string.Empty,
                Nombre = e.Name?.Trim() ?? string.Empty,
                Categoria = string.IsNullOrWhiteSpace(body) ? null : EtiquetaEs(body),
                CategoriaId = body,
                Musculos = string.IsNullOrWhiteSpace(musculos) ? null : musculos,
                Equipamiento = string.IsNullOrWhiteSpace(equipo) ? null : equipo,
                ImagenUrl = string.IsNullOrWhiteSpace(gif) ? null : gif,
                VideoUrl = null
            };
        }

        private sealed class EdbLista<T>
        {
            [JsonPropertyName("success")]
            public bool Success { get; set; }

            [JsonPropertyName("data")]
            public List<T>? Data { get; set; }
        }

        private sealed class EdbExercise
        {
            [JsonPropertyName("exerciseId")]
            public string? ExerciseId { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("gifUrl")]
            public string? GifUrl { get; set; }

            [JsonPropertyName("equipments")]
            public List<string>? Equipments { get; set; }

            [JsonPropertyName("bodyParts")]
            public List<string>? BodyParts { get; set; }

            [JsonPropertyName("targetMuscles")]
            public List<string>? TargetMuscles { get; set; }

            [JsonPropertyName("secondaryMuscles")]
            public List<string>? SecondaryMuscles { get; set; }
        }
    }
}
