# Училищна библиотека (WPF + SQLite)

Настолно приложение за управление на училищна библиотека: книги, екземпляри, читатели, заемане, връщане, търсене и просрочия. Данните се пазят в SQLite файл.

## Изисквания
- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (за изграждане) – WPF работи само под Windows
- Visual Studio 2022 (по желание)

## Инсталиране и стартиране

**С Visual Studio 2022:** отворете `SchoolLibrary.sln`, задайте `SchoolLibrary.Wpf` за стартов проект, натиснете **F5**. NuGet пакетите се свалят автоматично.

**От командния ред:**
```bash
dotnet restore
dotnet build
dotnet run --project src/SchoolLibrary.Wpf
```

**Тестове:**
```bash
dotnet test
```

**Готов .exe (за предаване):**
```bash
dotnet publish src/SchoolLibrary.Wpf -c Release -r win-x64 --self-contained false -o publish
```
След това стартирайте `publish\SchoolLibrary.exe` (изисква .NET 8 Desktop Runtime).

## Къде са данните
`%LocalAppData%\SchoolLibrary\library.db` (SQLite). За ново чисто начало затворете програмата и изтрийте файла. За резервно копие го копирайте.

При първо стартиране: бутон **Демо данни** (горе вдясно) или **Зареди демо данни** в празния каталог.

## Структура
```
SchoolLibrary.sln
src/SchoolLibrary.Core/    модели и бизнес логика (LibraryService)
src/SchoolLibrary.Data/    SQLite хранилище (SqliteLibraryRepository)
src/SchoolLibrary.Wpf/     WPF интерфейс (MainWindow)
tests/SchoolLibrary.Tests/ xUnit тестове
docs/                      документация по спринтове 1–9
BACKLOG.md                 приоритизиран backlog
```

## Основни правила
Срок 14 дни · максимум 3 активни заема на читател · просрочен заем блокира нови заемания · един екземпляр – един активен заем.

## Документация
| Спринт | Документ |
|--------|----------|
| 1 | [docs/01_problem_and_goal.md](docs/01_problem_and_goal.md) |
| 2 | [docs/02_requirements_and_backlog.md](docs/02_requirements_and_backlog.md), [BACKLOG.md](BACKLOG.md) |
| 3 | [user stories и use cases](docs/03_user_stories_and_use_cases.md), [прототип](docs/03_prototype.md), [тест за използваемост](docs/03_usability_test_protocol.md) |
| 4 | [docs/04_architecture.md](docs/04_architecture.md), [Git](docs/git_workflow.md) |
| 5 | [docs/05_books_and_readers.md](docs/05_books_and_readers.md) |
| 6 | [docs/06_loans.md](docs/06_loans.md) |
| 7 | [docs/07_search_overdue_storage.md](docs/07_search_overdue_storage.md) |
| 8 | [тест план](docs/08_test_plan.md), [резултати](docs/08_test_results.md), [дефекти](docs/08_defect_register.md) |
| 9 | [ръководство](docs/09_user_guide.md), [демо](docs/09_demo_scenario.md), [защита и принос](docs/09_defense_and_contribution.md), [бъдещи подобрения](docs/09_future_improvements.md) |

## Екип
ПОПЪЛВА СЕ – имена и отговорности.
