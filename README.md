# CrossApp 
Наскрізний проєкт з крос-платформного програмування. 
Предметна область: Склад. Сутності: Product, StockBatch, Warehouse, Movement. 
Призначення: облік залишків товарів по партіях.
## Запуск 
`dotnet build`  
`dotnet run --project src/Cli `  
## Середовище 
.NET SDK 10.0, Windows 11 x64 / Ubuntu 24.04 x64

## Додаткове завдання лабораторна 1
1. Self-contained публікація  
Проєкт опубліковано у режимі self-contained для двох різних RID: win-x64 — Windows 64-bit, linux-x64 — Linux 64-bit  
Команди публікації:  
`dotnet publish src/Cli -c Release -r win-x64 --self-contained true`,  
`dotnet publish src/Cli -c Release -r linux-x64 --self-contained true`  
Розмір каталогів publish:
win-x64	78 MB, 
linux-x64	80 MB  
Команди:  
`du -sh src/Cli/bin/Release/net10.0/win-x64/publish`,  
`du -sh src/Cli/bin/Release/net10.0/linux-x64/publish`

2. Прапорець --json  
Звичайний запуск:
`dotnet run --project src/Cli`  
Запуск із прапорцем --json:
`dotnet run --project src/Cli -- --json`

3. Запуск у Docker
`MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD:/src" -w /src [mcr.microsoft.com/dotnet/sdk:10.0](https://mcr.microsoft.com/dotnet/sdk:10.0) dotnet run --project src/Cli`

## Лабораторна робота 2. Публікація у двох режимах

1. Self-contained. Публікація містить код застосунку, залежності та .NET runtime.  
Команда публікації:
`dotnet publish src/Cli -c Release -r win-x64 --self-contained true`

2. Framework-dependent. Публікація містить код застосунку та залежності, але не містить .NET runtime.  
Команда публікації:
`dotnet publish src/Cli -c Release -r win-x64 --self-contained false`

### Порівняння
| RID | Режим | Розмір | Чи потрібен встановлений runtime |
| :--- | :--- | :--- | :--- |
| win-x64 | Self-contained | 62 MB | Ні |
| win-x64 | Framework-dependent | 233 KB | Так |
| linux-x64 | self-contained | 80 MB | ні |
| win-x64 | single-file | 71 MB | ні |
| win-x64 | trimmed | 20 MB | ні |

Розмір каталогу перевірявся командою:  
`du -sh src/Cli/bin/Release/net10.0/win-x64/publish`  
Перевірка кількості файлів:  
`find src/Cli/bin/Release/net10.0/win-x64/publish -type f | wc -l`  

Запуск із каталогу publish:  
`./src/Cli/bin/Release/net10.0/win-x64/publish/Cli.exe`

3. Single-file публікація  
Команда:
`dotnet publish src/Cli -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true`  
Розмір каталогу: 71 MB  
Кількість файлів: 3

4. Trimmed публікація  
Команда:
`dotnet publish src/Cli -c Release -r win-x64 --self-contained true -p:PublishTrimmed=true`  
Розмір каталогу: 20 MB

5. Multi-targeting.  
Проєкт Core налаштовано для збірки під .NET 8 та .NET 10.  
TargetFrameworks: net8.0; net10.0, з умовним визначенням версії в EnvironmentInfo.


## Лабораторна робота 3. Базові типи домену, pattern matching, імпорт CSV/JSON

1. Базові record-типи домену  
Описано незмінні моделі даних позиційним синтаксисом: `ProductDto` (товари) з необов'язковою властивістю `Note` за замовчуванням, `WarehouseDto` (склади) та узагальнений результат імпорту `ImportResult<T>` з незмінними колекціями `IReadOnlyList<T>`.

2. Імпорт CSV через switch expression  
Реалізовано клас `ProductCsvImporter` із роздільником `;` та безпечним розбором кожного рядка.  
Пошкоджені рядки не переривають процес, а фіксуються із номером рядка та причиною помилки.  
Використані патерни у `switch expression`:
- Патерн властивостей та реляційний патерн (`{ Length: < 5 }`) для контролю кількості колонок;
- Патерни списків у поєднанні з константними значеннями та логічним патерном `or` для перевірки наявності SKU та назви;
- Охоронна умова `when` разом з `int.TryParse` та `CultureInfo.InvariantCulture` для безпечної валідації числових полів.

3. Робота з файлом даних  
Створено файл `data/sample.csv`, що містить 12 валідних позицій домену та 5 показово неправильних рядків.

### Команди запуску
Запуск імпорту за замовчуванням (`data/sample.csv`):  
`dotnet run --project src/Cli`

Запуск із явною передачею шляху до файлу через аргументи:  
`dotnet run --project src/Cli -- data/sample.csv`

Перевірка обробки неіснуючого шляху (перевірка коду виходу):  
`dotnet run --project src/Cli -- non_existing.csv`  
Перевірка коду повернення процесу:  
`echo $LASTEXITCODE` (PowerShell) або `echo $?` (Bash)


## Додаткові завдання лабораторна 3

1. Другий імпортер — JSON (`ProductJsonImporter`)  
Створено імпортер на базі `System.Text.Json` (`JsonDocument`), що використовує аналогічний `switch expression` для перевірки властивостей та охоронні умови `when`.  
Імпортер стійкий до нечислових і некоректних даних, не перериває роботу винятком і додає помилку до списку `Errors`.  
Вибір потрібного імпортера у `Cli` здійснюється автоматично за розширенням вхідного файлу (`.csv` / `.json`) через `switch expression`.

2. Різнорідні рядки за префіксом типу  
Реалізовано розпізнавання різних типів сутностей в одному файлі за першим стовпчиком: префікс `P` для товарів (`ProductDto`) та префікс `W` для складів (`WarehouseDto`).  
Один `switch` повертає відповідні варіанти ієрархії результатів, а `Cli` формує зведений об'єкт `MixedImportResult`.

3. Статистика імпорту  
Після завантаження даних `Cli` обчислює та виводить підсумковий рядок статистики:  
`[СТАТИСТИКА] Усього рядків: 17 | Прийнято: 12 | Пропущено: 5 | Помилок: 29.4%`

### Команди запуску додаткових завдань
Запуск імпорту через JSON:  
`dotnet run --project src/Cli -- data/sample.json`


## Лабораторна робота 4. Доменна модель: сутності, інваріанти, інкапсуляція

1. Доменна модель замість анемічної  
Створено сутність `Product` у просторі імен `Core.Domain`. Стан об'єкта захищено: відсутні публічні сетери, конструктор оголошено як приватний, а створення об'єкта можливе лише через фабричний метод `Create`.

2. Реалізовані інваріанти  
- **Обов'язкові текстові поля**: Id, SKU, назва та одиниця виміру не можуть бути порожніми (`ArgumentException`). SKU нормалізується через `ToUpperInvariant()`.
- **Коректність кількості**: початковий залишок `quantity >= 0`, а операції приходу/видачі — лише з `amount > 0` (`ArgumentOutOfRangeException`).
- **Захист від дефіциту**: видача більшої кількості, ніж є на залишку, блокується з інформативним повідомленням (`InvalidOperationException`).

3. Двосторонній мапінг сутність <-> DTO  
Реалізовано метод `ToDto()` для серіалізації та статичний `FromDto(dto)`, який відновлює сутність через `Create` з повторною перевіркою всіх інваріантів.

4. Демонстрація у Cli  
Реалізовано два сценарії: успішний життєвий цикл товару та перевірку спрацювання інваріантів через `try/catch` із виведенням зрозумілих повідомлень без stack trace.

## Додаткові завдання лабораторна 4

1. Валідація ImportResult та відновлення сутностей  
Реалізовано метод `ProductDomainLoader.FromImportResult`, який відновлює об'єкти через `Product.FromDto(dto)`. Порушення інваріантів перехоплюються через `catch ... when` і додаються до списку помилок без зупинки обробки інших записів.

2. Інваріант для двох сутностей через Domain Service  
Створено сутність `Warehouse` із захищеною колекцією `_storedProductIds`. Доменний сервіс `StockPlacementService` перевіряє ліміт місткості складу та залишок товару без створення циклічної залежності між класами.

3. Стан-перелічування та switch expression для переходів  
Створено сутність `ShipmentOrder` з `enum ShipmentStatus` (`Draft`, `Confirmed`, `Cancelled`). Допустимість змін станів валідується через `switch expression` над кортежем `(Status, newStatus)`; невалідні переходи блокуються винятком `InvalidOperationException`.


## Лабораторна робота 5. Сервісний шар: інтерфейси, два сховища, ручний DI

1. Абстракція сховища:
- Визначено інтерфейс `ICatalogStore` у просторі імен `Core.Abstractions` (`List`, `GetById`, `Add`, `Update`, `Remove`).
- Інтерфейс оперує доменними типами `Product` та повертає `IReadOnlyList<Product>`.

2. Реалізації сховища:
- `InMemoryCatalogStore`: базується на `Dictionary<string, Product>` із нечутливим до регістру порівнянням `OrdinalIgnoreCase` та опційними даними `SampleData`.
- `FileCatalogStore`: зберігає дані у форматі JSON за допомогою DTO-прошарку (`ProductDto`), реалізує відкладене завантаження кешу (`EnsureLoaded`) та миттєве скидання змін на диск (`Flush`).

3. Сервісний шар та DI:
- Створено `CatalogService`, який інкапсулює бізнес-операції над товарами (`Add`, `Receive`, `Issue`, `Find`, `All`).
- Сервіс залежить виключно від інтерфейсу `ICatalogStore`, переданого через первинний конструктор (Dependency Inversion).
- Точка входу `Program.cs` виступає як Composition Root, де за наявності аргументу `--file` підключається `FileCatalogStore`, інакше — `InMemoryCatalogStore`. Зовнішній DI-контейнер не використовується.

### Додаткові завдання лабораторна 5
1. Декоратор `CachingCatalogStore`: реалізує `ICatalogStore`, приймає інше сховище в конструкторі, утримує кеш читання в пам'яті та транслює зміни у внутрішнє сховище.
2. Пошук за предикатом: додано метод `Find(Func<Product, bool> predicate)` у контракт `ICatalogStore` та його реалізації, а також метод `Query` у `CatalogService`.
3. Фабрика `StoreFactory`: реалізовано метод `StoreFactory.Create(args, seed)`, що інкапсулює вибір базового сховища (`InMemory` / `File`) та підключення декоратора кешування (`--cached`).

## Лабораторна робота 6. Доменні події, делегати Action/Func, лямбди

1. Доменні події в Core  
У просторі імен `Core.Events` створено перелічування `CatalogChangeKind` (`Added`, `Received`, `Issued`, `Removed`) та клас `CatalogChangedEventArgs : EventArgs` із полями `Id`, `Kind`, `Delta`, `QuantityAfter` і часовою міткою `At`. Доменний шар повністю ізольований від викликів консолі та дискових файлів логів.

2. Сервіс та безпечне підняття подій  
У `CatalogService` оголошено подію `public event EventHandler<CatalogChangedEventArgs>? Changed` та допоміжний приватний метод `OnChanged`, який безпечно викликає її через `Changed?.Invoke(...)`. Подія піднімається суворо після перевірки бізнес-інваріантів та успішного збереження даних у сховищі, тому в разі виникнення винятку повідомлення не генерується.

3. Підписка, відписка та замикання в Cli  
У точці входу підключено два обробники: локальний метод `OnCatalogChanged`, який дублює сповіщення в консоль і в автоматично створений файл `logs/app.log`, та лямбду `(sender, e) => changesCount++` із замиканням над локальним лічильником. Використання оператора відписки `-=` демонструє «тиху» роботу сервісу, коли наступні операції змінюють залишки й враховуються лічильником, але більше не виводяться в консоль та не записуються в лог.

4. Делегат замість події для повернення значень  
Для вибірки даних за довільним критерієм реалізовано метод `FindAll(Func<Product, bool> predicate)`, який повертає відфільтровану колекцію товарів замість одностороннього сповіщення.

### Додаткові завдання лабораторна 6

1. Альтернатива подіям через `INotificationSink`  
Створено інтерфейс `INotificationSink` із двома реалізаціями `ConsoleSink` та `FileSink`, що ілюструє альтернативний підхід сповіщення через явну передачу типізованої залежності в конструктор.

2. Делегат `Action<string>` під час імпорту  
У `CatalogService` додано метод `Import(dtos, Action<string>? onWarning)`, де пошкоджені рядки не зупиняють загальний імпорт, а безпечно передаються через зворотний виклик `Action` викликаючому коду.


## Лабораторна робота 7. Звіти через LINQ: фільтри, проєкції, групування, топ-, агрегати

1. DTO-звіти у Core  
Створено незмінні записи `StockLine` та `GroupSummary` у каталозі `src/Core/Reports/`, що дозволяє повністю відокремити контракт звітів від внутрішньої доменної структури.

2. Сервіс аналітичних звітів (`ReportService`)  
Реалізовано чисті методи на базі LINQ to Objects (`LowStock`, `TopByQuantity`, `ByUnit`, `Totals`), які приймають `IEnumerable<Product>` і повертають готові незмінні колекції DTO. Для стабільності топ-позицій використано другий ключ сортування за SKU (`ThenBy`).

3. Відкладене виконання (Deferred Execution)  
Досліджено особливості відкладеного виконання LINQ-запитів. Показано, що оператори `Where` та `Select` не виконуються в момент оголошення, а запуск ітерації відбувається під час виклику завершальних методів на кшталт `Count()` чи `ToList()`. Зміна вихідного джерела до моменту матеріалізації змінює підсумковий результат звіту.

4. Підкоманди звітування в Cli  
Точку входу `Program.cs` доповнено підкомандами `report-top`, `report-low`, `report-groups`, `report-sum` та `demo-deferred` за допомогою патерн-матчингу через `switch`. Логіка фільтрації  інкапсульована в `ReportService`.


### Команди для тестування аналітичних звітів та особливостей LINQ:

- **Топ-позиції товарів:**
  ```dotnet run --project src/Cli -- report-top ```

- **Аналіз дефіцитних товарів:**
  ```dotnet run --project src/Cli -- report-low ```

- **Групування за одиницями виміру:**
  ```dotnet run --project src/Cli -- report-groups ```

- **Підсумкові числові агрегати:**
  ```dotnet run --project src/Cli -- report-sum ```

- **Демонстрація відкладеного виконання:**
  ```dotnet run --project src/Cli -- demo-deferred ```

### Додаткові завдання 

1. **Join та GroupJoin:** Реалізовано з'єднання товарів із переміщеннями `StockMovement` через `.Join()` та `.GroupJoin()` з проєкцією у DTO `ProductMovementLine` і `ProductWithMovementsSummary`.
2. **Метод-розширення TopBy:** У `ReportExtensions.cs` додано узагальнений метод `TopBy<T, TKey>`, який інкапсулює сортування за спаданням та вибірку N елементів.
3. **Query Syntax:** Метод `ByUnitQuerySyntax` реалізує групування через декларативний синтаксис (`from ... group ... into`). На відміну від ланцюжків методів, він зручніший для SQL-подібних операцій групування та об'єднання.
4. **Бенчмарк (Stopwatch):** Тестування на 100 000 записах підтвердило, що проміжний `.ToList()` створює зайву буферизацію в пам'яті та сповільнює виконання порівняно з чистим відкладеним LINQ-пайплайном.

#### Команди перевірки додаткових завдань:
 - Перевірка Join та GroupJoin :
```dotnet run --project src/Cli -- bonus-join```

-  Перевірка Query Syntax :
```dotnet run --project src/Cli -- bonus-query-syntax```

- Перевірка продуктивності (Stopwatch) :
```dotnet run --project src/Cli -- bonus-benchmark```

## Лабораторна робота 8. Асинхронність, потоковий імпорт, інваріанти, токени скасування та покриття коду

1. Доменний виняток (`DomainException`)  
Створено кастомний клас `DomainException` у проєкті `Core` для обробки бізнес-правил та інваріантів замість загальних винятків. 

2. Асинхронний потоковий імпорт (`ICatalogImporter` & `JsonCatalogImporter`)  
Реалізовано асинхронне читання через `FileStream` із флагом `useAsync: true` та десеріалізацію за допомогою `IAsyncEnumerable<T>` і `await foreach`. На параметрі токена в методах генератора застосовано атрибут `[EnumeratorCancellation]` для гарантованої передачі контексту скасування через асинхронні потоки.

3. Сервіс каталогу (`CatalogService` & Стійкість до помилок)  
Розроблено асинхронний метод імпорту, який забезпечує ідемпотентність (перевірку за `Id`), додавання товарів до сховища, підняття подій зміни стану та роботу за стратегією «пропустити та порахувати» (skip-and-count): невалідні записи відсікаються без аварійного падіння всієї програми з фіксацією статистики браку.

4. Консольний інтерфейс у Cli  
Точку входу `Program.cs` доповнено `top-level await`, обробкою комбінації клавіш `Ctrl+C` через `CancellationTokenSource` та чіткою роздільною обробкою винятків (`OperationCanceledException`, `DomainException`, `FileNotFoundException`).


### Команди для тестування та запуску асинхронного імпорту:

- Запуск усіх модульних тестів :
  ```dotnet test```

- Запуск асинхронного імпорту через консольний додаток:
  ```dotnet run --project src/Cli```


### Додаткові завдання 

1. **Зв'язані токени скасування (Linked Tokens):** Налаштовано створення зв'язаних токенів за допомогою `CancellationTokenSource.CreateLinkedTokenSource(userToken, timeoutToken)`, що дозволяє одночасно реагувати на дії користувача та на перевищення ліміту часу. Написано окремий модульний тест, який чітко доводить спрацювання саме таймауту.
2. **Звітування про хід виконання (`IProgress<int>`):** Інтегровано інтерфейс `IProgress<int>` для передачі інформації про прогрес імпорту в реальному часі. У консольному клієнті (`Cli`) реалізовано підписника, який динамічно відображає відсотки виконання.
3. **Аналіз покриття коду (Code Coverage):** Виконано збір метрик покриття за допомогою спеціальної команди. У звіті зафіксовано аналіз непокритих ділянок доменної моделі та сервісів (наприклад, аварійні обробники вкрай рідкісних винятків вводу-виводу) із технічним обґрунтуванням їх прийнятності.
4. **Ізольоване модульне тестування:** Написано розширений набір тестів, що покривають інваріанти із збереженням стану, спрацювання подій, роботу з тимчасовими файлами через `Path.GetTempPath()` та перевірку скасування завдань.

#### Команди перевірки додаткових завдань:
- Збір статистики покриття коду:
  ```dotnet test --collect:"XPlat Code Coverage"```

- Фільтрація та запуск тестів (зокрема тестів таймауту та скасування):  
  ```dotnet test --filter "FullyQualifiedName~Tests"```


## Лабораторна робота 9. Шляхи, JSON, конфігурація, Secrets

1. Ієрархічна конфігурація (`ConfigurationBuilder`)  
Налаштовано послідовне завантаження параметрів із файлів `appsettings.json`, `appsettings.Development.json`, сховища `UserSecrets`, змінних середовища з префіксом `CROSSAPP_` та аргументів командного рядка згідно з принципом перевизначення пізнішими джерелами.

2. Кросплатформні шляхи (`Path.Combine` & `Path.GetFullPath`)  
Усунуто абсолютні шляхи в проєкті `src`. Для побудови шляхів до каталогу даних задіяно кросплатформні методи `Path.Combine`, `Path.IsPathRooted` та `Path.GetFullPath` усередині класу `StorageOptions`.

3. Безпека конфіденційних даних (`User Secrets`)  
Реалізовано зчитування навчального секрету `Integration:ApiKey` за допомогою механізму `dotnet user-secrets`, що забезпечує збереження ключів поза межами Git-репозиторію (у профілі операційної системи).

4. Атомарне сховище та серіалізація (`FileCatalogStore`)  
Удосконалено сховище даних для роботи з форматом JSON: реалізовано атомарний запис через тимчасовий файл (`.tmp` з наступним перейменуванням через `File.Move`) та налаштовано `JsonSerializerOptions` із `UnsafeRelaxedJsonEscaping` для коректної підтримки кирилиці без екранування.  

### Команди для тестування та запуску застосунку:

- Збірка та запуск юніт-тестів:
```dotnet test```
- Ініціалізація сховища секретів для проєкту Cli:
```dotnet user-secrets init --project src/Cli ```
- Записати тестовий секрет:
```dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli ```
- Перевірити список збережених секретів: 
```dotnet user-secrets list --project src/Cli ```
- Перевірка перевизначення через змінні середовища:
```CROSSAPP_DATA_PATH="/tmp/custom_data" dotnet run --project src/Cli ```


## Лабораторна робота 10. Розробка Minimal API, пагінація, валідація, мапінг винятків та інтеграційне тестування

1. Базова архітектура Minimal API  
   Створено структуру проєкту на базі .NET 10 з використанням в пам'яті сховища `InMemoryCatalogStore` та базових ендпоінтів для керування каталогом товарів.

2. Організація маршрутизації (`ProductEndpoints`)  
   Винесено логіку маршрутизації товарів в окремі класи-розширення для забезпечення чистоти коду та модульності застосунку.

3. Сховище даних та моделі  
   Реалізовано базові CRUD-операції над сутностями товарів (`Product`) з урахуванням підтримки ідентифікаторів та полів моделі.

4. Базова конфігурація середовища  
   Налаштовано файл `Program.cs` для запуску вебгоспу Kestrel, підключення сервісів та документації через Scalar UI.


### Команди для тестування та запуску застосунку:

- Запуск вебсервісу API на порті 5080: 
  ```dotnet run --project src/Api --urls http://localhost:5080```  
  У браузері:
  ```http://localhost:5080/scalar/v1```

- Тестування валідації через curl: 
  ```curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"","name":"","unit":"","quantity":-5}' ```

- Створення нового товару (Create): 
  ```curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"PROD-001","name":"Цемент Портланд","unit":"мішок","quantity":50}'```

- Отримання повного списку товарів (Read All): 
  ```curl -i "http://localhost:5080/api/products"```

- Отримання товару за ID (Read by ID): 
  ```curl -i "http://localhost:5080/api/products/{id}"```

- Оновлення існуючого товару (Update): 
  ```curl -i -X PUT http://localhost:5080/api/products/{id} -H "Content-Type: application/json" -d '{"sku":"PROD-001","name":"Цемент Оновлений","unit":"мішок","quantity":75}'```

- Видалення товару за ID (Delete): 
  ```curl -i -X DELETE http://localhost:5080/api/products/{id}```


### Додаткові завдання 

1. Пагінація та пошук (`page`, `pageSize`, `search`): Реалізовано фільтрацію списку товарів за назвою чи артикулом без урахування регістру та посторінковий вивід за допомогою LINQ-методів `.Skip(...)` і `.Take(...)`.
2. Валідація через FluentValidation: Інтегровано пакет `FluentValidation`, створено валідатори полів та універсальний `ValidationFilter<T>` на базі `IEndpointFilter`, який автоматично повертає статус `400 Bad Request` із деталями помилок.
3. Мапінг доменних винятків (`409 Conflict`): Налаштовано глобальний обробник помилок, який перехоплює кастомний `DomainException` (наприклад, при спробі створити дублікат артикулу SKU) і перетворює його на семантично правильний статус `409 Conflict`.
4. Інтеграційні тести (`WebApplicationFactory`): Створено окремий тестовий проєкт `tests/Api.Tests` на базі `xUnit` та `Microsoft.AspNetCore.Mvc.Testing`, який тестує роботу API як «чорної скриньки» через реальні HTTP-запити (`POST`, `GET`, перевірку заголовків `Location` та статус-кодів).

#### Команди перевірки додаткових завдань:
- Пагінація та пошук: 
  ```curl -i "http://localhost:5080/api/products?page=1&pageSize=2&search=Цемент"```

- Валідація через FluentValidation (400): 
  ```curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"","name":"","unit":"","quantity":-10}'```

- Мапінг доменних винятків (створення першого товару): 
  ```curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"DUPLICATE-999","name":"Шпаклівка","unit":"відро","quantity":10}'```

- Повторний запит з тим самим SKU (409): 
  ```curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"DUPLICATE-999","name":"Інша шпаклівка","unit":"відро","quantity":5}'```

- Запуск повного набору модульних та інтеграційних тестів: 
  ```dotnet test```



## Лабораторна робота 11. EF Core + SQLite: міграції, зв'язок 1:N, заміна сховища

1. Архітектура та ізоляція шарів  
   Створено проєкт `src/Infrastructure` на `.NET 10` з перенесенням туди логіки Entity Framework Core; `Core` не містить пакетів EF Core та зберігає доменну модель `Product` і незмінний інтерфейс `ICatalogStore`.

2. Моделі зберігання та зв'язок 1:N (`ProductRow`, `BatchRow`)  
   Додано persistence-моделі `ProductRow` і `BatchRow` зі зв'язком `1:N` (зовнішній ключ і `DeleteBehavior.Cascade`), не змінюючи доменний клас `Product` та не додаючи до нього навігації.

3. Контекст бази даних (`AppDbContext`) та конфігурація  
   Описано `AppDbContext` з Fluent API (первинний ключ, обов'язкові поля, обмеження довжини, унікальний індекс `Sku`), підключено рядок з `ConnectionStrings:AppDb` (`Data Source=data/app.db`) та побудову абсолютного шляху від `ContentRootPath` через `Path.Combine` зі створенням каталогу за потреби.

4. Сховище `EfCatalogStore`, міграції та реєстрація в `Program.cs`  
   Реалізовано `EfCatalogStore` за `ICatalogStore` (відновлення `Product` через `Product.Create`, читання з `AsNoTracking()`, запис через `SaveChanges()`), зареєстровано `AddDbContext` і `Scoped` `EfCatalogStore` у `Program.cs`, застосовано міграцію `InitialCreate` та додано `*.db`, `*.db-shm`, `*.db-wal` у `.gitignore`.

### Команди для міграцій, скидання БД та запуску застосунку:

- Створення міграції `InitialCreate`:
  ```dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api```

- Застосування міграцій до бази даних:
  ```dotnet ef database update --project src/Infrastructure --startup-project src/Api```

- Скидання бази даних (видалення файлів БД та повторне застосування міграцій):
  ```rm -f data/app.db data/app.db-shm data/app.db-wal && dotnet ef database update --project src/Infrastructure --startup-project src/Api```

- Перевірка списку міграцій:
  ```dotnet ef migrations list --project src/Infrastructure --startup-project src/Api```

- Запуск вебсервісу API на порті 5080:
  ```dotnet run --project src/Api --urls http://localhost:5080```  
  У браузері:
  ```http://localhost:5080/scalar/v1```

- Перевірка збереження даних між перезапусками (створення запису):  
  ```curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"A-100","name":"Цемент М400","unit":"мішок","quantity":40}'```  
  
  ```curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"A-110","name":"Саджанець яблуні","unit":"шт","quantity":34}'```  

  ```curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"A-111","name":"Саджанець персика","unit":"шт","quantity":12}'```  

- Перевірка списку товарів після перезапуску (після `Ctrl+C` та повторного `dotnet run`):
  ```curl -i "http://localhost:5080/api/products"```

- Перевірка оновлення товару: 
```curl -i -X PUT "http://localhost:5080/api/products/{ID}" -H "Content-Type: application/json" -d '{"sku":"A-100","name":"Цемент М500","unit":"мішок","quantity":55}'```

- Перевірка видалення товару: 
```curl -i -X DELETE "http://localhost:5080/api/products/{ID}"```

- Перевірка збірки та тестів:
  ```dotnet build && dotnet test```


## Лабораторна робота 12. Blazor-клієнт до власного API: перегляд, створення, редагування

1. Створення проєкту `src/Web` та ізоляція клієнта  
   Створено вебклієнт `src/Web` на `.NET 10` у режимі `Interactive Server` (`--interactivity Server --all-interactive`) та додано до solution; `Web` не має посилань на `Infrastructure` чи `Core`, не містить рядка підключення до бази даних і звертається до даних виключно через HTTP-контракт `src/Api`.

2. Конфігурація базової адреси API та типізований `HttpClient`  
   У `src/Web/appsettings.json` задано ключ `Api:BaseUrl` (`http://localhost:5080`) без захардкоджених URL у `.razor`-файлах, створено контракти (`ProductModel`, `ApiResult`, `ValidationProblemResponse`) та клієнт `ProductsApiClient`, зареєстрований через `AddHttpClient<ProductsApiClient>` у `src/Web/Program.cs`.

3. Налаштування CORS у `src/Api`  
   У `src/Api/appsettings.json` додано `Cors:WebOrigin` (`http://localhost:5090`) і зареєстровано політику `web` з викликом `app.UseCors("web")` до `app.MapProducts()`, що необхідне для браузерних/WASM-клієнтів з іншим origin, тоді як у `InteractiveServer` виклики до API йдуть між серверами.

4. Сторінки списку, створення/редагування та обробка помилок  
   Реалізовано сторінку списку `Products.razor` (`/products`) і форму `ProductEdit.razor` (`/products/new`, `/products/{Id}`) з `DataAnnotationsValidator`, відображенням стану завантаження, порожнього списку, помилок `400` за полями, `404` для неіснуючого ID та повідомлення про недоступний API.

### Команди для створення, збірки, запуску та фіксації змін:

- Створення проєкту `src/Web` та додавання до solution:
  `dotnet new blazor -n Web -o src/Web -f net10.0 --interactivity Server --all-interactive && dotnet sln add src/Web/Web.csproj`

- Перевірка контракту API перед запуском UI:
  `curl -s http://localhost:5080/api/products`

- Запуск вебсервісу API на порті 5080 (Термінал 1):
  `dotnet run --project src/Api --urls http://localhost:5080`  
  У браузері:
  `http://localhost:5080/scalar/v1`

- Запуск Blazor Web UI на порті 5090 (Термінал 2):
  ` dotnet run --project src/Web --no-launch-profile --urls http://localhost:5090`  
  У браузері:
  `http://localhost:5090/products`

- Перевірка маршрутів у браузері:
  Список товарів: `http://localhost:5090/products`  
  Створення товару: `http://localhost:5090/products/new`  
  Редагування товару: `http://localhost:5090/products/{ID}`

- Перевірка збірки та тестів:
  `dotnet build && dotnet test`

### Додаткові завдання

1. Видалення з підтвердженням та оновленням списку без перезавантаження  
   У `ProductsApiClient` додано метод `DeleteAsync` (`DELETE api/products/{id}`), а в `Products.razor` реалізовано підтвердження видалення (`Підтвердити` / `Скасувати`) з видаленням елемента з локальної колекції `items` без повного перезавантаження сторінки.

2. Пошук і сортування на боці API через query-параметри  
   У `ProductsApiClient.ListAsync` додано передачу параметрів `search`, `sortBy` та `desc` у query-рядку `api/products`, а на сторінці `Products.razor` додано поля пошуку та вибору сортування, щоб фільтрація й упорядкування виконувалися на боці API, а не в UI.

3. Спільний проєкт `src/Contracts` та аналіз зв'язування  
   Створено спільний проєкт `src/Contracts` для DTO/контрактів обміну між `Api` та `Web`; плюсами є єдина структура моделей і типізація, мінусами — зв'язність за компіляцією/змінами контракту та обмеження для незалежного зовнішнього API.

4. Скасування запитів через `CancellationTokenSource` при переході сторінок  
   У компонентах `Products.razor` і `ProductEdit.razor` реалізовано `IDisposable` та `CancellationTokenSource` для передачі `CancellationToken` у виклики `ProductsApiClient`, зі скасуванням активного запиту при повторному виклику або виході зі сторінки (`Dispose`) і перехопленням `OperationCanceledException`.

### Команди для створення спільного проєкту, збірки, запуску та фіксації змін:

- Створення спільного проєкту `src/Contracts` та підключення до solution, `Api` і `Web`:  
  `dotnet new classlib -n Contracts -o src/Contracts -f net10.0`  
  `dotnet sln add src/Contracts/Contracts.csproj`  
  `dotnet add src/Api/Api.csproj reference src/Contracts/Contracts.csproj`  
  `dotnet add src/Web/Web.csproj reference src/Contracts/Contracts.csproj`  

- Перевірка пошуку та сортування через query-параметри в API:
  `curl -s "http://localhost:5080/api/products?search=Саджанець&sortBy=quantity&desc=true"`

- Перевірка видалення запису через API:
  `curl -i -X DELETE "http://localhost:5080/api/products/{ID}"`


## Лабораторна робота 13. Рефакторинг за шарами, контракти API, .editorconfig 
### Архітектура

Проєкт побудовано за принципом спрямування залежностей до внутрішніх шарів (доменної моделі):

- `Core` — доменні сутності, інваріанти, інтерфейси сховищ (`ICatalogStore`), доменні винятки (`DomainException`). Не залежить від інших проєктів рішення чи фреймворків (EF Core, ASP.NET Core).
- `Infrastructure` -> `Core` — реалізація збереження даних через EF Core та SQLite (`AppDbContext`, міграції, `EfCatalogStore`).
- `Api` -> `Core`, `Infrastructure`, `Contracts` — REST/Minimal API, валідація, мапінг у DTO, уніфікована обробка помилок (`ProblemDetails`), налаштування DI.
- `Cli` -> `Core` (та `Infrastructure` за потреби прямого доступу до БД) — консольний інтерфейс.
- `Web` -> лише HTTP-контракт API (`Contracts`) — клієнт на Blazor Server (`InteractiveServer`), не залежить від `Core` та `Infrastructure`.
- `Core.Tests` -> `Core` (та архітектурні тести залежностей).

### Міграції бази даних

```bash
dotnet ef migrations add <Name> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api