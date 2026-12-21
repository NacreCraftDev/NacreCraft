# PIT JavaScript Tasks

A task can run JavaScript with a `<Script>` step instead of a shell command. The script runs in the pit process, with the project config and the shared pit helpers exposed as objects. A task chain works the same way as with any other step:

```xml
<Tasks>
  <Task Name="verify" Description="build then report" Depends="build">
    <Script><![CDATA[
      log.info("hello");
      log.info("checked " + project.sources.length + " source files");
    ]]></Script>
  </Task>

  <Task Name="build" Description="compile the mod">
    <Exec>pit build</Exec>
  </Task>
</Tasks>
```

The source can be written inline, or a `File` attribute can point at a script relative to the project root:

```xml
<Script File="tools/check.js" />
```

## API surface

- `log.info(message)`, `log.warn(message)`, `log.error(message)` — write one line to the task output.
- `project.dir`, `project.path`, `project.name`, `project.modId`, `project.modVersion`, `project.configuration` — where the task runs and what the project is.
- `project.build.assemblyName`, `project.build.output`, `project.build.outputType`, `project.build.nullable`, `project.build.allowUnsafe`, `project.build.langVersion` — the build settings.
- `project.tasks`, `project.packages`, `project.sources` — the declared tasks, package references and source files.
- `project.manifest` — the values of `ncmod.json`, `null` when the folder has none.
- `fs.read(path)`, `fs.write(path, text)`, `fs.exists(path)`, `fs.glob(pattern)`, `fs.list(pattern)`, `fs.mkdir(path)`, `fs.remove(path)`, `fs.copy(from, to)` — file access, kept inside the project directory.
- `path.join(left, right)`, `path.dirname(path)`, `path.basename(path)`, `path.extname(path)`, `path.absolute(path)`, `path.relative(from, to)` — path arithmetic.
- `env.get(name)`, `env.names()` — environment variables.
- `hash.sha256(text)`, `hash.sha256File(path)` — lowercase hex digests.
- `xml.select(text, xpath)`, `xml.root(text)` — xml nodes with `name`, `value`, `attributes` and `attribute(name)`.
- `syntax.query(kind)` — every syntax node of that Roslyn kind, each with `kind`, `file`, `line`, `column`, `name` and `text`.
- `syntax.walk(kind, callback)` — visit the matching nodes one at a time instead of building the whole list in the script.

## Limits

Scripts are interpreted by Jint, so a tight loop is slow; keep heavy analysis in pit and use the script for rules and orchestration. A script is limited to 30 seconds, ten million statements, 256 MB of memory and a recursion depth of 128. A syntax error or an exception reports its file, line and column.

## CLR access

CLR access is off by default. Add `AllowClr="true"` to `<Tasks>` when a script needs the full CLR:

```xml
<Tasks AllowClr="true">
  <Task Name="info" Description="read the machine name">
    <Script><![CDATA[
      log.info(System.Environment.MachineName);
    ]]></Script>
  </Task>
</Tasks>
```

With `AllowClr` on, the `fs` restriction no longer applies: the script can reach every file and process the tool can.
