# MeowSpades

MeowSpades is a server implementation for the Ace of Spades protocol version 0.75.

## Architecture

MeowSpades uses an Entity Component System (ECS) architecture. It is based on [Arch](https://github.com/genaray/Arch).

## Performance

MeowSpades is written with performance in mind. It easily supports 32 players.[^1]

[^1]: This is not verified yet.

## Build

MeowSpades requires the .NET 11 SDK.

Build the solution:

```sh
dotnet build meowspades.slnx
```

Run the server with a VXL map:

```sh
dotnet run --project src/MeowSpades -- serve --map path/to/map.vxl
```

The `serve` command accepts:

- `--config`, `-c` — configuration file path (loading is not implemented yet)
- `--port`, `-p` — UDP port to listen on (defaults to `32887`)
- `--map`, `-m` — VXL map path; an empty map is used when omitted

## License

The license is EUPL v1.2. See `LICENSE` for the full text.
