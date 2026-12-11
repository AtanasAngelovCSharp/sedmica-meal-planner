-- Recipe categories (2026-12-11).
-- Run once in Supabase: Dashboard -> SQL Editor -> New query -> paste -> Run.
-- Safe to run more than once. Older app versions ignore the new column.
--
-- Values (the app translates them):
--   salad   = Салата
--   starter = Предястие (soups too)
--   main    = Основно
--   dessert = Десерт
--   sauce   = Сосове / Дресинг / Марината
-- NULL = no category.

alter table recipes add column if not exists category text;

alter table recipes drop constraint if exists recipes_category_check;
alter table recipes add constraint recipes_category_check
  check (category is null or category in ('salad', 'starter', 'main', 'dessert', 'sauce'));

-- Categories for the built-in (global) recipes.
update recipes set category = 'salad' where household_id is null and name in (
  'Шопска Салата Оригинал',
  'Класическа овчарска салата',
  'Салата Снежанка',
  'Класическа зеле и моркови салата',
  'Салата от печено цвекло'
);

update recipes set category = 'starter' where household_id is null and name in (
  'Шкембе чорба с прясно мляко',
  'Пилешка супа с фиде и застройка',
  'Класически Български Таратор'
);

update recipes set category = 'main' where household_id is null and name in (
  'Класически пържени кюфтета',
  'Класическа мусака с картофи и кайма',
  'Пълнени чушки с кайма, ориз и бял сос',
  'Кебапчета',
  'Боб яхнията на баба',
  'Свински пържоли на тиган',
  'Лек зеленчуков гювеч',
  'Вкусна леща яхния',
  'Пиле с картофи на фурна по селски',
  'Зелеви сарми с кайма и ориз',
  'Перфектната скумрия на скара',
  'Ориз със спанак',
  'Пиле с ориз - класическа рецепта'
);

-- Check: every built-in recipe should now have a category (expect 0 rows).
select id, name from recipes where household_id is null and category is null;
