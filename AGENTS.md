# Repository Guidelines

## Project Structure & Module Organization
- `Assets/root/Runtime/`: Core runtime C# code (e.g., `Container.cs`). Ships in the package.
- `Assets/root/Editor/`: Editor-only utilities; compiled only inside the Unity Editor.
- `Assets/root/Tests/Editor/` and `Assets/root/Tests/Runtime/`: NUnit tests via Unity Test Framework (`*.asmdef` included).
- `Assets/root/package.json`, `README.md`, `LICENSE`, `CHANGELOG.md`: Package metadata and docs.
- `Docs/`: Deployment guides (GitHub, OpenUPM, npm).
- `Commands/`: Helper scripts for versioning and releases (Windows `.bat`).

## Build, Test, and Development Commands
- Open in Unity or Rider: add `Assets/root` as a local package or work in-place.
- Editor Test Runner: Unity → Window → Test Runner → EditMode/PlayMode.
- CLI tests (example): `/path/to/Unity -projectPath . -batchmode -quit -runTests -testPlatform EditMode -logFile Logs/editmode.log -testResults Logs/editmode.xml`.
- Release helpers (Windows): `Commands/npm_version_patch.bat`, `Commands/npm_version_minor.bat`, `Commands/github_release.bat`, `Commands/npm_deploy.bat`.

## Coding Style & Naming Conventions
- C#: 4 spaces; Allman braces; one type per file.
- Namespaces: `LightDI` and `LightDI.Tests`; mirror folder layout.
- Classes/Methods/Properties: PascalCase. Locals/params: camelCase. Private fields: `_camelCase`. Interfaces: `IType`.
- Editor-only code must live under `Editor/`. Keep runtime free of editor APIs.

## Testing Guidelines
- Framework: Unity Test Framework (NUnit). Use `Assert.*` and clear Arrange/Act/Assert.
- File naming: `*Tests.cs`; method pattern: `Scenario_ExpectedBehavior`.
- Location: EditMode tests in `Tests/Editor/`; PlayMode in `Tests/Runtime/`.
- Cover public API and error paths (e.g., unregistered resolve). Run all tests before PRs.

## Commit & Pull Request Guidelines
- Commits: imperative subject (<72 chars), with context in body; reference issues (`#123`) when applicable.
- PRs: concise description, test plan, linked issues; include screenshots if editor UI/assets change.
- Releasing: bump version using `Commands/npm_version_*` and follow `Docs/Deploy-*` guides. Ensure tests pass and changelog is updated.

