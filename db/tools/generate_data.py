"""Формирование SQL-файла импорта данных аптеки из xlsx заказчика."""
import os
import re
import datetime
import openpyxl

BASE = r"C:\Users\Admin\Desktop\задание 3\Сессия 1"
OUT = r"C:\Users\Admin\Desktop\session_3\db\02_data.sql"


def q(value):
    if value is None:
        return "NULL"
    return "'" + str(value).replace("\\", "\\\\").replace("'", "''") + "'"


def s(value):
    if value is None:
        return None
    return re.sub(r"\s+", " ", str(value)).strip() or None


def rows_of(path, sheet=0):
    wb = openpyxl.load_workbook(path, data_only=True)
    ws = wb.worksheets[sheet]
    data = []
    for row in ws.iter_rows(values_only=True):
        if all(c is None or str(c).strip() == "" for c in row):
            continue
        data.append(row)
    wb.close()
    return data[0], data[1:]


problems = []
report = []

def check(condition, message):
    if not condition:
        problems.append(message)
        report.append("ОШИБКА: " + message)


# ---------------------------------------------------------------- сотрудники
head, rows = rows_of(os.path.join(BASE, "Сотрудники_import.xlsx"))
employees = []
for r in rows:
    fio, status, phone, email, pwd = s(r[0]), s(r[1]), s(r[2]), s(r[3]), s(r[4])
    employees.append((fio, status, phone, email, pwd))

ROLE_OF_STATUS = {"Главный фармацевт": "Администратор", "Фармацевт": "Фармацевт"}
roles = ["Администратор", "Фармацевт"]
for e in employees:
    check(e[1] in ROLE_OF_STATUS, f"неизвестный статус сотрудника: {e[1]}")

# ---------------------------------------------------------------- препараты
head, rows = rows_of(os.path.join(BASE, "Import", "Препарат_import.xlsx"))
suppliers, releases = [], []
medicines = []
for r in rows:
    name, price, disc, stock, batch, supplier, release, image, analogue = (
        s(r[0]), r[1], r[2], r[3], s(r[4]), s(r[5]), s(r[6]), s(r[7]), s(r[8]))
    if supplier not in suppliers:
        suppliers.append(supplier)
    if release not in releases:
        releases.append(release)
    medicines.append({
        "name": name,
        "price": float(price),
        "discount": float(disc) if disc not in (None, "") else 0.0,
        "stock": int(stock) if stock not in (None, "") else 0,
        "batch": batch,
        "supplier": supplier,
        "release": release,
        "image": image,
        "analogue": analogue,
    })

# ---------------------------------------------------------------- бонусные карты
head, rows = rows_of(os.path.join(BASE, "Бонусные карты_import.xlsx"))
cards = []
for r in rows:
    fio, phone, email, disc = s(r[0]), s(r[1]), s(r[2]), r[3]
    cards.append({
        "fio": fio,
        "phone": phone,
        "email": email,
        "discount": float(disc) if disc not in (None, "") else 0.0,
    })

# проверка дублей телефонов и почты (уникальные ограничения)
for key, label in (("phone", "телефон"), ("email", "почта")):
    seen = {}
    for index, card in enumerate(cards, 1):
        value = card[key]
        if value in seen:
            problems.append(f"дубль {label} у карт {seen[value]} и {index}: {value}")
        else:
            seen[value] = index

cards_by_name = {c["fio"]: index for index, c in enumerate(cards, 1)}
med_by_name = {m["name"]: index for index, m in enumerate(medicines, 1)}

# ---------------------------------------------------------------- покупки
head, rows = rows_of(os.path.join(BASE, "Покупка_import.xlsx"))
purchases = []
for r in rows:
    date, items_raw, client, prescription = r[0], s(r[1]), s(r[2]), s(r[3])
    items = []
    for part in str(items_raw).split(","):
        part = part.strip()
        match = re.match(r"^(.*?)\s+(\d+)$", part)
        check(match is not None, f"не разобрана позиция покупки: {part!r}")
        if match:
            name = match.group(1).strip()
            check(name in med_by_name, f"препарат отсутствует в справочнике: {name!r}")
            items.append((name, int(match.group(2))))
    if client:
        check(client in cards_by_name, f"клиент отсутствует среди бонусных карт: {client!r}")
    prescriptions = None
    if prescription not in (None, ""):
        prescriptions = s(str(prescription))
    purchases.append({
        "date": date,
        "items": items,
        "client": client,
        "prescription": prescriptions,
    })

# ---------------------------------------------------------------- рецепты
head, rows = rows_of(os.path.join(BASE, "Рецепт_import.xlsx"))
prescriptions = []
for r in rows:
    number, meds_raw, fio, valid = s(r[0]), s(r[1]), s(r[2]), r[3]
    meds = [m.strip() for m in str(meds_raw).split(",") if m.strip()]
    for name in meds:
        check(name in med_by_name, f"рецепт {number}: препарат отсутствует: {name!r}")
    check(fio in cards_by_name, f"рецепт {number}: клиент отсутствует среди карт: {fio!r}")
    prescriptions.append({"number": number, "meds": meds, "fio": fio, "valid": valid})

prescription_numbers = {p["number"] for p in prescriptions}
for purchase in purchases:
    if purchase["prescription"]:
        check(purchase["prescription"] in prescription_numbers,
              f"покупка от {purchase['date']}: номер рецепта не найден: {purchase['prescription']}")

if problems:
    print("НАЙДЕНЫ ПРОБЛЕМЫ:")
    for p in problems[:40]:
        print("  -", p)
    raise SystemExit("импорт остановлен, исправьте данные")

# ---------------------------------------------------------------- SQL
lines = []
add = lines.append
add("-- =====================================================================")
add("--  Импорт данных заказчика в схему isp-45_dolgih_ka_oceanzdrav")
add("--  Источники: Сотрудники_import.xlsx, Препарат_import.xlsx,")
add("--             Бонусные карты_import.xlsx, Покупка_import.xlsx,")
add("--             Рецепт_import.xlsx")
add(f"--  Сформировано: {datetime.datetime.now():%d.%m.%Y %H:%M}")
add("-- =====================================================================")
add("USE `isp-45_dolgih_ka_oceanzdrav`;")
add("START TRANSACTION;")
add("")

add("-- Роли")
add("INSERT INTO role (id_role, name) VALUES")
add(",\n".join(f"    ({i + 1}, {q(n)})" for i, n in enumerate(roles)) + ";")
add("")

add("-- Сотрудники")
add("INSERT INTO employee (id_employee, full_name, status, phone, email, password, id_role) VALUES")
values = []
for index, (fio, status, phone, email, pwd) in enumerate(employees, 1):
    role_id = roles.index(ROLE_OF_STATUS[status]) + 1
    values.append(f"    ({index}, {q(fio)}, {q(status)}, {q(phone)}, {q(email)}, {q(pwd)}, {role_id})")
add(",\n".join(values) + ";")
add("")

add("-- Поставщики")
add("INSERT INTO supplier (id_supplier, name) VALUES")
add(",\n".join(f"    ({i + 1}, {q(n)})" for i, n in enumerate(suppliers)) + ";")
add("")

add("-- Виды отпуска")
add("INSERT INTO release_type (id_release_type, name, requires_prescription) VALUES")
release_values = []
for i, name in enumerate(releases, 1):
    requires = 1 if name == "По рецепту" else 0
    release_values.append(f"    ({i}, {q(name)}, {requires})")
add(",\n".join(release_values) + ";")
add("")

add("-- Препараты")
add("INSERT INTO medicine (id_medicine, name, price, discount, stock, batch_number,")
add("                      image_path, has_analogue, id_supplier, id_release) VALUES")
values = []
for index, m in enumerate(medicines, 1):
    values.append(
        "    ({id}, {name}, {price:.2f}, {disc:.4f}, {stock}, {batch}, {image}, {analogue}, {sup}, {rel})".format(
            id=index, name=q(m["name"]), price=m["price"], disc=m["discount"],
            stock=m["stock"], batch=q(m["batch"]), image=q(m["image"]),
            analogue=q(m["analogue"]), sup=suppliers.index(m["supplier"]) + 1,
            rel=releases.index(m["release"]) + 1))
add(",\n".join(values) + ";")
add("")

add("-- Бонусные карты")
add("INSERT INTO bonus_card (id_bonus_card, full_name, phone, email, discount) VALUES")
values = []
for index, c in enumerate(cards, 1):
    values.append(f"    ({index}, {q(c['fio'])}, {q(c['phone'])}, {q(c['email'])}, {c['discount']:.4f})")
add(",\n".join(values) + ";")
add("")

add("-- Рецепты")
add("INSERT INTO prescription (id_prescription, number, id_bonus_card, valid_until) VALUES")
values = []
for index, p in enumerate(prescriptions, 1):
    valid = p["valid"]
    if isinstance(valid, (datetime.datetime, datetime.date)):
        valid = valid.strftime("%Y-%m-%d")
    else:
        valid = str(valid)[:10]
    values.append(f"    ({index}, {q(p['number'])}, {cards_by_name[p['fio']]}, '{valid}')")
add(",\n".join(values) + ";")
add("")

add("-- Состав рецептов")
add("INSERT INTO prescription_item (id_prescription, id_medicine) VALUES")
values = []
for index, p in enumerate(prescriptions, 1):
    for name in p["meds"]:
        values.append(f"    ({index}, {med_by_name[name]})")
add(",\n".join(values) + ";")
add("")

add("-- Покупки")
add("INSERT INTO purchase (id_purchase, purchase_date, id_employee, id_bonus_card,")
add("                      prescription_number, comment) VALUES")
values = []
for index, p in enumerate(purchases, 1):
    date = p["date"]
    date = date.strftime("%Y-%m-%d") if isinstance(date, (datetime.datetime, datetime.date)) else str(date)[:10]
    card = cards_by_name[p["client"]] if p["client"] else None
    values.append(
        f"    ({index}, '{date}', NULL, {q(card) if card else 'NULL'}, "
        f"{q(p['prescription'])}, NULL)")
add(",\n".join(values) + ";")
add("")

add("-- Позиции покупок")
add("INSERT INTO purchase_item (id_purchase, id_medicine, quantity, unit_price) VALUES")
values = []
for index, p in enumerate(purchases, 1):
    for name, qty in p["items"]:
        price = medicines[med_by_name[name] - 1]["price"]
        values.append(f"    ({index}, {med_by_name[name]}, {qty}, {price:.2f})")
add(",\n".join(values) + ";")
add("")

add("COMMIT;")
add("")
add("-- Контрольные суммы импорта")
add("SELECT 'role' AS entity, COUNT(*) AS rows_loaded FROM role")
add("UNION ALL SELECT 'employee', COUNT(*) FROM employee")
add("UNION ALL SELECT 'supplier', COUNT(*) FROM supplier")
add("UNION ALL SELECT 'release_type', COUNT(*) FROM release_type")
add("UNION ALL SELECT 'medicine', COUNT(*) FROM medicine")
add("UNION ALL SELECT 'bonus_card', COUNT(*) FROM bonus_card")
add("UNION ALL SELECT 'prescription', COUNT(*) FROM prescription")
add("UNION ALL SELECT 'prescription_item', COUNT(*) FROM prescription_item")
add("UNION ALL SELECT 'purchase', COUNT(*) FROM purchase")
add("UNION ALL SELECT 'purchase_item', COUNT(*) FROM purchase_item;")

with open(OUT, "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(lines) + "\n")

print("сотрудники:", len(employees))
print("поставщики:", len(suppliers), suppliers)
print("виды отпуска:", releases)
print("препараты:", len(medicines),
      "| без фото:", sum(1 for m in medicines if not m["image"]),
      "| без аналога:", sum(1 for m in medicines if not m["analogue"]))
print("бонусные карты:", len(cards), "| со скидкой:", sum(1 for c in cards if c["discount"]))
print("рецепты:", len(prescriptions), "| позиций рецептов:", sum(len(p["meds"]) for p in prescriptions))
print("покупки:", len(purchases), "| позиций покупок:", sum(len(p["items"]) for p in purchases))
print("SQL записан:", OUT)

# справочная информация
if suppliers:
    print("\nПрепаратов по поставщикам:")
    for sup in suppliers:
        print(f"  {sup}: {sum(1 for m in medicines if m['supplier'] == sup)}")
