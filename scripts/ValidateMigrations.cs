#!/usr/bin/env dotnet-script
// Migration Validation Script
// Runs in an isolated schema so production data is never touched.
//
// Usage (from repo root):
//   $env:DIRECT_URL = "<supabase-connection-string>"
//   dotnet script scripts/ValidateMigrations.cs
//
// What it does
// 1. Creates schema  migration_test_<timestamp>  on the same Postgres server
// 2. Applies the three pending migrations in order inside that schema
// 3. Inserts synthetic legacy data that mirrors what exists in production
// 4. Runs every preservation check
// 5. Reports results
// 6. Drops the schema so nothing is left behind
//
// NOTE: this file is a plain .cs script run via dotnet-script.
// The actual driver is scripts/run-validation.ps1 which calls the
// NasijGradProject.Tests.Migration.ValidationRunner instead (pure C# with no
// extra tooling dependency).  This comment file is kept for documentation.

throw new Exception("Run via scripts/run-validation.ps1 instead.");
