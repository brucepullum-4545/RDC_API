/*
  Post-deployment: reference data and idempotent MERGE/UPSERT scripts.
  Add new files under ReferenceData/ with a numeric prefix, then add a matching :r line below (order matters).
  Schema (CREATE/ALTER) belongs under dbo/, not here.
*/
:r ReferenceData/01_Seed_RdcCheckDepositStatusType.sql
:r ReferenceData/02_Seed_RdcApplicationSettings.sql
