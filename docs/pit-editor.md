# PIT Editor Support

The `VSCode/` extension (`NacreCraft NcMod`) starts the language server and adds the project and task views, a settings page and the `.ncproj` language support. It activates when the workspace contains a `.ncproj` or `ncmod.json`.

- C# and JavaScript completion, including buffers that are not saved yet. A completion request never starts a full build unless `completion.build` is set to `on`; it is `off` by default.
- Diagnostics for C# syntax, the mod API catalog, hook rules, the manifest contract and JavaScript syntax, published as the file changes.
- `project.load` decides how many projects are loaded: `onDemand` (default) loads a project when its `.ncproj` is opened or edited, together with its project references; `all` loads every project in the workspace at startup. A bootstrap config loads the projects it references.
- Script completion and checking use the language server's `nacrecraft/scriptComplete` and `nacrecraft/scriptCheck` requests; project listing and loading use `nacrecraft/projects` and `nacrecraft/projectLoad`.

The extension settings live in its own `config.json` under the extension storage and are edited from the settings page, not from `settings.json`.
