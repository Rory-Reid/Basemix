CREATE TABLE IF NOT EXISTS owner_update
(
    id          INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    rat_id      INTEGER NOT NULL REFERENCES rat(id),
    update_date INTEGER NULL,
    text        TEXT    NOT NULL CHECK (length(trim(text)) > 0)
);

CREATE INDEX IF NOT EXISTS owner_update_rat_id_idx ON owner_update (rat_id, update_date);
