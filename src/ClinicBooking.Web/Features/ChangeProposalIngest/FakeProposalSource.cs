using System.Net.Http.Json;
using ClinicBooking.Application.Journal.Proposals;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Web.Features.ChangeProposalIngest;

public interface IFakeProposalSource
{
    Task<Result<Guid>> SubmitAsync(
        Guid patientId, string sourceText, CancellationToken cancellationToken);
}

public sealed class FakeProposalSource(
    HttpClient httpClient,
    IConfiguration configuration) : IFakeProposalSource
{
    public async Task<Result<Guid>> SubmitAsync(
        Guid patientId, string sourceText, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            ChangeProposalIngestEndpoints.Route)
        {
            Content = JsonContent.Create(new ChangeProposalIngestRequest
            {
                PatientId = patientId,
                Source = ChangeProposalSource.Fake,
                IsTestData = true,
                Items =
                [
                    new ChangeProposalIngestItem
                    {
                        TargetEntity = JournalEntityNames.Dictation,
                        Operation = ProposedChangeOperation.Create,
                        Fields = new Dictionary<string, string?>
                        {
                            [ProposalFieldNames.RawText] = sourceText,
                            [ProposalFieldNames.EditedText] = "Förslag: " + sourceText,
                            [ProposalFieldNames.Language] = "sv",
                            [ProposalFieldNames.Model] = "fake",
                            [ProposalFieldNames.ModelVersion] = "1"
                        },
                        Confidence = 1m,
                        SourceText = sourceText
                    }
                ]
            })
        };
        request.Headers.Add(ChangeProposalIngestEndpoints.ApiKeyHeader,
            configuration["Ai:IngestKey"] ?? string.Empty);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return Result<Guid>.Failure(new Error("FakeProposalSource.HttpError",
                "Fake-källan kunde inte lämna förslaget."));
        }

        var receipt = await response.Content.ReadFromJsonAsync<ChangeProposalIngestResponse>(
            cancellationToken);
        return receipt is null
            ? Result<Guid>.Failure(new Error("FakeProposalSource.InvalidResponse",
                "Fake-källan fick inget giltigt kvitto."))
            : Result<Guid>.Success(receipt.ProposalId);
    }
}
