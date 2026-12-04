using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Entidades.DTOs;
using Microsoft.Extensions.Logging;

namespace Controladores.Integraciones
{
    /// <summary>Cliente HTTP contra la API pública de wger.</summary>
    public class WgerCliente : IWgerCliente
    {
        private static readonly Dictionary<string, string> EtiquetasEs = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Abs"] = "Abdomen",
            ["Arms"] = "Brazos",
            ["Back"] = "Espalda",
            ["Calves"] = "Pantorrillas",
            ["Cardio"] = "Cardio",
            ["Chest"] = "Pecho",
            ["Legs"] = "Piernas",
            ["Shoulders"] = "Hombros",
        };

        private readonly HttpClient _http;
        private readonly ILogger<WgerCliente> _logger;

        public WgerCliente(HttpClient http, ILogger<WgerCliente> logger)
        {
            _http = http;
            _logger = logger;
        }

        public async Task<IReadOnlyList<GrupoMuscularDto>> ListarGruposAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var respuesta = await _http.GetFromJsonAsync<WgerLista<WgerNamed>>(
                    "exercisecategory/?limit=50", cancellationToken);

                if (respuesta?.Results is null)
                {
                    return Array.Empty<GrupoMuscularDto>();
                }

                return respuesta.Results
                    .Where(c => c.Id > 0 && !string.IsNullOrWhiteSpace(c.Name))
                    .OrderBy(c => EtiquetaEs(c.Name!))
                    .Select(c => new GrupoMuscularDto
                    {
                        Id = c.Id,
                        NombreOriginal = c.Name!,
                        Nombre = EtiquetaEs(c.Name!)
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron listar categorías de wger.");
                return Array.Empty<GrupoMuscularDto>();
            }
        }

        public async Task<IReadOnlyList<EjercicioCatalogoDto>> BuscarAsync(
            string? q,
            int? categoriaId = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var partes = new List<string> { "limit=80", "language=2" };
                if (categoriaId is int cat)
                {
                    partes.Add($"category={cat}");
                }

                if (!string.IsNullOrWhiteSpace(q))
                {
                    partes.Add($"name={Uri.EscapeDataString(q.Trim())}");
                }

                var url = $"exerciseinfo/?{string.Join("&", partes)}";
                var respuesta = await _http.GetFromJsonAsync<WgerLista<WgerExerciseInfo>>(
                    url, cancellationToken);

                if (respuesta?.Results is null)
                {
                    return Array.Empty<EjercicioCatalogoDto>();
                }

                return respuesta.Results
                    .Select(Mapear)
                    .Where(e => !string.IsNullOrWhiteSpace(e.Nombre))
                    .OrderBy(e => e.Nombre)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo consultar wger.");
                return Array.Empty<EjercicioCatalogoDto>();
            }
        }

        private static string EtiquetaEs(string nombreIngles) =>
            EtiquetasEs.TryGetValue(nombreIngles, out var es) ? es : nombreIngles;

        private static EjercicioCatalogoDto Mapear(WgerExerciseInfo info)
        {
            var traduccion = info.Translations?
                .FirstOrDefault(t => t.Language == 2)
                ?? info.Translations?.FirstOrDefault();

            var nombre = traduccion?.Name?.Trim() ?? $"Ejercicio {info.Id}";
            var musculos = string.Join(", ",
                (info.Muscles ?? Enumerable.Empty<WgerNamed>())
                    .Concat(info.MusclesSecondary ?? Enumerable.Empty<WgerNamed>())
                    .Select(m => m.NameEn ?? m.Name)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct());

            var equipo = string.Join(", ",
                (info.Equipment ?? Enumerable.Empty<WgerNamed>())
                    .Select(e => e.Name)
                    .Where(n => !string.IsNullOrWhiteSpace(n)));

            var imagen = info.Images?
                .OrderByDescending(i => i.IsMain)
                .Select(i => i.Image)
                .FirstOrDefault(u => !string.IsNullOrWhiteSpace(u));

            var categoriaNombre = info.Category?.Name;
            return new EjercicioCatalogoDto
            {
                Id = info.Id.ToString(),
                Nombre = nombre,
                Categoria = string.IsNullOrWhiteSpace(categoriaNombre)
                    ? null
                    : EtiquetaEs(categoriaNombre),
                CategoriaId = info.Category?.Id > 0 ? info.Category.Id : null,
                Musculos = string.IsNullOrWhiteSpace(musculos) ? null : musculos,
                Equipamiento = string.IsNullOrWhiteSpace(equipo) ? null : equipo,
                ImagenUrl = imagen
            };
        }

        private sealed class WgerLista<T>
        {
            [JsonPropertyName("results")]
            public List<T>? Results { get; set; }
        }

        private sealed class WgerExerciseInfo
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("category")]
            public WgerNamed? Category { get; set; }

            [JsonPropertyName("muscles")]
            public List<WgerNamed>? Muscles { get; set; }

            [JsonPropertyName("muscles_secondary")]
            public List<WgerNamed>? MusclesSecondary { get; set; }

            [JsonPropertyName("equipment")]
            public List<WgerNamed>? Equipment { get; set; }

            [JsonPropertyName("images")]
            public List<WgerImage>? Images { get; set; }

            [JsonPropertyName("translations")]
            public List<WgerTranslation>? Translations { get; set; }
        }

        private sealed class WgerNamed
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("name_en")]
            public string? NameEn { get; set; }
        }

        private sealed class WgerImage
        {
            [JsonPropertyName("image")]
            public string? Image { get; set; }

            [JsonPropertyName("is_main")]
            public bool IsMain { get; set; }
        }

        private sealed class WgerTranslation
        {
            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("language")]
            public int Language { get; set; }
        }
    }
}
