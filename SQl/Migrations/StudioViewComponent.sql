CREATE TABLE IF NOT EXISTS StudioViewComponent (
    StudioLayoutComponentId INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL COLLATE NOCASE UNIQUE,
    ImagePath TEXT NOT NULL,
    Description TEXT NULL,
    InitialWidth REAL NOT NULL DEFAULT 100 CHECK (InitialWidth > 0),
    InitialHeight REAL NOT NULL DEFAULT 100 CHECK (InitialHeight > 0)
);

CREATE TABLE IF NOT EXISTS ViewComponentAssignment (
    ViewLayoutItemId INTEGER PRIMARY KEY,
    StudioLayoutComponentId INTEGER NOT NULL,
    FOREIGN KEY(ViewLayoutItemId) REFERENCES ViewLayoutItem(ViewLayoutItemId) ON DELETE CASCADE,
    FOREIGN KEY(StudioLayoutComponentId) REFERENCES StudioViewComponent(StudioLayoutComponentId) ON DELETE CASCADE
);
