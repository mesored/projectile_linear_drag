# Роли тройки — цикл лабораторных

**Дисциплина:** Виртуальный физический эксперимент<br>
**Репозиторий GitHub:** https://github.com/mesored/projectile_linear_drag<br>
**Состав:** Агафонов Герман Николаевич, Басинский Егор Денисович, Зуевич Владислав Романович

## Цикл (3 лабораторные)

| Лабораторная | Тема | Агафонов Герман | Басинский Егор | Зуевич Владислав |
|---|---|---|---|---|
| 1-я в цикле | «Радиоактивный распад» ([radioactive_decay](https://github.com/gerrywassaphomie/radioactive_decay)) | TL | Core | UI |
| 2-я в цикле | «Бросок с линейным сопротивлением воздуха» (вариант 4) | UI | TL | Core |
| 3-я в цикле | Будет определена | Core | UI | TL |

Роли: **TL** — тимлид · **Core** — модель/solver · **UI** — Avalonia/графики

## Текущая лабораторная (на защиту)

| ФИО | GitHub | Роль | Основные PR / ветки | Что демонстрирую на защите |
|---|---|---|---|---|
| Басинский Егор Денисович | `mesored` | TL | `lab-4/docs-team-roles`, `lab-4/solution-skeleton`, `lab-4/integration` | Структуру solution, `CreateEngine()`, связь слоёв, merge и распределение задач |
| Зуевич Владислав Романович | `VladislavZuevich` | Core | `lab-4/core-linear-drag` | `GetDerivatives`, RK4, выбор `dt`, что проверяют тесты |
| Агафонов Герман Николаевич | `gerrywassaphomie` | UI | `lab-4/ui-avalonia` | Чтение параметров, `UpdatePlot`, почему в Click нет solver |

## Зоны ответственности

| Роль | Типичные файлы | Не делает |
|---|---|---|
| TL | `VirtualLab.sln`, Composition Root, интеграция Export, `VirtualLab.Integration.Tests`, README, `docs/`, CI | Не пишет физику в обработчиках кнопок |
| Core | `VirtualLab.Core/**`, `VirtualLab.Core.Tests/**` | Не добавляет пакеты Avalonia в Core |
| UI | `VirtualLab.UI/**` (кроме Composition Root), вызовы Export | Не реализует `GetDerivatives` и шаг solver в Click |

## Согласование

- [x] Таблица заполнена до начала работы над лабораторной
- [ ] Все имеют доступ к репозиторию
- [x] Тимлид на этой лабе: Басинский Егор Денисович
