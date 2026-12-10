## Результат

Вариант: № 4 — бросок с линейным сопротивлением воздуха.

Роль автора: TL / Core / UI (оставить нужное).

Что изменилось и какой сценарий теперь работает:

## Проверки

- [ ] `dotnet build VirtualLab/VirtualLab.sln --configuration Release --warnaserror`
- [ ] `dotnet test VirtualLab/VirtualLab.sln --configuration Release --no-build`
- [ ] Для изменения UI: проверен сценарий запуска, расчёта и некорректного ввода
- [ ] Для изменения экспорта: проверены CSV, JSON и `k = 0`

## Review

- [ ] Независимое review другим участником
- [ ] Все проверки CI зелёные

Ограничения / связанные задачи:
