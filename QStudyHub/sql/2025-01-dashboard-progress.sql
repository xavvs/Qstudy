-- QStudy Hub dashboard progress migration
-- Run once against an existing QStudyHub database.
-- The INFORMATION_SCHEMA checks make this script safe to rerun.

SET @db_name = DATABASE();

SET @sql = (
	SELECT IF(
		EXISTS (
			SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
			WHERE TABLE_SCHEMA = @db_name AND TABLE_NAME = 'notes' AND COLUMN_NAME = 'is_completed'
		),
		'SELECT 1',
		'ALTER TABLE notes ADD COLUMN is_completed TINYINT(1) NOT NULL DEFAULT 0'
	)
);
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @sql = (
	SELECT IF(
		EXISTS (
			SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
			WHERE TABLE_SCHEMA = @db_name AND TABLE_NAME = 'study_planner' AND COLUMN_NAME = 'completed_at'
		),
		'SELECT 1',
		'ALTER TABLE study_planner ADD COLUMN completed_at DATETIME NULL'
	)
);
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @sql = (
	SELECT IF(
		EXISTS (
			SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
			WHERE TABLE_SCHEMA = @db_name AND TABLE_NAME = 'assignments' AND COLUMN_NAME = 'completed_at'
		),
		'SELECT 1',
		'ALTER TABLE assignments ADD COLUMN completed_at DATETIME NULL'
	)
);
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @sql = (
	SELECT IF(
		EXISTS (
			SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
			WHERE TABLE_SCHEMA = @db_name AND TABLE_NAME = 'reviewers' AND COLUMN_NAME = 'is_read'
		),
		'SELECT 1',
		'ALTER TABLE reviewers ADD COLUMN is_read TINYINT(1) NOT NULL DEFAULT 0'
	)
);
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @sql = (
	SELECT IF(
		EXISTS (
			SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
			WHERE TABLE_SCHEMA = @db_name AND TABLE_NAME = 'reviewers' AND COLUMN_NAME = 'read_at'
		),
		'SELECT 1',
		'ALTER TABLE reviewers ADD COLUMN read_at DATETIME NULL'
	)
);
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;

-- Preserve consistency for existing completed records.
UPDATE study_planner SET completed_at = COALESCE(completed_at, CURRENT_TIMESTAMP) WHERE status = 'Completed';
UPDATE assignments SET completed_at = COALESCE(completed_at, CURRENT_TIMESTAMP) WHERE status = 'Completed';
UPDATE study_planner SET completed_at = NULL WHERE status <> 'Completed';
UPDATE assignments SET completed_at = NULL WHERE status <> 'Completed';
UPDATE reviewers SET read_at = COALESCE(read_at, CURRENT_TIMESTAMP) WHERE is_read = 1;
UPDATE reviewers SET read_at = NULL WHERE is_read = 0;
