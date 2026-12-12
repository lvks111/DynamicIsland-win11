# Contributing

Thanks for your interest! Bug reports, ideas and pull requests are welcome, in English or Spanish.

## Before you start

- For a bug or an idea, [open an issue](https://github.com/lvks111/DynamicIsland-win11/issues/new/choose).
- For a large change, open an issue first, so we can agree on it before you spend time on the code.

## Build and test

You need Windows 10 or 11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later.

```powershell
dotnet build
dotnet test
dotnet run --project src/DynamicIsland
```

Only one island can be open at a time: close yours before running the one you are changing.

## Pull requests

- Build without warnings and with the tests passing: CI checks both.
- Add tests for new logic. Anything that depends on time uses the fake clock of the tests.
- Write code, comments and commits in English.
- Put every visible text in both `Strings.resx` (English) and `Strings.es.resx` (Spanish), with the same key. If you don't speak one of them, say so in the pull request and we will help.
- If you change something users see, update `README.md` and `README.es.md`.
- The island must not take the focus from the active window, nor use CPU when there is nothing to show.

By contributing, you agree that your work is published under the [MIT license](LICENSE).
