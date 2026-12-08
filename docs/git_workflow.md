# Работа с Git в екипа

## Първоначална настройка (Спринт 4)

```bash
cd SchoolLibrary
git init -b main
git config user.name  "Вашето име"
git config user.email "ваш@имейл"
git add .
git commit -m "chore: initial project structure, architecture docs and backlog"
```

Свържете отдалечено хранилище (GitHub/GitLab) и качете:

```bash
git remote add origin <URL>
git push -u origin main
```

## Препоръчана последователност от commit-и (по спринтове)

| Спринт | Примерно съобщение |
|--------|--------------------|
| 1–3 | `docs: problem statement, requirements, user stories, prototype` |
| 4 | `chore: solution structure, README, .gitignore, backlog` |
| 5 | `feat: books, copies and readers with validation` · `test: books and readers` |
| 6 | `feat: borrow and return` · `test: loan rules` |
| 7 | `feat: search, overdue rules, SQLite persistence` |
| 8 | `test: test plan, regression suite, defect register` · `fix: <описание на дефект>` |
| 9 | `docs: user guide, demo scenario` · `docs: contribution evidence` |

## Правила за екипа
1. Всеки работи в **собствен клон**: `git switch -c feature/<кратко-име>`.
2. Малки, смислени commit-и; съобщение = *какво и защо*.
3. Преди `merge` – `dotnet test` минава.
4. Не се commit-ват `bin/`, `obj/`, `*.db` (вече са в `.gitignore`).

## Доказателства за индивидуален принос (Спринт 9)
```bash
git shortlog -sn                                  # брой commit-и на човек
git log --author="Име" --oneline                  # commit-и на човек
git log --author="Име" --stat                     # засегнати файлове
git blame src/SchoolLibrary.Core/Services/LibraryService.cs
```
