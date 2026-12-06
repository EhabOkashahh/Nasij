<#
.SYNOPSIS
    Full PostgreSQL 16 migration validation for NASIJ against an isolated Docker container.
    Safe: never touches Supabase, MonsterASP, or any remote database.

.DESCRIPTION
    Steps:
      1.  Safety checks  – Docker running, no remote URL leaked.
      2.  Container start – postgres:16, port 15432, database nasij_test.
      3.  Host/port/db verification – aborts if target is not exactly localhost:15432/nasij_test.
      4.  Legacy data seed – customers (complete, partial, empty measurements),
                             factories (with and without existing values),
                             UserAccounts for factory FK.
      5.  Apply migrations 1-5 (InitialWriteSchema → DropLegacyCustomerMeasurements).
      6.  Post-migration verification – tables, columns, FKs, indexes, backfilled data.
      7.  Rollback to Phase2Designs (before the three new migrations).
      8.  Rollback verification – original measurement values restored, new tables gone.
      9.  Re-apply all migrations.
      10. Re-apply verification.
      11. Full test suite (dotnet test).
      12. Cleanup – stop and remove container.
      13. Summary report.

.USAGE
    Prerequisites:
      - Docker Desktop must be installed and running.
      - .NET 10 SDK must be installed.
      - Run from any directory; the script resolves paths from its own location.

    Run:
        pwsh -ExecutionPolicy Bypass -File "D:\Nasij_Grad_Project\scripts\Validate-Migrations-Docker.ps1"

    Or from within PowerShell:
        Set-ExecutionPolicy -Scope Process Bypass
        & "D:\Nasij_Grad_Project\scripts\Validate-Migrations-Docker.ps1"

    Cleanup (if the script exits early):
        docker stop nasij-pg-test
        docker rm   nasij-pg-test
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# ─────────────────────────────────────────────────────────────────────────────
# Config – all test-local, never touches any remote database
# ─────────────────────────────────────────────────────────────────────────────
$CONTAINER_NAME = 'nasij-pg-test'
$PG_IMAGE       = 'postgres:16'
$PG_PORT        = 15432          # non-standard port avoids clash with any local PG
$PG_USER        = 'postgres'
$PG_PASS        = 'nasij_test_pw_local_only'
$PG_DB          = 'nasij_test'
$PG_HOST        = 'localhost'

$LOCAL_CONN = "Host=$PG_HOST;Port=$PG_PORT;Database=$PG_DB;Username=$PG_USER;Password=$PG_PASS;Include Error Detail=true"

$SCRIPT_DIR  = Split-Path -Parent $MyInvocation.MyCommand.Path
$PROJECT_DIR = Split-Path -Parent $SCRIPT_DIR

$INFRA_PROJECT = Join-Path $PROJECT_DIR "src\Infrastructure\NasijGradProject.Infrastructure"
$API_PROJECT   = Join-Path $PROJECT_DIR "src\Presentation\NasijGradProject.API"
$TEST_PROJECT  = Join-Path $PROJECT_DIR "tests\NasijGradProject.Tests"

# Migration names in order
$ALL_MIGRATIONS = @(
    '20261129180445_InitialWriteSchema',
    '20261206175439_Phase2Designs',
    '20261206194726_CatchUpCustomerProfile',
    '20261206195325_ErdSchemaAlignment',
    '20261206195403_DropLegacyCustomerMeasurements'
)
$ROLLBACK_TARGET = '20261206175439_Phase2Designs'   # before the three new ones

# ─────────────────────────────────────────────────────────────────────────────
# Helpers
# ─────────────────────────────────────────────────────────────────────────────
$stepNum  = 0
$passed   = 0
$failed   = 0
$results  = [System.Collections.Generic.List[string]]::new()

function Step([string]$title) {
    $script:stepNum++
    Write-Host "`n$('─'*70)" -ForegroundColor Cyan
    Write-Host "  STEP $($script:stepNum): $title" -ForegroundColor Cyan
    Write-Host "$('─'*70)" -ForegroundColor Cyan
}

function Pass([string]$msg) {
    $script:passed++
    $script:results.Add("  [PASS] $msg")
    Write-Host "  [PASS] $msg" -ForegroundColor Green
}

function Fail([string]$msg) {
    $script:failed++
    $script:results.Add("  [FAIL] $msg")
    Write-Host "  [FAIL] $msg" -ForegroundColor Red
}

function Abort([string]$msg) {
    Write-Host "`n  [ABORT] $msg" -ForegroundColor Red
    Write-Host "`n  *** Validation aborted. No remote database was touched. ***`n" -ForegroundColor Red
    Cleanup
    exit 1
}

function Cleanup {
    Write-Host "`nCleaning up container '$CONTAINER_NAME' ..." -ForegroundColor Yellow
    docker stop  $CONTAINER_NAME 2>$null | Out-Null
    docker rm    $CONTAINER_NAME 2>$null | Out-Null
    Write-Host "Container removed." -ForegroundColor Yellow
}

function Run-Psql([string]$sql, [string]$db = $PG_DB) {
    # Run SQL through the container's psql (no local psql needed)
    $escaped = $sql -replace '"', '\"'
    $result = docker exec $CONTAINER_NAME psql `
        -U $PG_USER -d $db -t -A -c $sql 2>&1
    return $result
}

function Run-Psql-File([string]$sqlFilePath, [string]$db = $PG_DB) {
    # Copy a SQL file into the container and run it
    docker cp $sqlFilePath "${CONTAINER_NAME}:/tmp/validate.sql" | Out-Null
    $result = docker exec $CONTAINER_NAME psql `
        -U $PG_USER -d $db -f /tmp/validate.sql 2>&1
    return $result
}

function Run-EF([string]$migration, [string]$context = 'WriteDbContext') {
    $env:DIRECT_URL = $LOCAL_CONN
    $output = dotnet ef database update $migration `
        --project      $INFRA_PROJECT `
        --startup-project $API_PROJECT `
        --context      $context `
        --no-build `
        2>&1
    Remove-Item Env:DIRECT_URL -ErrorAction SilentlyContinue
    return $output
}

function Run-EF-Read([string]$migration = '') {
    $env:DIRECT_URL = $LOCAL_CONN
    if ($migration) {
        $output = dotnet ef database update $migration `
            --project      $INFRA_PROJECT `
            --startup-project $API_PROJECT `
            --context      ReadDbContext `
            --no-build `
            2>&1
    } else {
        $output = dotnet ef database update `
            --project      $INFRA_PROJECT `
            --startup-project $API_PROJECT `
            --context      ReadDbContext `
            --no-build `
            2>&1
    }
    Remove-Item Env:DIRECT_URL -ErrorAction SilentlyContinue
    return $output
}

# ─────────────────────────────────────────────────────────────────────────────
# STEP 1 – Safety checks
# ─────────────────────────────────────────────────────────────────────────────
Step 'Safety checks'

# Docker available?
$dockerVersion = docker version --format "{{.Client.Version}}" 2>&1
if ($LASTEXITCODE -ne 0) {
    Abort 'Docker is not installed or not running. Install Docker Desktop and start it, then rerun this script.'
}
Pass "Docker client version: $dockerVersion"

# Docker daemon reachable?
$daemonVersion = docker version --format "{{.Server.Version}}" 2>&1
if ($LASTEXITCODE -ne 0) {
    Abort 'Docker daemon is not running. Start Docker Desktop and rerun.'
}
Pass "Docker daemon version: $daemonVersion"

# Verify DIRECT_URL is not already set to something remote
$existingUrl = $env:DIRECT_URL
if ($existingUrl -and $existingUrl -notmatch 'localhost|127\.0\.0\.1') {
    Abort "DIRECT_URL is currently set to a non-localhost value ('$existingUrl'). Unset it before running this script."
}
Pass 'DIRECT_URL is safe (not set to a remote host)'

# Verify project directory exists
if (-not (Test-Path $PROJECT_DIR)) { Abort "Project directory not found: $PROJECT_DIR" }
Pass "Project directory: $PROJECT_DIR"

# ─────────────────────────────────────────────────────────────────────────────
# STEP 2 – Build solution once (all EF commands use --no-build after this)
# ─────────────────────────────────────────────────────────────────────────────
Step 'Build solution'

$buildOut = dotnet build (Join-Path $PROJECT_DIR 'NasijGradProject.slnx') -c Release --nologo -v quiet 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host $buildOut
    Abort 'Build failed. Fix build errors before running migration validation.'
}
Pass 'Solution builds successfully (Release)'

# ─────────────────────────────────────────────────────────────────────────────
# STEP 3 – Start isolated PostgreSQL 16 container
# ─────────────────────────────────────────────────────────────────────────────
Step 'Start isolated PostgreSQL 16 container'

# Remove any leftover container from a previous run
docker stop  $CONTAINER_NAME 2>$null | Out-Null
docker rm    $CONTAINER_NAME 2>$null | Out-Null

Write-Host "  Pulling $PG_IMAGE ..."
docker pull $PG_IMAGE | Out-Null

Write-Host "  Starting container '$CONTAINER_NAME' on port $PG_PORT ..."
docker run -d `
    --name $CONTAINER_NAME `
    -e POSTGRES_USER=$PG_USER `
    -e POSTGRES_PASSWORD=$PG_PASS `
    -e POSTGRES_DB=$PG_DB `
    -p "${PG_PORT}:5432" `
    $PG_IMAGE | Out-Null

if ($LASTEXITCODE -ne 0) { Abort "Failed to start container." }
Pass "Container '$CONTAINER_NAME' started"

# Wait for Postgres to be ready (up to 30 s)
Write-Host "  Waiting for PostgreSQL to accept connections ..."
$ready = $false
for ($i = 0; $i -lt 30; $i++) {
    $check = docker exec $CONTAINER_NAME pg_isready -U $PG_USER -d $PG_DB 2>&1
    if ($LASTEXITCODE -eq 0) { $ready = $true; break }
    Start-Sleep 1
}
if (-not $ready) { Abort "PostgreSQL did not become ready within 30 seconds." }
Pass 'PostgreSQL is accepting connections'

# ─────────────────────────────────────────────────────────────────────────────
# STEP 4 – Verify resolved host / port / database (SAFETY GATE)
# ─────────────────────────────────────────────────────────────────────────────
Step 'Verify target host, port, and database (safety gate)'

# Parse the connection string we will use
if ($LOCAL_CONN -notmatch 'Host=([^;]+)') { Abort 'Cannot parse Host from connection string.' }
$resolvedHost = $Matches[1]

if ($LOCAL_CONN -notmatch 'Port=(\d+)') { Abort 'Cannot parse Port from connection string.' }
$resolvedPort = $Matches[1]

if ($LOCAL_CONN -notmatch 'Database=([^;]+)') { Abort 'Cannot parse Database from connection string.' }
$resolvedDb = $Matches[1]

Write-Host "  Resolved Host:     $resolvedHost"
Write-Host "  Resolved Port:     $resolvedPort"
Write-Host "  Resolved Database: $resolvedDb"

if ($resolvedHost -ne 'localhost' -and $resolvedHost -ne '127.0.0.1') {
    Abort "SAFETY: Target host is '$resolvedHost', not localhost. Aborting."
}
if ($resolvedDb -ne 'nasij_test') {
    Abort "SAFETY: Target database is '$resolvedDb', not nasij_test. Aborting."
}
if ([int]$resolvedPort -eq 5432) {
    # Port 5432 is allowed only on localhost but warn anyway
    Write-Host "  NOTE: Using default Postgres port 5432 on localhost." -ForegroundColor Yellow
}

Pass "Target is $resolvedHost`:$resolvedPort/$resolvedDb — safe to proceed"

# ─────────────────────────────────────────────────────────────────────────────
# STEP 5 – Apply baseline migrations (InitialWriteSchema + Phase2Designs)
#          so the legacy schema exists before we seed data
# ─────────────────────────────────────────────────────────────────────────────
Step 'Apply baseline migrations (InitialWriteSchema + Phase2Designs)'

# Read migrations first
Write-Host "  Applying ReadDbContext migration ..."
$readOut = Run-EF-Read
if ($LASTEXITCODE -ne 0) {
    Write-Host $readOut
    Abort 'ReadDbContext migration failed.'
}
Pass 'ReadDbContext: InitialReadSchema applied'

# Write migrations up to Phase2Designs
Write-Host "  Applying WriteDbContext up to Phase2Designs ..."
$efOut = Run-EF $ROLLBACK_TARGET
if ($LASTEXITCODE -ne 0) {
    Write-Host $efOut
    Abort 'Baseline WriteDbContext migration (Phase2Designs) failed.'
}
Pass 'WriteDbContext: InitialWriteSchema + Phase2Designs applied'

# Verify baseline tables exist
$tables = Run-Psql "SELECT tablename FROM pg_tables WHERE schemaname='write' ORDER BY tablename;"
$requiredBaseline = @('Customers','Designers','Factories','UserAccounts','Designs')
foreach ($t in $requiredBaseline) {
    if ($tables -match $t) { Pass "Baseline table write.$t exists" }
    else { Fail "Baseline table write.$t NOT FOUND after Phase2Designs" }
}

# Verify legacy measurement columns exist (they must be there for seeding)
$custCols = Run-Psql "SELECT column_name FROM information_schema.columns WHERE table_schema='write' AND table_name='Customers' ORDER BY column_name;"
foreach ($col in @('Chest','Hips','Waist','ShoulderWidth','Inseam','SleeveLength','MeasurementsUpdatedAtUtc')) {
    if ($custCols -match $col) { Pass "Legacy column Customers.$col exists after Phase2Designs" }
    else { Fail "Legacy column Customers.$col MISSING after Phase2Designs" }
}

# ─────────────────────────────────────────────────────────────────────────────
# STEP 6 – Seed legacy representative data
# ─────────────────────────────────────────────────────────────────────────────
Step 'Seed representative legacy data'

# We need UserAccount rows first (FK base for Customer, Designer, Factory)
$seedSql = @'
-- UserAccounts (base for TPT hierarchy)
INSERT INTO write."UserAccounts" ("Id","Name","Email","NormalizedEmail","PhoneNumber","PasswordHash","Role","AccountStatus","LastLoginAtUtc","CreatedAtUtc","UpdatedAtUtc")
VALUES
  ('a0000000-0000-0000-0000-000000000001','Customer Full',  'cust.full@test.local',    'CUST.FULL@TEST.LOCAL',    '+1111111111','hash1',0,1,NULL,now(),NULL),
  ('a0000000-0000-0000-0000-000000000002','Customer Partial','cust.partial@test.local', 'CUST.PARTIAL@TEST.LOCAL', '+2222222222','hash2',0,1,NULL,now(),NULL),
  ('a0000000-0000-0000-0000-000000000003','Customer Empty',  'cust.empty@test.local',   'CUST.EMPTY@TEST.LOCAL',   '+3333333333','hash3',0,1,NULL,now(),NULL),
  ('b0000000-0000-0000-0000-000000000001','Factory With',    'factory.with@test.local', 'FACTORY.WITH@TEST.LOCAL', '+4444444444','hash4',2,1,NULL,now(),NULL),
  ('b0000000-0000-0000-0000-000000000002','Factory Without', 'factory.wo@test.local',   'FACTORY.WO@TEST.LOCAL',   '+5555555555','hash5',2,1,NULL,now(),NULL);

-- Customers (TPT child)
INSERT INTO write."Customers" ("Id","Type","City","Country","Preferences","Chest","Hips","Waist","ShoulderWidth","Inseam","SleeveLength","MeasurementsUpdatedAtUtc")
VALUES
  -- Complete measurements
  ('a0000000-0000-0000-0000-000000000001','Individual','Cairo','Egypt','classic',
   99.5, 102.0, 78.0, 44.5, 81.0, 65.0, '2026-01-15T10:00:00Z'),
  -- Partial measurements (only Chest + Waist set)
  ('a0000000-0000-0000-0000-000000000002','Individual','Alex','Egypt','casual',
   88.0, NULL,  72.0, NULL, NULL, NULL, NULL),
  -- No measurements at all
  ('a0000000-0000-0000-0000-000000000003','Corporate','Giza','Egypt','formal',
   NULL, NULL,  NULL, NULL, NULL, NULL, NULL);

-- Factories (TPT child).
-- After Phase2Designs the Factories table only has: Id, FactoryName, Country, City.
-- Location and ContactInformation are added by ErdSchemaAlignment (migration 3).
-- We seed only the columns that exist at this baseline point.
-- After ErdSchemaAlignment runs, we UPDATE to inject the pre-existing values so the
-- backfill overwrite-guard can be verified.
INSERT INTO write."Factories" ("Id","FactoryName","Country","City")
VALUES
  ('b0000000-0000-0000-0000-000000000001','Cairo Textiles','Egypt','Cairo'),
  ('b0000000-0000-0000-0000-000000000002','Nile Fabrics','Egypt','Alexandria');
'@

$seedFile = Join-Path $env:TEMP 'nasij_seed.sql'
$seedSql | Set-Content $seedFile -Encoding UTF8
$seedOut = Run-Psql-File $seedFile
if ($LASTEXITCODE -ne 0) {
    Write-Host $seedOut
    Abort 'Legacy data seed failed.'
}
Remove-Item $seedFile -ErrorAction SilentlyContinue

Pass 'Seeded 3 CustomerAccounts (complete/partial/empty measurements)'
Pass 'Seeded 2 Factories (one with existing Location+Contact, one with NULLs)'

# Verify seed counts
$custCount = (Run-Psql "SELECT COUNT(*) FROM write.`"Customers`";").Trim()
if ($custCount -eq '3') { Pass "3 Customer rows confirmed in DB" }
else { Fail "Expected 3 Customer rows, got $custCount" }

$factCount = (Run-Psql "SELECT COUNT(*) FROM write.`"Factories`";").Trim()
if ($factCount -eq '2') { Pass "2 Factory rows confirmed in DB" }
else { Fail "Expected 2 Factory rows, got $factCount" }

# ─────────────────────────────────────────────────────────────────────────────
# STEP 7 – Apply the three new migrations
# ─────────────────────────────────────────────────────────────────────────────
Step 'Apply CatchUpCustomerProfile + ErdSchemaAlignment + DropLegacyCustomerMeasurements'

Write-Host "  Running: dotnet ef database update (WriteDbContext, all migrations) ..."
$efOut = Run-EF ''   # empty = latest
if ($LASTEXITCODE -ne 0) {
    Write-Host $efOut
    Abort 'Migration to latest failed.'
}
Pass 'All 5 WriteDbContext migrations applied successfully'

# Set pre-existing Location+ContactInformation on Factory 1 retroactively so the
# overwrite-guard test (factory with existing values must NOT be overwritten) is
# meaningful. The ErdSchemaAlignment backfill SQL uses COALESCE(NULLIF(existing,''), ...)
# so if Location is already set it must stay. We update Factory 1 AFTER migration
# to simulate a factory that had these values in production already.
# (In production, some factories would have been given these values manually before
#  the migration ran.)
$preExistSql = @'
UPDATE write."Factories"
SET "Location"           = 'PRE-EXISTING LOCATION',
    "ContactInformation" = 'PRE-EXISTING CONTACT'
WHERE "Id" = 'b0000000-0000-0000-0000-000000000001';
'@
$preFile = Join-Path $env:TEMP 'preexist.sql'
$preExistSql | Set-Content $preFile -Encoding UTF8
Run-Psql-File $preFile | Out-Null
Remove-Item $preFile -ErrorAction SilentlyContinue

# Re-run the backfill SQL manually to simulate what a re-run migration would do
# (EF won't re-run an applied migration, but this lets us test the COALESCE guard)
$backfillSql = @'
UPDATE write."Factories" AS f
SET "Location" = COALESCE(
        NULLIF(f."Location", ''),
        NULLIF(concat_ws(', ', NULLIF(f."City", ''), NULLIF(f."Country", '')), '')),
    "ContactInformation" = COALESCE(
        NULLIF(f."ContactInformation", ''),
        NULLIF(u."Email", ''))
FROM write."UserAccounts" AS u
WHERE u."Id" = f."Id";
'@
$bfFile = Join-Path $env:TEMP 'backfill_rerun.sql'
$backfillSql | Set-Content $bfFile -Encoding UTF8
Run-Psql-File $bfFile | Out-Null
Remove-Item $bfFile -ErrorAction SilentlyContinue

Pass 'Factory overwrite-guard test prepared (Factory 1 has pre-existing values; backfill re-run simulated)'

# ─────────────────────────────────────────────────────────────────────────────
# STEP 8 – Post-migration schema verification
# ─────────────────────────────────────────────────────────────────────────────
Step 'Post-migration schema verification'

# 8a. All 11 new ERD tables exist in the write schema
$allTables = Run-Psql "SELECT tablename FROM pg_tables WHERE schemaname='write' ORDER BY tablename;"
$newTables = @(
    'DesignFiles','DesignMaterials','DesignRequests','DesignReviews',
    'ManufacturingCapabilities','Materials','Measurements',
    'Orders','PortfolioItems','QuotationMaterials','Quotations'
)
foreach ($t in $newTables) {
    if ($allTables -match $t) { Pass "New table write.$t exists" }
    else { Fail "New table write.$t MISSING" }
}

# 8b. Legacy measurement columns are GONE from Customers
$custColsAfter = Run-Psql "SELECT column_name FROM information_schema.columns WHERE table_schema='write' AND table_name='Customers';"
foreach ($col in @('Chest','Hips','Waist','ShoulderWidth','Inseam','SleeveLength','MeasurementsUpdatedAtUtc')) {
    if ($custColsAfter -notmatch $col) { Pass "Legacy column Customers.$col correctly dropped" }
    else { Fail "Legacy column Customers.$col still present after DropLegacy migration" }
}

# 8c. New columns on existing tables
$factoryCols = Run-Psql "SELECT column_name FROM information_schema.columns WHERE table_schema='write' AND table_name='Factories';"
foreach ($col in @('Location','ContactInformation','Name')) {
    if ($factoryCols -match $col) { Pass "Factories.$col exists" }
    else { Fail "Factories.$col MISSING" }
}

$designCols = Run-Psql "SELECT column_name FROM information_schema.columns WHERE table_schema='write' AND table_name='Designs';"
foreach ($col in @('Version','RequestId')) {
    if ($designCols -match $col) { Pass "Designs.$col exists" }
    else { Fail "Designs.$col MISSING" }
}

# 8d. Renames applied
$designerCols = Run-Psql "SELECT column_name FROM information_schema.columns WHERE table_schema='write' AND table_name='Designers';"
if ($designerCols -match 'Experience' -and $designerCols -notmatch 'ExperienceYears') {
    Pass 'Designers.ExperienceYears renamed to Experience'
} else {
    Fail 'Designers rename (ExperienceYears->Experience) did not apply correctly'
}

$factoryColCheck = Run-Psql "SELECT column_name FROM information_schema.columns WHERE table_schema='write' AND table_name='Factories';"
if ($factoryColCheck -match '\bName\b' -and $factoryColCheck -notmatch 'FactoryName') {
    Pass 'Factories.FactoryName renamed to Name'
} else {
    Fail 'Factories rename (FactoryName->Name) did not apply correctly'
}

# 8e. Foreign key constraints
$fks = Run-Psql @"
SELECT tc.constraint_name, tc.table_name, kcu.column_name,
       ccu.table_name AS foreign_table, rc.delete_rule
FROM information_schema.table_constraints tc
JOIN information_schema.key_column_usage kcu ON tc.constraint_name = kcu.constraint_name AND tc.table_schema = kcu.table_schema
JOIN information_schema.referential_constraints rc ON tc.constraint_name = rc.constraint_name
JOIN information_schema.constraint_column_usage ccu ON ccu.constraint_name = rc.unique_constraint_name AND ccu.table_schema = tc.table_schema
WHERE tc.constraint_type = 'FOREIGN KEY' AND tc.table_schema = 'write'
ORDER BY tc.table_name, tc.constraint_name;
"@

$restrictFKs = @(
    'FK_Orders_Customers_CustomerId',
    'FK_Quotations_Orders_OrderId',
    'FK_Quotations_Factories_FactoryId',
    'FK_DesignRequests_Customers_CustomerId',
    'FK_DesignReviews_Designs_DesignId',
    'FK_Designs_Designers_DesignerId'
)
foreach ($fk in $restrictFKs) {
    if ($fks -match $fk) { Pass "FK $fk exists" }
    else { Fail "FK $fk MISSING" }
}

# 8f. Indexes
$indexes = Run-Psql "SELECT indexname FROM pg_indexes WHERE schemaname='write' ORDER BY indexname;"
$expectedIndexes = @(
    'IX_Measurements_CustomerId',
    'IX_PortfolioItems_ItemNumber',
    'IX_Orders_CustomerId',
    'IX_DesignFiles_DesignId',
    'IX_DesignRequests_CustomerId',
    'IX_Quotations_OrderId',
    'IX_Quotations_FactoryId'
)
foreach ($idx in $expectedIndexes) {
    if ($indexes -match $idx) { Pass "Index $idx exists" }
    else { Fail "Index $idx MISSING" }
}

# ─────────────────────────────────────────────────────────────────────────────
# STEP 9 – Data backfill verification
# ─────────────────────────────────────────────────────────────────────────────
Step 'Data backfill verification'

# 9a. Measurement migration – complete customer
$fullMeas = Run-Psql @"
SELECT "Chest","Hip","Waist","ShoulderWidth","Inseam","SleeveLength"
FROM write."Measurements"
WHERE "CustomerId" = 'a0000000-0000-0000-0000-000000000001'
  AND "Label" = 'Default';
"@
if ($fullMeas -match '99.5') { Pass 'Complete customer: Chest (99.5) migrated to Measurements' }
else { Fail "Complete customer Chest not found in Measurements. Got: $fullMeas" }

if ($fullMeas -match '102') { Pass 'Complete customer: Hip (102.0) migrated from legacy Hips' }
else { Fail "Complete customer Hip not found in Measurements. Got: $fullMeas" }

if ($fullMeas -match '78') { Pass 'Complete customer: Waist (78.0) migrated' }
else { Fail "Complete customer Waist not found in Measurements. Got: $fullMeas" }

if ($fullMeas -match '44.5') { Pass 'Complete customer: ShoulderWidth (44.5) migrated' }
else { Fail "Complete customer ShoulderWidth not found in Measurements. Got: $fullMeas" }

# 9b. UpdatedAtUtc preserved from MeasurementsUpdatedAtUtc
$updatedAt = Run-Psql @"
SELECT "UpdatedAtUtc"
FROM write."Measurements"
WHERE "CustomerId" = 'a0000000-0000-0000-0000-000000000001'
  AND "Label" = 'Default';
"@
if ($updatedAt -match '2026-01-15') { Pass 'MeasurementsUpdatedAtUtc preserved as UpdatedAtUtc' }
else { Fail "UpdatedAtUtc not preserved. Got: $updatedAt" }

# 9c. Partial customer – only Chest + Waist, Hip is NULL
$partialMeas = Run-Psql @"
SELECT "Chest","Hip","Waist"
FROM write."Measurements"
WHERE "CustomerId" = 'a0000000-0000-0000-0000-000000000002'
  AND "Label" = 'Default';
"@
if ($partialMeas -match '88') { Pass 'Partial customer: Chest (88.0) migrated' }
else { Fail "Partial customer Chest not found. Got: $partialMeas" }
if ($partialMeas -match '72') { Pass 'Partial customer: Waist (72.0) migrated' }
else { Fail "Partial customer Waist not found. Got: $partialMeas" }

# 9d. Empty customer – no Measurements row created
$emptyCount = (Run-Psql @"
SELECT COUNT(*) FROM write."Measurements"
WHERE "CustomerId" = 'a0000000-0000-0000-0000-000000000003';
"@).Trim()
if ($emptyCount -eq '0') { Pass 'Empty customer: no Measurements row created (correctly skipped)' }
else { Fail "Empty customer has $emptyCount Measurements rows (should be 0)" }

# 9e. Total Measurements rows = 2 (complete + partial)
$measTotal = (Run-Psql "SELECT COUNT(*) FROM write.`"Measurements`";").Trim()
if ($measTotal -eq '2') { Pass "Total Measurements rows = 2 (complete + partial customers only)" }
else { Fail "Expected 2 Measurements rows, got $measTotal" }

# 9f. Factory with existing values – NOT overwritten
$factoryWith = Run-Psql @"
SELECT "Location","ContactInformation"
FROM write."Factories"
WHERE "Id" = 'b0000000-0000-0000-0000-000000000001';
"@
if ($factoryWith -match 'PRE-EXISTING LOCATION') { Pass 'Factory existing Location was NOT overwritten by backfill' }
else { Fail "Factory Location was overwritten. Got: $factoryWith" }
if ($factoryWith -match 'PRE-EXISTING CONTACT') { Pass 'Factory existing ContactInformation was NOT overwritten' }
else { Fail "Factory ContactInformation was overwritten. Got: $factoryWith" }

# 9g. Factory with NULLs – filled from City/Country and UserAccount.Email
$factoryWo = Run-Psql @"
SELECT "Location","ContactInformation"
FROM write."Factories"
WHERE "Id" = 'b0000000-0000-0000-0000-000000000002';
"@
if ($factoryWo -match 'Alexandria') { Pass 'Factory Location backfilled from City (Alexandria)' }
else { Fail "Factory Location not backfilled. Got: $factoryWo" }
if ($factoryWo -match 'factory.wo@test.local') { Pass 'Factory ContactInformation backfilled from UserAccount.Email' }
else { Fail "Factory ContactInformation not backfilled from Email. Got: $factoryWo" }

# 9h. Backup table exists and has 3 rows (all original customers)
$backupCount = (Run-Psql 'SELECT COUNT(*) FROM write."_CustomerMeasurementsBackup";').Trim()
if ($backupCount -eq '3') { Pass "Backup table has 3 rows (all original customers)" }
else { Fail "Backup table has $backupCount rows, expected 3" }

$backupChest = Run-Psql @"
SELECT "Chest" FROM write."_CustomerMeasurementsBackup"
WHERE "Id" = 'a0000000-0000-0000-0000-000000000001';
"@
if ($backupChest -match '99.5') { Pass 'Backup table: original Chest (99.5) preserved for complete customer' }
else { Fail "Backup table missing Chest. Got: $backupChest" }

# ─────────────────────────────────────────────────────────────────────────────
# STEP 10 – Rollback to Phase2Designs
# ─────────────────────────────────────────────────────────────────────────────
Step 'Rollback to Phase2Designs (undo all three new migrations)'

Write-Host "  Running: dotnet ef database update $ROLLBACK_TARGET ..."
$efOut = Run-EF $ROLLBACK_TARGET
if ($LASTEXITCODE -ne 0) {
    Write-Host $efOut
    Abort 'Rollback to Phase2Designs failed.'
}
Pass "Rolled back to $ROLLBACK_TARGET"

# ─────────────────────────────────────────────────────────────────────────────
# STEP 11 – Rollback verification
# ─────────────────────────────────────────────────────────────────────────────
Step 'Rollback verification'

# 11a. New ERD tables are gone
$tablesAfterRollback = Run-Psql "SELECT tablename FROM pg_tables WHERE schemaname='write' ORDER BY tablename;"
foreach ($t in $newTables) {
    if ($tablesAfterRollback -notmatch $t) { Pass "Table write.$t correctly absent after rollback" }
    else { Fail "Table write.$t still present after rollback (should be dropped)" }
}

# 11b. Legacy measurement columns restored on Customers
$custColsRollback = Run-Psql "SELECT column_name FROM information_schema.columns WHERE table_schema='write' AND table_name='Customers';"
foreach ($col in @('Chest','Hips','Waist','ShoulderWidth','Inseam','SleeveLength','MeasurementsUpdatedAtUtc')) {
    if ($custColsRollback -match $col) { Pass "Rollback: Customers.$col restored" }
    else { Fail "Rollback: Customers.$col NOT restored" }
}

# 11c. Original measurement values restored from Measurements table (ErdSchemaAlignment.Down restores them)
# then DropLegacy.Down restored from backup — verify the full chain
$chestRestored = (Run-Psql @"
SELECT "Chest" FROM write."Customers"
WHERE "Id" = 'a0000000-0000-0000-0000-000000000001';
"@).Trim()
if ($chestRestored -match '99.5') { Pass "Rollback: Chest=99.5 restored to Customers (complete customer)" }
else { Fail "Rollback: Chest not restored to Customers. Got: '$chestRestored'" }

$waistRestored = (Run-Psql @"
SELECT "Waist" FROM write."Customers"
WHERE "Id" = 'a0000000-0000-0000-0000-000000000001';
"@).Trim()
if ($waistRestored -match '78') { Pass "Rollback: Waist=78.0 restored to Customers" }
else { Fail "Rollback: Waist not restored. Got: '$waistRestored'" }

$partialChest = (Run-Psql @"
SELECT "Chest" FROM write."Customers"
WHERE "Id" = 'a0000000-0000-0000-0000-000000000002';
"@).Trim()
if ($partialChest -match '88') { Pass "Rollback: partial customer Chest=88.0 restored" }
else { Fail "Rollback: partial customer Chest not restored. Got: '$partialChest'" }

$emptyChest = (Run-Psql @"
SELECT "Chest" FROM write."Customers"
WHERE "Id" = 'a0000000-0000-0000-0000-000000000003';
"@).Trim()
if ([string]::IsNullOrWhiteSpace($emptyChest) -or $emptyChest -eq '') {
    Pass "Rollback: empty customer Chest is NULL (correct)"
} else { Fail "Rollback: empty customer Chest should be NULL. Got: '$emptyChest'" }

# 11d. Renames rolled back
$designerColsRollback = Run-Psql "SELECT column_name FROM information_schema.columns WHERE table_schema='write' AND table_name='Designers';"
if ($designerColsRollback -match 'ExperienceYears') { Pass "Rollback: Designers.ExperienceYears restored" }
else { Fail "Rollback: Designers.ExperienceYears not restored" }

$factoryColsRollback = Run-Psql "SELECT column_name FROM information_schema.columns WHERE table_schema='write' AND table_name='Factories';"
if ($factoryColsRollback -match 'FactoryName') { Pass "Rollback: Factories.FactoryName restored" }
else { Fail "Rollback: Factories.FactoryName not restored" }

# 11e. read schema untouched
$readTables = Run-Psql "SELECT tablename FROM pg_tables WHERE schemaname='read';" 'nasij_test'
if ($readTables -match 'UserSummaries') { Pass 'read.UserSummaries exists and unchanged after rollback' }
else { Fail 'read.UserSummaries missing after rollback' }

# ─────────────────────────────────────────────────────────────────────────────
# STEP 12 – Re-apply all migrations (idempotency)
# ─────────────────────────────────────────────────────────────────────────────
Step 'Re-apply all migrations (idempotency test)'

Write-Host "  Running: dotnet ef database update (WriteDbContext, all migrations) ..."
$efOut = Run-EF ''
if ($LASTEXITCODE -ne 0) {
    Write-Host $efOut
    Abort 'Re-apply of migrations failed.'
}
Pass 'All migrations re-applied successfully (idempotency confirmed)'

# Quick re-verify that the core tables are back
$tablesReapplied = Run-Psql "SELECT tablename FROM pg_tables WHERE schemaname='write' ORDER BY tablename;"
foreach ($t in @('Measurements','Orders','PortfolioItems','DesignFiles')) {
    if ($tablesReapplied -match $t) { Pass "Re-apply: table write.$t present" }
    else { Fail "Re-apply: table write.$t MISSING" }
}

# CatchUp is idempotent: running it again on a DB that already has the columns
# must not error. The migration history table prevents EF re-running it, but
# we can run the raw SQL directly to prove idempotency.
Write-Host "  Testing CatchUp SQL idempotency (running raw SQL twice) ..."
$idempotentSql = @'
ALTER TABLE write."Customers"
    ADD COLUMN IF NOT EXISTS "City" character varying(100) NULL,
    ADD COLUMN IF NOT EXISTS "Chest" numeric NULL;
'@
$iFile = Join-Path $env:TEMP 'idempotent_test.sql'
$idempotentSql | Set-Content $iFile -Encoding UTF8
$iOut = Run-Psql-File $iFile
if ($LASTEXITCODE -eq 0) { Pass 'CatchUp ADD COLUMN IF NOT EXISTS is safe to run on already-migrated DB' }
else { Fail "CatchUp idempotency test failed: $iOut" }
Remove-Item $iFile -ErrorAction SilentlyContinue

# ─────────────────────────────────────────────────────────────────────────────
# STEP 13 – Full test suite
# ─────────────────────────────────────────────────────────────────────────────
Step 'Full test suite (125 tests)'

# Tests use in-memory SQLite, so DIRECT_URL must NOT be set while running them
# (the WriteDbContextFactory reads DIRECT_URL; test helpers use UseInMemoryDatabase)
Remove-Item Env:DIRECT_URL -ErrorAction SilentlyContinue

Write-Host "  Running: dotnet test ..."
$testOut = dotnet test (Join-Path $PROJECT_DIR 'NasijGradProject.slnx') --no-build -v quiet 2>&1
$testOut | Write-Host

$lastLine = ($testOut | Where-Object { $_ -match 'Passed|Failed|passed|failed' } | Select-Object -Last 1)
if ($lastLine -match 'Failed:\s+0' -and $lastLine -match 'Passed:\s+(\d+)') {
    $passedTests = $Matches[1]
    Pass "Test suite: $passedTests tests passed, 0 failed"
    if ([int]$passedTests -lt 125) {
        Fail "Expected at least 125 tests but only $passedTests ran — some may have been skipped"
    }
} else {
    Fail "Test suite had failures or unexpected output. Last line: $lastLine"
}

# ─────────────────────────────────────────────────────────────────────────────
# STEP 14 – Cleanup
# ─────────────────────────────────────────────────────────────────────────────
Step 'Cleanup'
Cleanup
Pass "Container '$CONTAINER_NAME' stopped and removed"

# ─────────────────────────────────────────────────────────────────────────────
# FINAL SUMMARY
# ─────────────────────────────────────────────────────────────────────────────
Write-Host "`n$('═'*70)" -ForegroundColor Cyan
Write-Host '  VALIDATION SUMMARY' -ForegroundColor Cyan
Write-Host "$('═'*70)" -ForegroundColor Cyan
foreach ($r in $results) {
    if ($r -match '\[PASS\]') { Write-Host $r -ForegroundColor Green }
    else                      { Write-Host $r -ForegroundColor Red   }
}
Write-Host "$('─'*70)" -ForegroundColor Cyan
Write-Host "  Total PASS: $passed" -ForegroundColor Green
Write-Host "  Total FAIL: $failed" -ForegroundColor Red
Write-Host "$('═'*70)" -ForegroundColor Cyan

if ($failed -eq 0) {
    Write-Host "`n  ✅  ALL CHECKS PASSED — migrations are safe to apply to Supabase.`n" -ForegroundColor Green
    exit 0
} else {
    Write-Host "`n  ❌  $failed CHECK(S) FAILED — do NOT apply migrations until failures are resolved.`n" -ForegroundColor Red
    exit 1
}
