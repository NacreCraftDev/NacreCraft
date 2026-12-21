

# NC Error Codes
Every diagnostic pit reports carries a stable code. The code is what a script or a CI rule matches; the message, span and notes are what a person reads. `pit explain <code>` prints the full text of one code, and `pit explain` without an argument lists every code this pit knows.

```bash
pit explain NCP003
pit explain NCH
pit explain
```

## Reading a diagnostic

A build or hook check prints the human and short forms on stdout; the json and xml documents go to stderr. Each form ends with a summary:

```text
error[NC0001]: `NcGui` is not declared by the catalog
 --> ClientEntry.cs:12:9
   |
12 |         NcGui.OpenScreen("main");
   |         ^^^^^
   |
   = note: the template catalog is the authoritative api list for this kernel
   = help: check the type name, or pull the current example with `pit template view`
```

| Option | Effect |
| --- | --- |
| `--error-format human\|short\|json\|xml` | The shape of the output. `human` is the block above, `short` is one line per diagnostic, `json` and `xml` carry the same fields as data |
| `-A <code>`, `--allow <code>` | Drop the code |
| `-W <code>`, `--warn <code>` | Report the code as a warning |
| `-D <code>`, `--deny <code>` | Report the code as an error |
| `-F <code>`, `--forbid <code>` | Report as an error and refuse any later attempt to lower it |
| `--error-count <n>` | Report at most `n` errors; the rest are counted in a closing note |

The code argument takes a comma separated list, so `-A NCP001,NCP002` works. The flags apply to every tool that reports diagnostics, not only `build`. Identical diagnostics are folded under one header with a site count instead of being repeated.

`warning: N warnings emitted` and `error: aborting due to N previous error(s)` close a batch; when a documented code was reported, the footer points at `pit explain` for it.
