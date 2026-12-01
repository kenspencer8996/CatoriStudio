-- Catori Studio database migration.
-- Stores named robot poses directly in ViewLayoutItem.ItemDataJson.
PRAGMA foreign_keys = OFF;
BEGIN IMMEDIATE TRANSACTION;

ALTER TABLE ViewLayoutItem RENAME COLUMN WPFPath TO ItemDataJson;

UPDATE ViewLayoutItem
SET ItemDataJson = (
    SELECT json_group_array(
        json_object(
            'PoseName', COALESCE(rp.PoseName, ''),
            'Angles', json(COALESCE(rp.Pose, '[]'))
        )
    )
    FROM RobotPose rp
    WHERE rp.ViewLayoutItemId = ViewLayoutItem.ViewLayoutItemId
)
WHERE lower(ItemType) = 'robot'
  AND EXISTS (
      SELECT 1 FROM RobotPose rp
      WHERE rp.ViewLayoutItemId = ViewLayoutItem.ViewLayoutItemId
  );

DROP TABLE RobotPose;

COMMIT;
PRAGMA foreign_keys = ON;

SELECT ViewLayoutItemId, ItemName, ItemDataJson
FROM ViewLayoutItem
WHERE lower(ItemType) = 'robot';
