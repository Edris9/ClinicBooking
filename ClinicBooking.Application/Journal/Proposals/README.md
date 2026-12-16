# Change Proposals

Externa källor lämnar samma `SubmitChangeProposalCommand` via
`IProposalSource`; de använder inga journalrepository direkt.

`ProposalDiffBuilder` hämtar gamla värden via ordinarie queries och
`IProposalEntityDescriptorRegistry`. En ny journalentitet kräver bara en
descriptor med fältetiketter, getters och domänfabrik. Accept använder sedan
ordinarie create/replace/deactivate-handlers och addendum för signerat diktat.

Baslinjen för gamla värden och besluten per fält lagras i förslagets JSON.
Accept bygger om diffen och stoppar alla skrivningar om en baslinje har ändrats.
Placeholderresolution sker först efter fältgodkännandet.

Förslag är oföränderliga efter beslut. Accepterade och avvisade fält sparas
tillsammans med beslutsanvändare och tidpunkt, och auditloggning sker i samma
databastransaktion.

