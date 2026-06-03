# Inventory RPG — Lab 36

Це лабораторна робота з об'єктно-орієнтованого програмування: проект "Inventory RPG" з акцентом на тестування, fault-handling та якість коду.

> Увага: основні файли проекту розташовані в підпапці `lab36/`.

## Структура

- `lab36/.github/workflows/dotnet.yml` — CI для .NET з тестами та покриттям
- `lab36/docs/` — документація по ітерації та тестовій стратегії
- `lab36/TESTING.md` — інструкції для запуску та coverage
- `lab36/tests/InventoryRPG.Tests/` — unit та integration тести

## Як запустити

Відкрийте термінал у корені репозиторію і виконайте:

```bash
cd lab36
dotnet test
```

## Тести

- `dotnet test` — запуск усіх тестів
- `dotnet test --filter "FullyQualifiedName~UnitTests"` — тільки unit тести
- `dotnet test --filter "FullyQualifiedName~IntegrationTests"` — тільки integration тести

## Coverage

Для локального generування coverage використовуйте:

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover /p:CoverletOutput=./TestResults/coverage.opencover.xml /p:Exclude="[InventoryRPG.Console]*"
```

## CI

GitHub Actions запускається на `main` та `develop` і виконує:

- `dotnet restore`
- `dotnet build`
- `dotnet test` з покриттям
- перевірку порогу покриття
- завантаження артефактів тестів
