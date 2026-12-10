# Экспорт результатов — схема 1

Оба формата сохраняют готовый `SimulationResult`: параметры, метод, статус,
итоговые величины, численную траекторию и точное решение в те же моменты времени.
Сравнительный дополнительный запуск без сопротивления не включается: чтобы сохранить
его отдельно, выполните новый расчёт с `k = 0`.

Файлы записываются в UTF-8. Все величины используют СИ, кроме угла в градусах.
Десятичный разделитель — точка независимо от языка ОС.

## JSON

Свойства верхнего уровня:

| Свойство | Содержимое |
|---|---|
| `schemaVersion` | `1`; версия формата |
| `solverName` | Название численного метода |
| `parameters` | `mass`, `dragCoefficient`, `initialSpeed`, `angleDegrees`, `initialX`, `initialY`, `gravity`, `timeStep`, `maxTime`, `tau` |
| `summary` | `landed`, `elapsedTime`, `horizontalDisplacement`, `sampledMaxHeight`, `maxPositionError` |
| `points` | Численные точки `{time, x, y, velocityX, velocityY}` |
| `exactPoints` | Аналитические точки той же структуры и в те же моменты |

При `k = 0` поле `tau` равно `null`: это отсутствие сопротивления, а не число ноль.
Бесконечность не записывается строкой или нестандартным числовым литералом JSON.
При `landed = false` величины `elapsedTime` и `horizontalDisplacement` относятся
к концу расчёта, а не ко всему полёту. `sampledMaxHeight` — максимум высоты по точкам.

## CSV

Первая строка — заголовок; далее одна строка на пару численной и аналитической точек.
Разделитель — запятая, строки — CRLF, UTF-8 с BOM для распознавания кириллицы.
Поля с запятыми, кавычками или переносами строк заключаются в кавычки;
внутренние кавычки удваиваются.

Метаданные повторяются в каждой строке, поэтому CSV остаётся прямоугольной таблицей:

- `schema_version`, `solver`;
- `mass_kg`, `drag_kg_per_s`, `initial_speed_m_per_s`, `angle_degrees`, `initial_x_m`,
  `initial_y_m`, `gravity_m_per_s2`, `time_step_s`, `max_time_s`, `tau_s`;
- `landed`, `elapsed_time_s`, `horizontal_displacement_m`, `sampled_max_height_m`, `max_position_error_m`;
- `t_s`, `x_m`, `y_m`, `vx_m_per_s`, `vy_m_per_s`,
  `exact_x_m`, `exact_y_m`, `exact_vx_m_per_s`, `exact_vy_m_per_s`.

При `k = 0` ячейка `tau_s` пустая. В русской локали Excel импортируйте файл через
**Данные → Из текста/CSV**, выберите UTF-8, запятую как разделитель и точку для чисел.

## Проверки

Перед записью проверяются согласованность длин и времён траекторий и конечность
сохраняемых величин. Некорректный результат отклоняется. Export не пересчитывает физику
и не исправляет численно неустойчивое, но конечное решение Core.

Экспортёры оставляют переданный поток открытым; его закрывает вызывающий код.
Окно закрывает файл после записи, обрезает старое содержимое при перезаписи,
обрабатывает отмену выбора и ошибки доступа/записи. При ошибке записи файл может
остаться неполным: сообщение об успешном сохранении появляется только после закрытия потока.

Воспроизводимая проверка на Python после сохранения обоих форматов одного расчёта:

```python
import csv
import json

with open("projectile-linear-drag.json", encoding="utf-8") as source:
    data = json.load(source)
with open("projectile-linear-drag.csv", encoding="utf-8-sig", newline="") as source:
    rows = list(csv.DictReader(source))

assert data["schemaVersion"] == 1
assert len(rows) == len(data["points"]) == len(data["exactPoints"])
assert float(rows[-1]["x_m"]) == data["points"][-1]["x"]
assert float(rows[-1]["exact_y_m"]) == data["exactPoints"][-1]["y"]
print("Оба файла содержат один и тот же расчёт")
```
