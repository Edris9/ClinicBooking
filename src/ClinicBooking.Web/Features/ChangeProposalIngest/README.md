# Internal change proposal ingest

`POST /internal/change-proposals` is the only external entry point. It accepts
loopback requests only and requires `X-Internal-Api-Key` to match the
`Ai:IngestKey` user-secret. Source values are `Ai`, `Fake`, or `Import`.

```json
{
  "patientId": "f7d4a8d7-162f-44e5-98a2-03e08b62e0e6",
  "source": "Fake",
  "items": [
    {
      "targetEntity": "Diagnosis",
      "operation": "Replace",
      "targetId": "f3838725-319b-49af-b6cc-b8cf85a2ba17",
      "fields": {
        "Code": "F33.2",
        "Description": "Svår depressiv episod",
        "Status": "Active",
        "VisitId": "369ebe71-474c-4a90-80e6-31f71d0ce16b"
      },
      "confidence": 0.94,
      "sourceText": "Depressionens svårighetsgrad bedöms som svår."
    }
  ],
  "isTestData": true
}
```

Required item fields are `targetEntity`, `operation` and `fields`. `targetId`
is required for `Replace`, `Update` and `Deactivate`. Entity and field names use
`JournalEntityNames` and `ProposalFieldNames`.

The response is:

- `201 Created`: `{ "proposalId": "...", "status": "Draft", "createdAt": "..." }`
  with a `Location` header.
- `400 Bad Request`: validation failed; Problem Details includes the error code.
- `401 Unauthorized`: missing or incorrect shared key.
- `403 Forbidden`: caller is not localhost.

Endast interna lokala klienter får använda endpointen. De får aldrig
databasuppgifter.
