-- =====================================================================
--  ООО «ОкеанЗдрав» — информационная система для сотрудников аптеки
--  Демонстрационный экзамен, Сессия 1 (задание 3)
--  СУБД: MySQL 8.0
--  Схема: isp-45_dolgih_ka_oceanzdrav
--  Структура приведена к третьей нормальной форме (3НФ)
-- =====================================================================

DROP DATABASE IF EXISTS `isp-45_dolgih_ka_oceanzdrav`;
CREATE DATABASE `isp-45_dolgih_ka_oceanzdrav`
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;
USE `isp-45_dolgih_ka_oceanzdrav`;

-- ---------------------------------------------------------------------
-- Роли пользователей (Фармацевт, Администратор)
-- ---------------------------------------------------------------------
CREATE TABLE role (
    id_role INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name    VARCHAR(50)  NOT NULL,
    CONSTRAINT pk_role PRIMARY KEY (id_role),
    CONSTRAINT uq_role_name UNIQUE (name)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Сотрудники (учётные записи приложения)
-- ---------------------------------------------------------------------
CREATE TABLE employee (
    id_employee INT UNSIGNED NOT NULL AUTO_INCREMENT,
    full_name   VARCHAR(150) NOT NULL,
    status      VARCHAR(50)  NOT NULL,
    phone       VARCHAR(20)  NOT NULL,
    email       VARCHAR(100) NOT NULL,
    password    VARCHAR(100) NOT NULL,
    id_role     INT UNSIGNED NOT NULL,
    CONSTRAINT pk_employee PRIMARY KEY (id_employee),
    CONSTRAINT uq_employee_email UNIQUE (email),
    CONSTRAINT fk_employee_role FOREIGN KEY (id_role)
        REFERENCES role (id_role) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Поставщики
-- ---------------------------------------------------------------------
CREATE TABLE supplier (
    id_supplier INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name        VARCHAR(150) NOT NULL,
    CONSTRAINT pk_supplier PRIMARY KEY (id_supplier),
    CONSTRAINT uq_supplier_name UNIQUE (name)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Вид отпуска лекарственного средства
-- ---------------------------------------------------------------------
CREATE TABLE release_type (
    id_release_type       INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name                  VARCHAR(50)  NOT NULL,
    requires_prescription TINYINT(1)   NOT NULL,
    CONSTRAINT pk_release_type PRIMARY KEY (id_release_type),
    CONSTRAINT uq_release_type_name UNIQUE (name),
    CONSTRAINT chk_release_type_requires CHECK (requires_prescription IN (0, 1))
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Лекарственные препараты
-- ---------------------------------------------------------------------
CREATE TABLE medicine (
    id_medicine  INT UNSIGNED   NOT NULL AUTO_INCREMENT,
    name         VARCHAR(150)   NOT NULL,
    price        DECIMAL(10, 2) NOT NULL,
    discount     DECIMAL(5, 4)  NOT NULL DEFAULT 0,
    stock        INT            NOT NULL DEFAULT 0,
    batch_number VARCHAR(30)    NOT NULL,
    image_path   VARCHAR(255)   NULL,
    has_analogue ENUM('Да', 'Нет') NULL,
    id_supplier  INT UNSIGNED   NOT NULL,
    id_release   INT UNSIGNED   NOT NULL,
    CONSTRAINT pk_medicine PRIMARY KEY (id_medicine),
    CONSTRAINT uq_medicine_name UNIQUE (name),
    CONSTRAINT uq_medicine_batch UNIQUE (batch_number),
    CONSTRAINT chk_medicine_price CHECK (price >= 0),
    CONSTRAINT chk_medicine_discount CHECK (discount >= 0 AND discount <= 1),
    CONSTRAINT chk_medicine_stock CHECK (stock >= 0),
    CONSTRAINT fk_medicine_supplier FOREIGN KEY (id_supplier)
        REFERENCES supplier (id_supplier) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_medicine_release FOREIGN KEY (id_release)
        REFERENCES release_type (id_release_type) ON UPDATE CASCADE ON DELETE RESTRICT,
    INDEX ix_medicine_supplier (id_supplier),
    INDEX ix_medicine_release (id_release)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Бонусные карты клиентов
-- ---------------------------------------------------------------------
CREATE TABLE bonus_card (
    id_bonus_card INT UNSIGNED  NOT NULL AUTO_INCREMENT,
    full_name     VARCHAR(150)  NOT NULL,
    phone         VARCHAR(20)   NOT NULL,
    email         VARCHAR(100)  NOT NULL,
    discount      DECIMAL(5, 4) NOT NULL DEFAULT 0,
    CONSTRAINT pk_bonus_card PRIMARY KEY (id_bonus_card),
    CONSTRAINT uq_bonus_card_phone UNIQUE (phone),
    CONSTRAINT uq_bonus_card_email UNIQUE (email),
    CONSTRAINT chk_bonus_card_discount CHECK (discount >= 0 AND discount <= 1)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Покупки (заказы). Сотрудник может быть не указан для исторических
-- записей, перенесённых из прежней системы.
-- ---------------------------------------------------------------------
CREATE TABLE purchase (
    id_purchase         INT UNSIGNED NOT NULL AUTO_INCREMENT,
    purchase_date       DATE         NOT NULL,
    id_employee         INT UNSIGNED NULL,
    id_bonus_card       INT UNSIGNED NULL,
    prescription_number VARCHAR(30)  NULL,
    comment             VARCHAR(255) NULL,
    CONSTRAINT pk_purchase PRIMARY KEY (id_purchase),
    CONSTRAINT fk_purchase_employee FOREIGN KEY (id_employee)
        REFERENCES employee (id_employee) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_purchase_bonus_card FOREIGN KEY (id_bonus_card)
        REFERENCES bonus_card (id_bonus_card) ON UPDATE CASCADE ON DELETE RESTRICT,
    INDEX ix_purchase_employee (id_employee),
    INDEX ix_purchase_card (id_bonus_card),
    INDEX ix_purchase_date (purchase_date)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Позиции покупки
-- ---------------------------------------------------------------------
CREATE TABLE purchase_item (
    id_purchase_item INT UNSIGNED   NOT NULL AUTO_INCREMENT,
    id_purchase      INT UNSIGNED   NOT NULL,
    id_medicine      INT UNSIGNED   NOT NULL,
    quantity         INT UNSIGNED   NOT NULL,
    unit_price       DECIMAL(10, 2) NOT NULL,
    CONSTRAINT pk_purchase_item PRIMARY KEY (id_purchase_item),
    CONSTRAINT uq_purchase_item UNIQUE (id_purchase, id_medicine),
    CONSTRAINT chk_purchase_item_quantity CHECK (quantity > 0),
    CONSTRAINT chk_purchase_item_price CHECK (unit_price >= 0),
    CONSTRAINT fk_purchase_item_purchase FOREIGN KEY (id_purchase)
        REFERENCES purchase (id_purchase) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_purchase_item_medicine FOREIGN KEY (id_medicine)
        REFERENCES medicine (id_medicine) ON UPDATE CASCADE ON DELETE RESTRICT,
    INDEX ix_purchase_item_medicine (id_medicine)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Рецепты
-- ---------------------------------------------------------------------
CREATE TABLE prescription (
    id_prescription INT UNSIGNED NOT NULL AUTO_INCREMENT,
    number          VARCHAR(30)  NOT NULL,
    id_bonus_card   INT UNSIGNED NOT NULL,
    valid_until     DATE         NOT NULL,
    CONSTRAINT pk_prescription PRIMARY KEY (id_prescription),
    CONSTRAINT uq_prescription_number UNIQUE (number),
    CONSTRAINT fk_prescription_card FOREIGN KEY (id_bonus_card)
        REFERENCES bonus_card (id_bonus_card) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Состав рецепта (рецепт выписан на одно или несколько средств)
-- ---------------------------------------------------------------------
CREATE TABLE prescription_item (
    id_prescription_item INT UNSIGNED NOT NULL AUTO_INCREMENT,
    id_prescription      INT UNSIGNED NOT NULL,
    id_medicine          INT UNSIGNED NOT NULL,
    CONSTRAINT pk_prescription_item PRIMARY KEY (id_prescription_item),
    CONSTRAINT uq_prescription_item UNIQUE (id_prescription, id_medicine),
    CONSTRAINT fk_prescription_item_prescription FOREIGN KEY (id_prescription)
        REFERENCES prescription (id_prescription) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_prescription_item_medicine FOREIGN KEY (id_medicine)
        REFERENCES medicine (id_medicine) ON UPDATE CASCADE ON DELETE RESTRICT,
    INDEX ix_prescription_item_medicine (id_medicine)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Представление: сводка по покупкам с учётом индивидуальной скидки клиента
-- ---------------------------------------------------------------------
CREATE VIEW v_purchase_summary AS
SELECT p.id_purchase,
       p.purchase_date,
       p.prescription_number,
       p.comment,
       COALESCE(e.full_name, '—')          AS employee_name,
       COALESCE(b.full_name, '—')          AS client_name,
       COALESCE(b.discount, 0)             AS client_discount,
       COUNT(pi.id_purchase_item)          AS position_count,
       COALESCE(SUM(pi.quantity), 0)       AS items_count,
       COALESCE(SUM(pi.quantity * pi.unit_price), 0) AS gross_cost,
       ROUND(COALESCE(SUM(pi.quantity * pi.unit_price), 0)
                 * (1 - COALESCE(b.discount, 0)), 2) AS total_cost
FROM purchase p
         LEFT JOIN employee e ON e.id_employee = p.id_employee
         LEFT JOIN bonus_card b ON b.id_bonus_card = p.id_bonus_card
         LEFT JOIN purchase_item pi ON pi.id_purchase = p.id_purchase
GROUP BY p.id_purchase, p.purchase_date, p.prescription_number, p.comment,
         e.full_name, b.full_name, b.discount;

-- ---------------------------------------------------------------------
-- Представление: состав покупки с расчётом строки и скидкой клиента
-- ---------------------------------------------------------------------
CREATE VIEW v_purchase_item_detail AS
SELECT pi.id_purchase_item,
       pi.id_purchase,
       pi.id_medicine,
       m.name                               AS medicine_name,
       pi.quantity,
       pi.unit_price,
       pi.quantity * pi.unit_price          AS gross_cost,
       ROUND(pi.quantity * pi.unit_price * (1 - COALESCE(b.discount, 0)), 2) AS line_cost,
       r.name                               AS release_type,
       s.name                               AS supplier_name,
       m.batch_number,
       m.has_analogue,
       m.image_path
FROM purchase_item pi
         JOIN medicine m ON m.id_medicine = pi.id_medicine
         JOIN release_type r ON r.id_release_type = m.id_release
         JOIN supplier s ON s.id_supplier = m.id_supplier
         JOIN purchase p ON p.id_purchase = pi.id_purchase
         LEFT JOIN bonus_card b ON b.id_bonus_card = p.id_bonus_card;

-- ---------------------------------------------------------------------
-- Представление: препараты для списка в приложении
-- ---------------------------------------------------------------------
CREATE VIEW v_medicine_card AS
SELECT m.id_medicine,
       m.name,
       m.price,
       m.discount,
       m.stock,
       m.batch_number,
       m.image_path,
       COALESCE(m.has_analogue, '—') AS has_analogue,
       m.has_analogue AS analogue_flag,
       s.name                        AS supplier_name,
       r.name                        AS release_type,
       r.requires_prescription
FROM medicine m
         JOIN supplier s ON s.id_supplier = m.id_supplier
         JOIN release_type r ON r.id_release_type = m.id_release;
