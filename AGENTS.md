# HyperPresentation

- Keep the toolkit cross-platform and app-neutral. Do not add a UI toolkit, XAML, or app-specific types.
- Keep controls accessible and preserve keyboard and screen-reader behavior.
- Keep shipped code trim and Native AOT safe. Use the existing analyzers without suppressing warnings.
- Keep rendering and frame hot paths allocation-free. Use `Dictionary` or `HashSet`, not frozen collections.
