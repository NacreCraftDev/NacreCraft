# NCWA Commands

| Command | What it does |
|---|---|
| `login` | Sign in through the device authorization flow |
| `logout` | Remove the local token and revoke it on the server |
| `status` | Show the stored account and token state |
| `profile` | Show your account details |
| `profile name` | Change your user name |
| `profile avatar` | Upload or clear the avatar |
| `profile links` | List the sign-in providers and their link state |
| `mods` | List published projects |
| `issues` | List issues, or print one issue and selected fields |
| `search` | Search published projects |
| `mod get` | Print the full project data |
| `mod field` | Print one project field |
| `mod download` | Download a version, newest release by default |
| `mod versions` | List every version of a project |
| `mod delete-version` | Delete one version and its file |
| `mod set` | Change a project field you own |
| `mod upload` | Publish a new version with a file |
| `mod visibility` | Show or change the project visibility |
| `mod create` | Create a project owned by your account |
| `version` | Print the version |

Commands that read public project or issue data work without a signed-in account. Profile changes need a token.

## `login`

```sh
ncwa login [--no-browser]
```

Prints a one-time code and the approval address, then waits for the browser confirmation. The issued token is stored in the system keyring. `--no-browser` keeps the address on screen instead of opening a browser.

## `logout`

```sh
ncwa logout
```

Revokes the token on the server when it can be reached, then removes the local copy either way.

## `status`

```sh
ncwa status
```

Shows the site address, the account and the token expiry, and reports whether the server still accepts the token.

## `profile`

```sh
ncwa profile
ncwa profile name <user-name>
ncwa profile avatar <path>
ncwa profile avatar --clear
ncwa profile links
ncwa profile link <provider> [--no-browser]
ncwa profile unlink <provider>
```

`profile` prints the account id, user name, email, creation time and avatar summary. `name` renames the account and prints the updated details. `avatar` accepts a png, jpg, gif or webp image up to 256 KB; `--clear` removes the image.

`profile links` lists every sign-in backend the server has enabled together with the identity currently linked to it. `link` asks the server for a one-time link and opens it in the browser, where the provider's authorization finishes the link; the link expires after ten minutes. `unlink` removes it and requires a password on the account, otherwise the account would be unreachable. Provider ids match the ones on the sign-in page, for example `github`, `microsoft`, `modrinth`, `gitlab`, `bitbucket` or `gitee`.

## `mods`

```sh
ncwa mods
```

Lists published projects as a table with the latest version, version count and download count.

## `search`

```sh
ncwa search <query>
```

Matches the query against project names and descriptions, case-insensitively, and prints the same table as `mods`. Multi-word queries are joined with spaces.

## `issues`

```sh
ncwa issues [id] [field] [-o path]
ncwa issues --status open
ncwa issues 12 --fields id,title,status,product
```

Without an id, lists the issue tracker as a table; `--status open|closed|all` narrows the list (`all` by default). With an id, prints the full issue JSON. A field name as the second positional argument or `--field <name>` prints that single value as plain text or JSON; `--fields a,b,c` prints a JSON object with only the requested fields. `-o` writes the output to a file.

Available issue fields are `id`, `title`, `description`, `steps`, `product`, `severity`, `status`, `reporter` and `createdAt`.

## `mod get`

```sh
ncwa mod get <id-or-name> [-o path]
```

Prints the project JSON, including its versions and files. With `-o` the JSON is written to the given path instead and the path is printed.

## `mod field`

```sh
ncwa mod field <id-or-name> <field> [-o path]
```

Prints a single field as plain text or JSON. Supported fields:

| Field | Value |
|---|---|
| `name` | Project name |
| `description` | Project description |
| `author` / `authorUid` | Author account id |
| `versionCount` | Number of versions |
| `downloads` | Download count |
| `createdAt` / `updatedAt` | Timestamps |
| `latestVersion` | Newest version number |
| `latestVersionId` | Newest version id |
| `latestFileSha512` | Newest file checksum |
| `latestFileSize` | Newest file size in bytes |
| `latestFileName` | Newest file name |

`-o` writes the value to a file instead, and the path is printed.

## `mod download`

```sh
ncwa mod download <id-or-name> [-o path] [--version v] [--loader name] [--game-version v] [--with-dependencies]
```

Downloads one version and prints the saved path. Without `--version` the newest release is taken, then the newest beta, then alpha; `--loader` and `--game-version` narrow the choice, and versions that declare no loader or game version are treated as compatible. `--version` accepts a version number or a version id and skips the channel preference.

`-o` may name a file or an existing directory; without it the file is written to the current directory under its server file name. `--with-dependencies` also downloads every required dependency next to the main file, following their own requirements up to five levels; optional and incompatible dependencies are ignored, and anything that cannot be resolved is reported as skipped. An anonymous download still counts towards the project total.

## `mod versions`

```sh
ncwa mod versions <id-or-name>
```

Lists every version with its channel, game versions, file size and creation date.

## `mod delete-version`

```sh
ncwa mod delete-version <id-or-name> <version> [--yes]
```

Deletes one version together with its file. `<version>` accepts a version number or a version id; the command asks for confirmation unless `--yes` is given.

## `mod set`

```sh
ncwa mod set <id-or-name> <field> <value> [-o path]
```

Changes one field of a project you own and prints the updated project JSON. Supported fields:

| Field | Value |
|---|---|
| `name` | Project name, 1 to 64 characters |
| `description` | Project description, empty to clear |
| `icon` | Local image path or data URL, empty to clear |

A local `icon` path is read and sent as a data URL (png, jpeg, gif, webp).

## `mod upload`

```sh
ncwa mod upload <id-or-name> <version> <file> [--version-name text] [--channel release|beta|alpha]
    [--changelog text-or-file] [--depends-on a,b]
    [--game-versions a,b] [--loader-versions a,b]
```

Creates the version first, then uploads the file, including multipart for large archives. A failed upload aborts the pending object on the server. The command prints the version id and the uploaded size.

`--version-name` is a short display name, `--channel` marks the version as release (default), beta or alpha, and `--changelog` takes either the text itself or a path to a text file. `--depends-on` accepts a comma separated list of `<id-or-name>[:required|optional|incompatible]`; the project name is resolved to its id before the version is created.

## `mod visibility`

```sh
ncwa mod visibility <id-or-name> [--public|--private]
```

Prints whether the project is public and whether it has passed review. `--public` and `--private` change the flag, but the server refuses the change until review has passed.

## `mod create`

```sh
ncwa mod create [name] [description]
```

Creates a project owned by the signed-in account. Missing fields are asked for in order, so the bare `ncwa mod create` works as a guided flow. New projects start hidden and stay locked until review.

## `version`

```sh
ncwa version
```

Prints the installed version.
