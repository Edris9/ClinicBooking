# Journal Pipeline

Pipelineordning:
1. Logging
2. Audit, inklusive nekad och misslyckad patientåtkomst
3. Authorization via `RequiresRole`
4. FluentValidation
5. Transaction för commands
6. Handler

Behaviors registreras en gång av journalens Application-registrering.

