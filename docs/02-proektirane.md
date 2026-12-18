# Глава 2. Проектиране на системата

Тази глава описва как е устроена платформата: слоевете и компонентите, как си комуникират, кой какво може да прави, как минава едно решение от изпращането до класирането, как работи автоматичната проверка и как са организирани данните.

## 2.1. Архитектура

Приложението е разделено на слоеве. Всеки слой е отделен проект в решението `OnlineCodingCompetition.sln` и зависи само от слоевете под него.

| Проект | Слой | Отговорност | Зависи от |
|--------|------|-------------|-----------|
| `OnlineCodingCompetition.Web` | Потребителски интерфейс | MVC контролери, Razor изгледи, модели на формите, вход и регистрация, страници за грешки | Services, Judge, Data |
| `OnlineCodingCompetition.Services` | Бизнес логика | Правилата за състезанията, записването, решенията, класирането, известията и потребителите | Data |
| `OnlineCodingCompetition.Judge` | Автоматична проверка | Фонова услуга, която компилира и пуска решенията и записва резултата | Data |
| `OnlineCodingCompetition.Data` | Достъп до данни | Entities, `ApplicationDbContext`, конфигурации, миграции, начални данни | – |
| `tests/OnlineCodingCompetition.Tests` | Тестове | Unit тестове на бизнес логиката и на проверката | Services, Judge, Data |
| `tests/OnlineCodingCompetition.Web.Tests` | Тестове | Интеграционни тестове на целия сайт | Web |

```mermaid
flowchart LR
    Browser["Браузър<br/>(HTML, CSS, JavaScript)"]
    subgraph Web["OnlineCodingCompetition.Web"]
        Controllers["Контролери"]
        Views["Razor изгледи"]
    end
    subgraph Services["OnlineCodingCompetition.Services"]
        BL["Услуги:<br/>Contests, Registration, Problems,<br/>Submissions, Ranking, Notifications, Users"]
    end
    subgraph Judge["OnlineCodingCompetition.Judge"]
        Worker["JudgeWorker<br/>(фонова услуга)"]
        Runner["Компилиране и<br/>изпълнение"]
    end
    subgraph Data["OnlineCodingCompetition.Data"]
        Ctx["ApplicationDbContext<br/>(EF Core)"]
    end
    DB[("MS SQL Server")]
    Proc["Отделен процес<br/>за всеки тест"]

    Browser -- "HTTP заявки, форми" --> Controllers
    Controllers --> Views
    Views -- "HTML" --> Browser
    Controllers -- "интерфейси (DI)" --> BL
    BL --> Ctx
    Worker -- "взима решенията със статус Queued" --> Ctx
    Worker --> Runner
    Runner -- "стандартен вход и изход" --> Proc
    Ctx --> DB
```

Компонентите си комуникират така:

- **Браузър → сайт.** HTTP заявки. Формите се изпращат с POST и anti-forgery токен. Докато решението се проверява, страницата пита за състоянието му всяка секунда и половина (`GET /Submissions/Status/{id}`, отговор в JSON).
- **Контролери → бизнес логика.** Контролерите получават интерфейсите на услугите (`IContestsService`, `ISubmissionsService` и др.) чрез Dependency Injection. Услугите връщат `ServiceResult`: успех или грешка от вид „не е намерено“, „нямате права“ или „невалидни данни“. Контролерът я превръща в страница 404, 403 или съобщение във формата.
- **Бизнес логика → база данни.** Чрез Entity Framework Core. Всички заявки са параметризирани.
- **Сайт → проверка.** Проверката не се извиква директно. Сайтът записва решението със статус `Queued`, а фоновата услуга `JudgeWorker` го взима от базата. Така изпращането е бързо, а проверката може да се изнесе на отделен сървър, без да се променя сайтът.
- **Проверка → решение на участника.** Всеки тест се пуска в отделен процес. Входът се подава на стандартния вход, а изходът се чете от стандартния изход.

## 2.2. Роли и права

| Действие | Участник | Организатор | Администратор |
|----------|:--------:|:-----------:|:-------------:|
| Разглеждане на състезанията и класирането | да | да | да |
| Записване за състезание | да | – | – |
| Изпращане на решения по време на състезанието | да (ако е записан) | да (за проба) | да (за проба) |
| Изпращане на решения след края (тренировка) | да | да | да |
| Създаване и редакция на състезания, задачи и тестове | – | само своите | всички |
| Наблюдение на проверките, повторна проверка | – | своите състезания | всички |
| Управление на потребителите и ролите | – | – | да |

Новите потребители се регистрират като участници. Администраторът може да смени ролята или да блокира профил. Решенията на организаторите не влизат в класирането, защото те не са записани участници.

## 2.3. Основен работен процес

1. Организаторът създава състезание: срок за записване, начало и край, начин на класиране, допустими класове.
2. Добавя задачи и тестове. Всеки тест носи точки; примерните тестове се показват в условието.
3. Участникът се регистрира, попълва клас и училище и се записва в срока.
4. При старта задачите стават видими. Участникът избира език и изпраща решение.
5. Решението се проверява автоматично и участникът вижда резултата по всеки тест.
6. Класирането се обновява веднага.

```mermaid
sequenceDiagram
    actor U as Участник
    participant W as Сайт (ProblemsController)
    participant S as SubmissionsService
    participant DB as База данни
    participant J as JudgeWorker
    participant P as Процес на решението

    U->>W: POST /Problems/Submit (език, код)
    W->>S: SubmitAsync(...)
    S->>S: проверка: записан ли е, тече ли състезанието, език, размер на кода
    S->>DB: Submission със статус Queued
    W-->>U: пренасочване към страницата на решението
    loop на всеки 1,5 s
        U->>W: GET /Submissions/Status/{id}
    end
    J->>DB: най-старото решение в опашката
    J->>J: компилиране
    loop за всеки тест
        J->>P: вход на теста
        P-->>J: изход, време, памет
        J->>J: сравняване с очаквания изход
    end
    J->>DB: резултати, точки, статус, известие
    U->>W: страницата се презарежда с резултата
```

## 2.4. Автоматична проверка

Проверката е в проекта `OnlineCodingCompetition.Judge`.

- **Опашка.** Решенията чакат в базата със статус `Queued`. `JudgeWorker` ги взима по реда на изпращане и ги проверява едно по едно, за да не си пречат за процесора и паметта. Ако сайтът се рестартира по време на проверка, недовършените решения се връщат в опашката.
- **Компилиране.** C++ и Java се компилират с командата на езика (`g++`, `javac`). C# се компилира в паметта с компилатора Roslyn, без `dotnet build`, което отнема под секунда. Python и JavaScript не се компилират. При грешка участникът вижда съобщенията на компилатора.
- **Изпълнение.** Всеки тест се пуска в отделен процес във временна папка, която се изтрива след проверката. Процесът се спира, ако превиши лимита за време, лимита за памет (следи се пиковата използвана памет на всеки 5 ms) или 1 MB изход.
- **Сравняване.** Изходът се сравнява с очаквания по един от двата начина: „точно съвпадение“ (без интервалите в края на редовете) или „дума по дума“.
- **Резултат.** Всеки тест получава вердикт и точки. Статусът на решението е първият неуспешен вердикт или „Прието“, а точките са сборът от преминатите тестове. Ако на сървъра липсва компилатор, решението получава „Системна грешка“, защото грешката не е в кода на участника. Участникът получава известие.

Текущата изолация е отделен процес с ограничения. Решението работи с правата на сайта. Затова за публичната версия проверката трябва да се пуска в Docker контейнер без мрежа и с файлова система само за четене (вижте оставащите задачи).

## 2.5. Шаблони за дизайн

**Strategy** е приложен на три места, където едно действие се изпълнява по различен начин според данните:

| Интерфейс | Реализации | Избира се по |
|-----------|-----------|--------------|
| `IScoringStrategy` | `IoiScoringStrategy` (сбор от най-добрите точки), `IcpcScoringStrategy` (решени задачи и наказателно време) | `Contest.ScoringType` |
| `IOutputChecker` | `ExactChecker`, `TokensChecker` | `Problem.CheckerType` |
| `ICompiler` | `CommandCompiler` (външен компилатор), `CSharpRoslynCompiler` (вграден компилатор) | `ProgrammingLanguage.Code` |

Стратегията за конкретния случай се избира от фабрика (`ScoringStrategyFactory`, `CheckerFactory`, `CompilerFactory`). Обосновка:

- Правилото се избира от данните (организаторът избира начина на класиране за всяко състезание), а не е заковано в кода.
- Нов формат на класиране или нов начин на сравняване се добавя с нов клас, без промяна на услугите и контролерите (принципът „отворено за разширение, затворено за промяна“).
- Всяка стратегия се тества отделно. Например `IcpcScoringStrategy` се проверява с подредени решения, без база данни.

Освен това приложението използва **Dependency Injection** (всички услуги се подават чрез интерфейси, което позволява тестове с подменени зависимости), **MVC** в уеб слоя и **Producer–Consumer** между сайта и проверката: сайтът добавя решения в опашката, а фоновата услуга ги обработва.

## 2.6. База данни

### Технологии

- **СУБД:** Microsoft SQL Server (при разработка SQL Server LocalDB).
- **Достъп до данните:** Entity Framework Core 8, подход **Code First**. Таблиците се описват с C# класове (Entities), а базата се създава и променя с **миграции**.
- **Потребители и роли:** ASP.NET Core Identity. `ApplicationUser` разширява `IdentityUser` с име, фамилия, клас и училище.

### Таблици

| Таблица | Entity | Предназначение |
|---------|--------|----------------|
| `AspNetUsers` | `ApplicationUser` | Потребители: участници, организатори, администратори |
| `AspNetRoles`, `AspNetUserRoles` | Identity | Роли: Administrator, Organizer, Contestant |
| `Schools` | `School` | Училища на участниците |
| `Contests` | `Contest` | Състезания: срокове за записване и провеждане, начин на класиране, допустими класове |
| `ContestParticipants` | `ContestParticipant` | Записани участници (много-към-много между състезания и потребители) |
| `Problems` | `Problem` | Задачи: условие, лимит за време и памет, начин на сравняване на изхода |
| `TestCases` | `TestCase` | Тестове: вход, очакван изход, точки |
| `ProgrammingLanguages` | `ProgrammingLanguage` | Езици: код, име на файла, команди за компилиране и изпълнение |
| `Submissions` | `Submission` | Изпратени решения: код, статус, точки, време и памет |
| `SubmissionTestResults` | `SubmissionTestResult` | Резултат на всяко решение по всеки тест |
| `Notifications` | `Notification` | Известия до потребителите |

Identity създава и `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens` и `AspNetRoleClaims`, които не са показани на диаграмата.

### ER диаграма

```mermaid
erDiagram
    AspNetRoles ||--o{ AspNetUserRoles : "RoleId"
    AspNetUsers ||--o{ AspNetUserRoles : "UserId"
    Schools ||--o{ AspNetUsers : "SchoolId"
    AspNetUsers ||--o{ Notifications : "UserId"
    AspNetUsers ||--o{ Contests : "CreatorId"
    Contests ||--o{ ContestParticipants : "ContestId"
    AspNetUsers ||--o{ ContestParticipants : "UserId"
    Contests ||--o{ Problems : "ContestId"
    Problems ||--o{ TestCases : "ProblemId"
    Problems ||--o{ Submissions : "ProblemId"
    ProgrammingLanguages ||--o{ Submissions : "ProgrammingLanguageId"
    AspNetUsers ||--o{ Submissions : "UserId"
    Submissions ||--o{ SubmissionTestResults : "SubmissionId"
    TestCases ||--o{ SubmissionTestResults : "TestCaseId"
    AspNetRoles {
        nvarchar Id PK
        nvarchar Name
    }
    AspNetUserRoles {
        nvarchar UserId PK,FK
        nvarchar RoleId PK,FK
    }
    AspNetUsers {
        nvarchar Id PK
        datetime2 CreatedOn
        nvarchar Email
        nvarchar FirstName
        tinyint Grade
        nvarchar LastName
        int SchoolId FK
        nvarchar UserName
    }
    Schools {
        int Id PK
        nvarchar City
        nvarchar Name
    }
    Notifications {
        int Id PK
        datetime2 CreatedOn
        bit IsRead
        nvarchar Link
        nvarchar Message
        nvarchar Title
        nvarchar UserId FK
    }
    Contests {
        int Id PK
        datetime2 CreatedOn
        nvarchar CreatorId FK
        nvarchar Description
        datetime2 EndTime
        bit IsPublished
        tinyint MaxGrade
        int MaxParticipants
        tinyint MinGrade
        datetime2 RegistrationEnd
        datetime2 RegistrationStart
        int ScoringType
        datetime2 StartTime
        nvarchar Title
    }
    ContestParticipants {
        int ContestId PK,FK
        nvarchar UserId PK,FK
        tinyint Grade
        bit IsDisqualified
        datetime2 RegisteredOn
    }
    Problems {
        int Id PK
        int CheckerType
        int ContestId FK
        datetime2 CreatedOn
        int MemoryLimitMb
        int OrderIndex
        nvarchar Statement
        int TimeLimitMs
        nvarchar Title
    }
    TestCases {
        int Id PK
        nvarchar ExpectedOutput
        nvarchar Input
        bit IsSample
        int OrderIndex
        int Points
        int ProblemId FK
    }
    ProgrammingLanguages {
        int Id PK
        nvarchar Code UK
        nvarchar Name UK
        nvarchar SourceFileName
        nvarchar CompileCommand
        nvarchar RunCommand
        bit IsEnabled
    }
    Submissions {
        int Id PK
        nvarchar CompilerOutput
        int ExecutionTimeMs
        datetime2 JudgedOn
        int MemoryUsedKb
        int Points
        int ProblemId FK
        int ProgrammingLanguageId FK
        nvarchar SourceCode
        int Status
        datetime2 SubmittedOn
        nvarchar UserId FK
    }
    SubmissionTestResults {
        int SubmissionId PK,FK
        int TestCaseId PK,FK
        nvarchar CheckerMessage
        int ExecutionTimeMs
        int MemoryUsedKb
        int PointsAwarded
        int Verdict
    }
```

### Правила при изтриване

| Връзка | При изтриване | Причина |
|--------|---------------|---------|
| Състезание → задачи, записани участници | изтриват се | Принадлежат само на състезанието |
| Задача → тестове | изтриват се | Принадлежат само на задачата |
| Решение / тест → резултати по тестове | изтриват се | Нямат смисъл без решението или теста |
| Потребител → известия | изтриват се | Лични са |
| Задача, потребител или език → решения | **забранено** | Решенията са история на състезанието и влизат в класирането |
| Организатор → състезания | **забранено** | Състезанието не изчезва заедно с организатора |
| Потребител → записвания | **забранено** | Класирането трябва да остане пълно |
| Училище → потребители | полето става празно | Потребителят остава, но без училище |

Няма таблица, до която каскадното изтриване да стига от една и съща таблица по два различни пътя. SQL Server отказва да създаде такава база.

### Ограничения

- `CK_Contests_RegistrationPeriod`, `CK_Contests_RegistrationBeforeStart`, `CK_Contests_Duration`: записването започва преди да свърши, приключва преди старта, а стартът е преди края.
- `CK_Contests_Grades`, `CK_AspNetUsers_Grade`: класът е между 1 и 12, а най-ниският допустим клас не е по-голям от най-високия.
- `CK_Problems_TimeLimit`, `CK_Problems_MemoryLimit`: лимитите са положителни.
- `CK_TestCases_Points`, `CK_Submissions_Points`, `CK_SubmissionTestResults_Points`: точките не са отрицателни.
- Уникални индекси: един участник веднъж в състезание, неповтарящ се пореден номер на задача и на тест, уникално име на език, уникално училище в населено място.

Правилата, които зависят от текущия момент (записване само в срока, решения само по време на състезанието, класът на участника), се проверяват в бизнес логиката (`Services`) и са покрити с unit тестове.

### Начални данни (seeding)

1. **В миграциите (`HasData`):** трите роли и петте езика (C++ 17, C#, Java, Python 3, JavaScript).
2. **При стартиране (`Seeding/`)**, ако `Seeding:Enabled` е `true` (включено при разработка): 3 училища, 5 демо акаунта (администратор, организатор, трима участници) и 3 демо състезания:
   - „Есенно състезание по програмиране“: приключило, с решения и класиране по IOI;
   - „Тренировъчно състезание“: тече в момента, класиране по ICPC; демо участникът е записан и може веднага да изпраща решения;
   - „Зимно състезание по програмиране“: предстоящо, с отворено записване.

Всеки seeder проверява дали данните вече съществуват, затова повторното стартиране не ги дублира. Паролата на демо акаунтите се задава с User Secrets (`Seeding:DemoPassword`) и не е в хранилището.

### Миграции

```bash
# възстановяване на инструмента dotnet-ef (веднъж)
dotnet tool restore

# нова миграция след промяна на Entities
dotnet ef migrations add <Име> --project src/OnlineCodingCompetition.Data --startup-project src/OnlineCodingCompetition.Web

# прилагане към базата (приложението прави това и само при стартиране)
dotnet ef database update --project src/OnlineCodingCompetition.Data --startup-project src/OnlineCodingCompetition.Web
```

CI проверява при всеки push, че няма промени в модела без миграция (`dotnet ef migrations has-pending-model-changes`).

| Миграция | Промяна |
|----------|---------|
| `InitialCreate` | Всички таблици, ограничения, роли и езици |
| `LanguageCodeAndSourceFile` | Код на езика и име на файла с кода, които проверката използва |

## 2.7. Сигурност

| Заплаха или изискване | Мярка |
|-----------------------|-------|
| Неоторизиран достъп | ASP.NET Core Identity, роли, `[Authorize]` на контролерите; бизнес логиката проверява и собствеността (организаторът управлява само своите състезания) |
| Кражба на сесия | Бисквитките са HttpOnly, Secure и SameSite; изтичат след 8 часа без активност |
| Отгатване на парола | Минимум 8 символа с главна и малка буква и цифра; профилът се заключва за 10 минути след 5 грешни опита |
| CSRF | Всички POST заявки изискват anti-forgery токен (`AutoValidateAntiforgeryTokenAttribute`) |
| XSS | Razor кодира всички данни; условията на задачите са Markdown, в който HTML е забранен |
| SQL Injection | Entity Framework Core изпраща всички стойности като параметри |
| Чувствителни настройки | Паролата на демо акаунтите и низът за връзка към сървъра се задават с User Secrets или променливи на средата |
| Злонамерен код в решение | Отделен процес, временна папка, лимит за време, памет и изход (пълна изолация с контейнер предстои) |
| Грешки | Персонализирани страници за 404, 403 и 500 без технически подробности |

## 2.8. Технологии

| Технология | Версия | За какво се използва |
|------------|--------|----------------------|
| C# и .NET | 8 | Език и платформа |
| ASP.NET Core MVC и Razor | 8 | Сървърна част и изгледи |
| ASP.NET Core Identity | 8 | Регистрация, вход, роли |
| Entity Framework Core | 8 | Достъп до данни, миграции |
| MS SQL Server | 2019+ / LocalDB | База данни |
| Roslyn (Microsoft.CodeAnalysis.CSharp) | 4.5 | Компилиране на решенията на C# |
| Markdig | 0.37 | Условията на задачите в Markdown |
| Bootstrap | 5 | Адаптивен интерфейс |
| xUnit, SQLite в паметта, WebApplicationFactory | – | Unit и интеграционни тестове |
| GitHub Actions | – | Автоматично компилиране и тестване (CI) |
