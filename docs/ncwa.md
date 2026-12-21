# NCWA - NacreCraft.WebApp

`ncwa` is the command line client for a NacreCraft account. It signs in through the device authorization flow, keeps the access token in the operating system keyring and exposes the project endpoints of the site without a browser session.

## Install

```sh
dotnet tool install -g NacreCraft.WebApp
```

The package needs the .NET 11 runtime.

## Sign in

```sh
ncwa login
```

The command prints a one-time code and the approval address. Confirm the code in a browser; the client receives the token over its live connection and stores it in the system keyring. `--no-browser` keeps the address on screen instead of opening a browser.

`ncwa status` shows the stored account and whether the server still accepts the token, and `ncwa logout` removes the local token and revokes it on the server.

## Project files

`ncwa mod versions` lists every version, `ncwa mod upload` publishes a new one with an optional channel, changelog and dependency list, and `ncwa mod delete-version` removes one. `ncwa mod download` picks the newest release unless `--version`, `--loader` or `--game-version` narrow it, and `--with-dependencies` also fetches required dependencies.

## Issues

`ncwa issues` reads the public tracker without a browser session. `ncwa issues <id>` prints the full report JSON, `ncwa issues <id> <field>` prints one field, and `--fields id,title,status` selects several. `--status open|closed|all` narrows the list.

## Troubleshooting

| Variable | Effect |
| --- | --- |
| `NCWA_DEBUG` | Set to `1` to print startup and bridge details on stderr |
| `NO_COLOR` | Set to disable coloured terminal output |

## Where to go next

- [Commands](./ncwa-commands.md): every command together with its parameters.
