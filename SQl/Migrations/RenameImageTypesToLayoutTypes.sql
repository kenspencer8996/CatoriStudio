-- Catori Studio database migration only.
-- Run against a Studio database containing the two old Image* tables.
-- The two preflight queries must each return one row before continuing.

SELECT name
FROM sqlite_schema
WHERE type = 'table' AND name = 'ImageItemType';

SELECT name
FROM sqlite_schema
WHERE type = 'table' AND name = 'ImageMajorItemType';

PRAGMA foreign_keys = OFF;
BEGIN IMMEDIATE TRANSACTION;

ALTER TABLE ImageItemType RENAME TO LayoutItemType;
ALTER TABLE LayoutItemType
    RENAME COLUMN ImageItemTypeId TO LayoutItemTypeId;

ALTER TABLE ImageMajorItemType RENAME TO LayoutMajorItemType;
ALTER TABLE LayoutMajorItemType
    RENAME COLUMN ImageMajorItemTypeId TO LayoutMajorItemTypeId;

COMMIT;
PRAGMA foreign_keys = ON;

-- Verification
SELECT name, sql
FROM sqlite_schema
WHERE type = 'table'
  AND name IN ('LayoutItemType', 'LayoutMajorItemType')
ORDER BY name;

PRAGMA table_info(LayoutItemType);
PRAGMA table_info(LayoutMajorItemType);
