-- Explicit local demo seed. Stable IDs make repeated runs safe.
BEGIN;
INSERT INTO "VerificationCases" ("Id", "FirstName", "LastName", "Patronymic", "DateOfBirth", "CreatedAt", "Status")
SELECT
    md5('verificationhub-demo-seed-v1:' || n::text)::uuid,
    (ARRAY['Алина', 'Борис', 'Вера', 'Глеб', 'Дарья', 'Егор', 'Жанна', 'Илья', 'Кира', 'Лев'])[(n - 1) % 10 + 1],
    'Демо' || (ARRAY['лес', 'бор', 'луг', 'яр', 'гор', 'реч', 'озер', 'ветр', 'свет', 'зар',
                     'сосн', 'берез', 'клен', 'дуб', 'поль', 'степ', 'снег', 'лед', 'звезд', 'облак'])[(n - 1) / 10 + 1] || 'ов',
    NULL,
    DATE '1970-01-01' + ((n * 137) % 12000),
    CURRENT_TIMESTAMP - n * INTERVAL '3 hours',
    'Draft'
FROM generate_series(1, 200) AS series(n)
ON CONFLICT ("Id") DO NOTHING;
COMMIT;
