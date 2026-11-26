USE `isp-45_dolgih_ka_oceanzdrav`;

SELECT '--- ТАБЛИЦЫ СХЕМЫ ---' AS section;
SELECT TABLE_NAME, TABLE_TYPE, TABLE_ROWS
FROM information_schema.TABLES
WHERE TABLE_SCHEMA = 'isp-45_dolgih_ka_oceanzdrav'
ORDER BY TABLE_TYPE, TABLE_NAME;

SELECT '--- СОТРУДНИКИ ---' AS section;
SELECT e.id_employee, e.full_name, e.status, r.name AS role_name, e.email, e.password
FROM employee e JOIN role r ON r.id_role = e.id_role ORDER BY e.id_employee;

SELECT '--- ПРЕПАРАТЫ (первые 10) ---' AS section;
SELECT m.id_medicine, m.name, m.price, m.discount, m.stock, m.batch_number,
       s.name AS supplier, rt.name AS release_type, m.has_analogue,
       CASE WHEN m.image_path IS NULL THEN 'нет' ELSE 'есть' END AS photo
FROM medicine m
         JOIN supplier s ON s.id_supplier = m.id_supplier
         JOIN release_type rt ON rt.id_release_type = m.id_release
ORDER BY m.id_medicine LIMIT 10;

SELECT '--- ПРЕПАРАТЫ: КОЛИЧЕСТВО ---' AS section;
SELECT COUNT(*) AS medicines,
       SUM(stock < 10) AS low_stock,
       SUM(stock = 0) AS out_of_stock,
       SUM(discount > 0) AS with_discount,
       SUM(image_path IS NOT NULL) AS with_photo,
       SUM(has_analogue = 'Да') AS with_analogue,
       SUM(id_release = (SELECT id_release_type FROM release_type WHERE name = 'По рецепту')) AS prescription_only
FROM medicine;

SELECT '--- ПОКУПКИ (СВОДКА) ---' AS section;
SELECT id_purchase, purchase_date, employee_name, client_name, client_discount,
       position_count, items_count, gross_cost, total_cost, prescription_number
FROM v_purchase_summary ORDER BY id_purchase;

SELECT '--- ПОКУПКИ: ИТОГИ ---' AS section;
SELECT COUNT(*) AS purchases, SUM(items_count) AS items, ROUND(SUM(gross_cost),2) AS gross,
       ROUND(SUM(total_cost),2) AS with_discount FROM v_purchase_summary;

SELECT '--- ПРОВЕРКА ЦЕЛОСТНОСТИ ---' AS section;
SELECT (SELECT COUNT(*) FROM employee e LEFT JOIN role r ON r.id_role=e.id_role WHERE r.id_role IS NULL) AS emp_no_role,
       (SELECT COUNT(*) FROM medicine m LEFT JOIN supplier s ON s.id_supplier=m.id_supplier WHERE s.id_supplier IS NULL) AS med_no_supplier,
       (SELECT COUNT(*) FROM medicine m LEFT JOIN release_type rt ON rt.id_release_type=m.id_release WHERE rt.id_release_type IS NULL) AS med_no_release,
       (SELECT COUNT(*) FROM purchase p LEFT JOIN employee e ON e.id_employee=p.id_employee WHERE p.id_employee IS NOT NULL AND e.id_employee IS NULL) AS purch_bad_employee,
       (SELECT COUNT(*) FROM purchase p LEFT JOIN bonus_card b ON b.id_bonus_card=p.id_bonus_card WHERE p.id_bonus_card IS NOT NULL AND b.id_bonus_card IS NULL) AS purch_bad_card,
       (SELECT COUNT(*) FROM purchase_item pi LEFT JOIN purchase p ON p.id_purchase=pi.id_purchase WHERE p.id_purchase IS NULL) AS item_no_purchase,
       (SELECT COUNT(*) FROM purchase_item pi LEFT JOIN medicine m ON m.id_medicine=pi.id_medicine WHERE m.id_medicine IS NULL) AS item_no_medicine,
       (SELECT COUNT(*) FROM prescription_item pri LEFT JOIN prescription pr ON pr.id_prescription=pri.id_prescription WHERE pr.id_prescription IS NULL) AS pr_item_no_pr;

SELECT '--- РЕЦЕПТЫ ---' AS section;
SELECT pr.number, b.full_name AS client, pr.valid_until,
       GROUP_CONCAT(m.name ORDER BY m.name SEPARATOR ', ') AS medicines
FROM prescription pr
         JOIN bonus_card b ON b.id_bonus_card = pr.id_bonus_card
         JOIN prescription_item pri ON pri.id_prescription = pr.id_prescription
         JOIN medicine m ON m.id_medicine = pri.id_medicine
GROUP BY pr.id_prescription, pr.number, b.full_name, pr.valid_until
ORDER BY pr.id_prescription;

SELECT '--- ВНЕШНИЕ КЛЮЧИ ---' AS section;
SELECT CONSTRAINT_NAME, TABLE_NAME, REFERENCED_TABLE_NAME, DELETE_RULE
FROM information_schema.KEY_COLUMN_USAGE k
         JOIN information_schema.REFERENTIAL_CONSTRAINTS r
              ON r.CONSTRAINT_NAME = k.CONSTRAINT_NAME AND r.CONSTRAINT_SCHEMA = k.TABLE_SCHEMA
WHERE k.TABLE_SCHEMA = 'isp-45_dolgih_ka_oceanzdrav' AND k.REFERENCED_TABLE_NAME IS NOT NULL
ORDER BY k.TABLE_NAME, k.CONSTRAINT_NAME;
