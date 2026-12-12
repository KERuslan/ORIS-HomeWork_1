ALTER TABLE resources ADD COLUMN IF NOT EXISTS hex text NOT NULL DEFAULT '';
ALTER TABLE resources ADD COLUMN IF NOT EXISTS hexdetails text NOT NULL DEFAULT '';
UPDATE resources SET hex=CASE icon WHEN 'wood' THEN 'forest' WHEN 'brick' THEN 'hills' WHEN 'wool' THEN 'pasture' WHEN 'grain' THEN 'fields' WHEN 'ore' THEN 'mountains' ELSE 'sand' END WHERE hex='';
UPDATE resources SET hexdetails='Если выпал номер этого гекса, каждое соседнее поселение получает одну карту сырья, а город — две. Гекс с разбойником не приносит сырья.' WHERE hexdetails='';
INSERT INTO resources(name,terrain,description,details,icon,hex,hexdetails)
SELECT 'Пустыня','Пустыня','Не приносит сырья. Здесь начинает игру разбойник.','Пустыня — единственный тип суши, который не производит ресурс. В начале партии на неё ставят разбойника.','desert','sand','На пустыню не кладут номерной жетон. В базовой игре одна пустыня, с дополнением на 5–6 игроков — две.'
WHERE NOT EXISTS (SELECT 1 FROM resources WHERE icon='desert');
