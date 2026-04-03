/*
  Pre-deployment scripts run BEFORE the declarative model is applied.
  Use for one-time renames, guarded drops, or data prep — keep scripts idempotent where possible.
  Most structural changes belong as .sql objects under dbo/ so the DACPAC diff engine can migrate them.
*/
PRINT N'RDC_API.Database pre-deployment step (no-op).';
