# WinForms database authentication setup

The WinForms login and signup forms use the same MySQL `qstudyhub.users` table as the PHP application.

## 1. Create the database

From the repository root, import `QStudyHub/sql/qstudyhub.sql` into MySQL. The script creates the complete ordered schema for authentication, courses, notes, assignments, study tasks, schedules, reviewers, reviewer sets, flashcards, notifications, study sessions, activity logs, settings, goals, and progress:

```powershell
mysql -u root -p < QStudyHub/sql/qstudyhub.sql
```

## 2. Configure connection settings

The application reads these environment variables:

- `QSTUDY_DB_HOST` (default: `127.0.0.1`)
- `QSTUDY_DB_PORT` (default: `3306`)
- `QSTUDY_DB_NAME` (default: `qstudyhub`)
- `QSTUDY_DB_USER` (default: `root`)
- `QSTUDY_DB_PASSWORD` (default: empty)
- `QSTUDY_DB_CONNECTION_STRING` (optional; overrides the individual settings)

For the current PowerShell session:

```powershell
$env:QSTUDY_DB_HOST = '127.0.0.1'
$env:QSTUDY_DB_PORT = '3306'
$env:QSTUDY_DB_NAME = 'qstudyhub'
$env:QSTUDY_DB_USER = 'qstudy_app'
$env:QSTUDY_DB_PASSWORD = 'replace-with-a-local-secret'
```

Do not commit passwords or a production connection string to the repository. Prefer a MySQL account limited to the `qstudyhub` database instead of using `root`.

The schema creates referenced tables before dependent foreign keys and applies `ON DELETE CASCADE` for user-owned records. Existing installations should be backed up before applying the script; `CREATE TABLE IF NOT EXISTS` preserves existing rows, while new columns should be migrated explicitly if an older database was already created.

## Dashboard progress migration for existing databases

After backing up the database, run the idempotent migration:

```powershell
mysql -u root -p qstudyhub < QStudyHub/sql/2025-01-dashboard-progress.sql
```

For databases created from an older schedule schema, also run:

```powershell
mysql -u root -p qstudyhub < QStudyHub/sql/2026-03-schedules-compatibility.sql
```

This adds the schedule columns required by the dashboard query, including `title`, `schedule_type`, `subject`, `starts_at`, `ends_at`, and `location`.

The migration adds:

- `notes.is_completed` for notes completion progress.
- `study_planner.completed_at` for task completion history.
- `assignments.completed_at` for assignment completion history.
- `reviewers.is_read` and `reviewers.read_at` for reviewer progress.

Existing completed tasks and assignments receive the migration timestamp as a baseline `completed_at`; records that are not completed remain `NULL`. Existing read reviewers receive a baseline `read_at`. Historical completion dates cannot be reconstructed unless an activity log contains them.

If the existing `study_planner` table predates the current schema, also apply:

```powershell
mysql -u root -p qstudyhub < QStudyHub/sql/2026-01-study-planner-priority.sql
```

This adds the `study_planner.priority` column used when creating or editing planner tasks. The dashboard can read older planner rows before this migration, using `Medium` as their display priority, but task writes require the column.

For databases that are missing multiple fields such as `notes.is_pinned`, `study_planner.completed_at`, or `reviewers.is_read`, apply the complete compatibility migration instead:

```powershell
mysql -u root -p qstudyhub < QStudyHub/sql/2026-02-legacy-schema-compatibility.sql
```

This migration is safe to rerun and adds all current progress, planner, note, and reviewer columns.

It also creates the `study_sessions` and `activity_logs` tables when they are missing. These tables are required by study-time tracking, dashboard study-hour metrics, and activity logging.

The dashboard does not require the optional `flashcards` table to calculate its metrics. Flashcard features do require the complete schema script, which creates that table.

Verify the migration with:

```sql
DESCRIBE notes;
DESCRIBE study_planner;
DESCRIBE assignments;
DESCRIBE reviewers;
SELECT COUNT(*) AS completed_tasks FROM study_planner WHERE status = 'Completed' AND completed_at IS NOT NULL;
SELECT COUNT(*) AS completed_assignments FROM assignments WHERE status = 'Completed' AND completed_at IS NOT NULL;
SHOW TABLES LIKE 'study_sessions';
SHOW TABLES LIKE 'activity_logs';
```

## 3. Run the application

Start Visual Studio from the configured environment, or launch it from the same PowerShell session so the process inherits the variables. Signup creates a BCrypt password hash in `users.password_hash`; login verifies that hash and updates `users.last_login`.

## 4. Application data folders

Reviewer uploads are copied into folders beneath the application directory:

```text
Uploads/
  Reviewers/
  Notes/
  ProfilePictures/
```

The WinForms application creates `Uploads/Reviewers` automatically on the first reviewer upload. Ensure the application process has write access to its directory. Database records store only generated relative paths and original file names.

## Repository coverage

- `Repositories.cs`: notes, assignments, reviewers, planner compatibility, courses, and dashboard summary.
- `ExtendedRepositories.cs`: flashcards, schedules, notifications, and study sessions.
- `CompleteRepositories.cs`: full course CRUD, study-task filtering/CRUD, assignment CRUD, settings, goals, and activity logs.
- `DatabaseManager.cs`: transaction wrapper for multi-step operations.

All repository methods use parameterized MySqlConnector commands, async I/O, and user ownership predicates for user-scoped data.

## 5. Implemented application layers

- `Models/DomainModels.cs` contains shared immutable records.
- `Repositories/Repositories.cs` contains asynchronous parameterized MySQL repositories.
- `Services/` contains account, notes, reviewers, analytics, notifications, activity logging, and search services.
- `Utilities/` contains session state, validation, file storage, and application-service composition.
- `Forms/ProductivityForms.cs` contains functional module forms opened from the existing dashboard navigation.

The dashboard continues to use its existing designer-managed layout. At runtime it loads live summary values and uses the existing search box for cross-module search. Apply the SQL script before opening the new modules so the added columns and tables exist.
