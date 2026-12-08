# Спринт 4 – Архитектура

## 1. Слоеве и компоненти

```mermaid
flowchart TB
    UI["SchoolLibrary.Wpf<br/>(MainWindow – WPF потребителски интерфейс)"]
    SVC["LibraryService<br/>(бизнес правила, валидация)"]
    REPOI["ILibraryRepository<br/>(интерфейс)"]
    REPO["SqliteLibraryRepository<br/>(SchoolLibrary.Data)"]
    DB[("library.db<br/>SQLite")]
    MODELS["Модели: Book, BookCopy, Reader, Loan"]

    UI --> SVC
    SVC --> REPOI
    REPO -. имплементира .-> REPOI
    REPO --> DB
    SVC --> MODELS
    REPO --> MODELS
```

Същото в текст:

```
┌──────────────────────────────┐
│ SchoolLibrary.Wpf  (UI)      │  показва данни, събира въвеждане, показва съобщения
└──────────────┬───────────────┘
               │ извиква
┌──────────────▼───────────────┐
│ SchoolLibrary.Core           │
│  LibraryService              │  всички правила: заемане, връщане, просрочие, търсене
│  ILibraryRepository          │  контракт за хранилището
│  Models: Book, BookCopy,     │
│          Reader, Loan        │
└──────────────▲───────────────┘
               │ имплементира
┌──────────────┴───────────────┐
│ SchoolLibrary.Data           │
│  SqliteLibraryRepository     │  SQL, транзакции, уникални индекси
└──────────────┬───────────────┘
               ▼
          library.db (SQLite, %LocalAppData%\SchoolLibrary\)
```

**Принцип:** Core не знае нито за WPF, нито за SQLite. Това позволява тестване на правилата без интерфейс и смяна на хранилището.

## 2. Класове и отговорности

| Клас / компонент | Проект | Отговорност |
|------------------|--------|-------------|
| `Book` | Core | Заглавие, автор, ISBN, година (библиографски запис) |
| `BookCopy` | Core | Физически екземпляр: уникален `InventoryNumber`, статус Свободен/Зает |
| `Reader` | Core | Читател: уникален `ReaderCode`, име, клас, активен |
| `Loan` | Core | Заем: екземпляр, читател, дата на заемане, краен срок, дата на връщане |
| `BookSearchResult`, `LoanView` | Core | Модели за показване (книга + наличност; заем с имена и дни просрочие) |
| `LibraryService` | Core | Валидация и бизнес правила; единствената точка, през която UI променя данни |
| `LibraryException` | Core | Грешка с разбираемо съобщение за потребителя |
| `ILibraryRepository` | Core | Контракт за четене/запис |
| `SqliteLibraryRepository` | Data | Реализация със SQLite; създава схемата; транзакции при заемане/връщане |
| `MainWindow` | Wpf | Раздели Книги / Читатели / Заемане и връщане / Просрочени |
| `DemoData` | Core | Демо данни за защитата |

## 3. Връзки между класовете (UML)

```mermaid
classDiagram
    class Book {
        +int Id
        +string Title
        +string Author
        +string? Isbn
        +int? Year
    }
    class BookCopy {
        +int Id
        +int BookId
        +string InventoryNumber
        +CopyStatus Status
    }
    class Reader {
        +int Id
        +string ReaderCode
        +string FullName
        +string? ClassName
        +bool IsActive
    }
    class Loan {
        +int Id
        +int BookCopyId
        +int ReaderId
        +DateTime LoanDate
        +DateTime DueDate
        +DateTime? ReturnDate
    }
    class LibraryService {
        +AddBook()
        +AddCopy()
        +AddReader()
        +BorrowCopy()
        +ReturnCopy()
        +SearchBooks()
        +GetOverdueLoans()
    }
    class ILibraryRepository {
        <<interface>>
    }
    class SqliteLibraryRepository
    class MainWindow

    Book "1" --> "0..*" BookCopy : има екземпляри
    BookCopy "1" --> "0..*" Loan : се заема в
    Reader "1" --> "0..*" Loan : прави
    LibraryService --> ILibraryRepository : използва
    SqliteLibraryRepository ..|> ILibraryRepository
    MainWindow --> LibraryService : извиква
```

## 4. Схема на базата данни

```
Books(Id PK, Title, Author, Isbn UNIQUE*, Year)
BookCopies(Id PK, BookId FK→Books, InventoryNumber UNIQUE, Status 0/1)
Readers(Id PK, ReaderCode UNIQUE, FullName, ClassName, IsActive)
Loans(Id PK, BookCopyId FK→BookCopies, ReaderId FK→Readers, LoanDate, DueDate, ReturnDate NULL)
   UNIQUE INDEX върху Loans(BookCopyId) WHERE ReturnDate IS NULL   ← не допуска двойно заемане
* Isbn е уникален, когато е попълнен.
```

## 5. Папкова структура

```
SchoolLibrary/
├── SchoolLibrary.sln
├── README.md
├── BACKLOG.md
├── .gitignore
├── docs/                         документи от всички спринтове
├── src/
│   ├── SchoolLibrary.Core/       модели + услуги (без зависимости)
│   ├── SchoolLibrary.Data/       SQLite хранилище
│   └── SchoolLibrary.Wpf/        WPF интерфейс
└── tests/
    └── SchoolLibrary.Tests/      xUnit тестове
```

## 6. Ключови решения

| Решение | Причина |
|---------|---------|
| Отделни `Book` и `BookCopy` | Едно заглавие има много физически бройки; заема се бройка |
| Правилата в `LibraryService`, не в UI | Тестваемост и повторна употреба |
| Текущата дата се подава като `Func<DateTime>` | Тестове на просрочие без изчакване |
| SQLite файл с `Microsoft.Data.Sqlite` | Без сървър; лесно за училищен компютър |
| Двойна защита срещу двойно заемане (код + уникален индекс) | Целостта не зависи само от UI |
| Заемането/връщането са транзакции | Няма наполовина записано състояние |

## 7. Първи commit (Git)
Вижте [`git_workflow.md`](git_workflow.md) за препоръчана последователност от commit-и.
