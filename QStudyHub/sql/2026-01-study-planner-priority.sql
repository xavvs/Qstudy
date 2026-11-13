-- Run once on existing QStudy Hub databases created before priority was added.
-- Back up the database before applying this migration.

ALTER TABLE study_planner
	ADD COLUMN priority ENUM('Low', 'Medium', 'High') NOT NULL DEFAULT 'Medium' AFTER due_date;

CREATE INDEX idx_study_planner_user_due_date
	ON study_planner (user_id, due_date);
