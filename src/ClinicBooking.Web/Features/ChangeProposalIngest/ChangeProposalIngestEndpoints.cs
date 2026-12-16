using System.Net;
using System.Security.Cryptography;
using System.Text;
using ClinicBooking.Application.Journal.Proposals;
using ClinicBooking.Domain.Journal;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ClinicBooking.Web.Features.ChangeProposalIngest;

public static class ChangeProposalIngestEndpoints
{
    public const string Route = "/internal/change-proposals";
    public const string ApiKeyHeader = "X-Internal-Api-Key";

    public static RouteGroupBuilder MapChangeProposalIngest(this WebApplication app)
    {
        var group = app.MapGroup(Route);
        group.MapPost("/", SubmitAsync)
            .WithName("SubmitChangeProposal")
            .WithSummary("Submit an external journal change proposal")
            .WithDescription("Accepts proposals only from localhost with a shared API key.")
            .Produces<ChangeProposalIngestResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
        return group;
    }

    public static async Task<Results<
        Created<ChangeProposalIngestResponse>,
        BadRequest<ProblemHttpResult>,
        UnauthorizedHttpResult,
        ForbidHttpResult>> SubmitAsync(
        HttpContext httpContext,
        ChangeProposalIngestRequest request,
        IProposalSource source,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        if (!IsLocalhost(httpContext.Connection.RemoteIpAddress))
        {
            return TypedResults.Forbid();
        }

        var expectedKey = configuration["Ai:IngestKey"];
        var suppliedKey = httpContext.Request.Headers[ApiKeyHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(expectedKey) ||
            string.IsNullOrWhiteSpace(suppliedKey) ||
            !KeysMatch(expectedKey, suppliedKey))
        {
            return TypedResults.Unauthorized();
        }

        var items = new List<ProposedChange>(request.Items.Count);
        foreach (var input in request.Items)
        {
            var created = ProposedChange.Create(
                Guid.NewGuid(), input.TargetEntity, input.Operation, input.TargetId,
                input.Fields, input.Confidence, input.SourceText);
            if (created.IsFailure)
            {
                return TypedResults.BadRequest(TypedResults.Problem(
                    detail: created.Error!.Message,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: created.Error.Code));
            }
            items.Add(created.Value!);
        }

        var result = await source.SubmitAsync(
            new SubmitChangeProposalCommand(
                request.PatientId, request.Source, items, request.IsTestData),
            cancellationToken);
        if (result.IsFailure)
        {
            return TypedResults.BadRequest(TypedResults.Problem(
                detail: result.Error!.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title: result.Error.Code));
        }

        var response = new ChangeProposalIngestResponse(
            result.Value!.Id, result.Value.Status.ToString(), result.Value.CreatedAt);
        return TypedResults.Created(
            $"{Route}/{result.Value.Id}", response);
    }

    public static bool IsLocalhost(IPAddress? address) =>
        address is not null && IPAddress.IsLoopback(address);

    public static bool KeysMatch(string expected, string supplied)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
        return expectedBytes.Length == suppliedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes);
    }
}

/// <summary>External proposal payload accepted by the localhost ingest endpoint.</summary>
public sealed record ChangeProposalIngestRequest
{
    public required Guid PatientId { get; init; }
    public required ChangeProposalSource Source { get; init; }
    public required IReadOnlyList<ChangeProposalIngestItem> Items { get; init; }
    public bool IsTestData { get; init; }
}

/// <summary>One proposed journal entity change.</summary>
public sealed record ChangeProposalIngestItem
{
    public required string TargetEntity { get; init; }
    public required ProposedChangeOperation Operation { get; init; }
    public Guid? TargetId { get; init; }
    public required IReadOnlyDictionary<string, string?> Fields { get; init; }
    public decimal? Confidence { get; init; }
    public string? SourceText { get; init; }
}

/// <summary>Receipt returned after a proposal is persisted as a draft.</summary>
public sealed record ChangeProposalIngestResponse(
    Guid ProposalId,
    string Status,
    DateTimeOffset CreatedAt);
