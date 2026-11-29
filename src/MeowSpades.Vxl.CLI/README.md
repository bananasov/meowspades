# MeowSpades.Vxl CLI

The MeowSpades.Vxl CLI reads VXL voxel maps. It shows map data. It also checks the reader and the writer.

## Requirements

- .NET 11 SDK.

## Build

Run this command:

```sh
dotnet build src/MeowSpades.Vxl.CLI/MeowSpades.Vxl.CLI.csproj
```

The build makes this file:

```text
src/MeowSpades.Vxl.CLI/bin/Debug/net11.0/meowspades-vxl
```

## Run

Use `dotnet run`:

```sh
dotnet run --project src/MeowSpades.Vxl.CLI -- <command> [options]
```

Or run the built file:

```sh
./src/MeowSpades.Vxl.CLI/bin/Debug/net11.0/meowspades-vxl <command> [options]
```

The examples below use `meowspades-vxl` as the command name.

## Commands

The CLI has four commands: `info`, `column`, `verify`, and `slice`.

### info

Show a summary of a map.

```sh
meowspades-vxl info <file>
```

Example:

```sh
meowspades-vxl info Hallway.vxl
```

The summary shows the file size, the dimensions, the solid voxel count, the column counts, the bounds, the color count, and the encoded size.

Options:

- `-t, --top <N>`: Set the number of colors to show. The default is 5.
- `--json`: Write JSON output.

### column

Show one column.

```sh
meowspades-vxl column <file> --x <x> --y <y>
```

Example:

```sh
meowspades-vxl column Hallway.vxl --x 256 --y 256
```

The output shows the solidity mask, the solid voxel count, the solid z-runs, and the color of each solid voxel.

Options:

- `--x <x>`: Set the column X coordinate. The range is 0 to 511. This option is required.
- `--y <y>`: Set the column Y coordinate. The range is 0 to 511. This option is required.
- `--json`: Write JSON output.

### verify

Check the reader and the writer.

The command reads the map. Then it writes the map. Then it reads the map again. It compares the two maps. It compares the solidity and the solid voxel colors.

```sh
meowspades-vxl verify <file>
```

Example:

```sh
meowspades-vxl verify Hallway.vxl
```

Options:

- `--json`: Write JSON output.

Exit codes:

- `0`: The maps are the same.
- `1`: The maps are different, or an error occurred.

### slice

Show a horizontal slice as text.

```sh
meowspades-vxl slice <file> --z <z>
```

Example:

```sh
meowspades-vxl slice Hallway.vxl --z 32 --scale 16
```

The `#` character shows a solid voxel. The `.` character shows air.

Options:

- `--z <z>`: Set the Z level. The range is 0 to 63. This option is required.
- `-s, --scale <N>`: Set the downsample factor. The default is 8. The range is 1 to 512.
- `--json`: Write JSON output.

## JSON output

Add `--json` to a command. The command writes JSON. You can put `--json` before or after the command.

Example:

```sh
meowspades-vxl info Hallway.vxl --json
```

## Exit codes

- `0`: The command succeeded.
- `1`: The command failed. The cause is a bad file, an I/O error, or a round-trip mismatch.

## Test data

The test files are in `src/MeowSpades.Vxl.Tests/TestData/`. See `CREDITS.txt` for the sources.
