# Contributing to HyperPresentation

## Report a problem or suggest a feature

For a bug, include the HyperPresentation version, operating system, window system (Wayland, X11, Win32 or Cocoa), render backend, steps to reproduce, and what you expected to happen. For a feature request, describe what your app needs to do and where HyperPresentation gets in the way. [Bug and feature forms](https://github.com/glennawatson/HyperPresentation/issues/new/choose).

Report suspected vulnerabilities privately. [Security policy](SECURITY.md).

## Build and test

Use the .NET 11 SDK and install the .NET 10 runtime to run tests for both target frameworks.

```sh
cd src
dotnet build HyperPresentation.slnx -c Release -v q --nologo
```

Run the test project for the area you changed. For example, from the same `src` directory:

```sh
dotnet test --project "$PWD/tests/HyperPresentation.Windowing.Tests/HyperPresentation.Windowing.Tests.csproj" -c Release --no-restore -v q --nologo
```

Add automated tests for major new functionality. For a bug fix, add or extend a regression test that reproduces the problem. Include a benchmark for each new feature and compare it with the baseline under the same conditions. [Test projects](src/tests) · [Benchmarks](src/benchmarks) · [Tools](src/tools/README.md).

## Accessibility

HyperPresentation publishes every window to the system's screen readers through AT-SPI, UI Automation or NSAccessibility. When you add a control or an event, check that it reaches the accessibility tree with a role, a name and the right states, and that focus changes are announced.

## Submit a pull request

1. Fork HyperPresentation and create a branch from `main`.
2. Keep the change focused on one problem and follow the repository’s [editor settings](.editorconfig).
3. Open a pull request against `main`. Explain what changes for an app that uses HyperPresentation, link any related issue, and list the tests you ran and the platforms you ran them on.
