using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace ClinicBooking.Stt;

public static class SttOpenApi
{
    public const string DocumentPath = "/openapi/v1.json";

    public static IEndpointRouteBuilder MapSttOpenApi(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
                DocumentPath,
                (IOptions<SttOptions> options) =>
                    TypedResults.Json(CreateDocument(options.Value.ListenUrl)))
            .WithName("GetSttOpenApiDocument")
            .WithSummary("Hämta STT-tjänstens OpenAPI-dokument");

        return endpoints;
    }

    private static object CreateDocument(string serverUrl) => new
    {
        openapi = "3.0.1",
        info = new
        {
            title = "ClinicBooking STT API",
            version = "1.0.0",
            description = "Omvandlar ett ljudklipp till text utan att tolka innehållet."
        },
        servers = new[] { new { url = serverUrl.TrimEnd('/') } },
        paths = new Dictionary<string, object>
        {
            [SttRoutes.Transcribe] = new
            {
                post = new
                {
                    summary = "Transkribera ett ljudklipp",
                    description = "Tar emot ljud och returnerar enbart transkriberad text.",
                    security = new object[]
                    {
                        new Dictionary<string, string[]>
                        {
                            ["ApiKey"] = []
                        },
                        new Dictionary<string, string[]>()
                    },
                    requestBody = new
                    {
                        required = true,
                        content = new Dictionary<string, object>
                        {
                            ["multipart/form-data"] = new
                            {
                                schema = new
                                {
                                    type = "object",
                                    required = new[] { "audio" },
                                    properties = new
                                    {
                                        audio = new
                                        {
                                            type = "string",
                                            format = "binary"
                                        }
                                    }
                                }
                            }
                        }
                    },
                    responses = new Dictionary<string, object>
                    {
                        ["200"] = new
                        {
                            description = "Ljudklippet transkriberades.",
                            content = new Dictionary<string, object>
                            {
                                ["application/json"] = new
                                {
                                    schema = new
                                    {
                                        type = "object",
                                        properties = new
                                        {
                                            text = new { type = "string" },
                                            durationMs = new { type = "integer", format = "int64" },
                                            runtime = new { type = "string" }
                                        }
                                    }
                                }
                            }
                        },
                        ["400"] = ProblemResponse("Ogiltigt ljudformat."),
                        ["401"] = ProblemResponse("API-nyckel saknas eller är ogiltig."),
                        ["413"] = ProblemResponse("Ljudet överskrider en konfigurerad gräns."),
                        ["422"] = ProblemResponse("Ingen transkriberbar text hittades."),
                        ["503"] = ProblemResponse("Transkriberingen kunde inte slutföras.")
                    }
                }
            },
            [SttRoutes.Health] = new
            {
                get = new
                {
                    summary = "Visa STT-tjänstens status",
                    responses = new Dictionary<string, object>
                    {
                        ["200"] = new
                        {
                            description = "Provider och modellstatus.",
                            content = new Dictionary<string, object>
                            {
                                ["application/json"] = new
                                {
                                    schema = new
                                    {
                                        type = "object",
                                        properties = new
                                        {
                                            provider = new { type = "string" },
                                            modelStatus = new { type = "string" },
                                            runtime = new { type = "string" }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        },
        components = new
        {
            securitySchemes = new Dictionary<string, object>
            {
                ["ApiKey"] = new
                {
                    type = "apiKey",
                    @in = "header",
                    name = "X-Api-Key"
                }
            }
        }
    };

    private static object ProblemResponse(string description) => new
    {
        description,
        content = new Dictionary<string, object>
        {
            ["application/problem+json"] = new
            {
                schema = new
                {
                    type = "object",
                    properties = new
                    {
                        title = new { type = "string" },
                        status = new { type = "integer" },
                        detail = new { type = "string" }
                    }
                }
            }
        }
    };
}
