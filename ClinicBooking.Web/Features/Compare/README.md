# Compare

`ProposalReview` is a generic journal proposal receiver. It reads the selected
patient's latest proposal, renders `FieldChange` rows with the shared `DataTable`,
and refreshes periodically without a page reload.

The component only renders and decides. Application handlers rebuild the diff,
detect optimistic conflicts, resolve placeholders, and execute approved changes.
The view never writes to a database.
