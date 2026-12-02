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

Run the server with a KDL configuration file:

```sh
dotnet run --project src/MeowSpades -- serve --config meowspades.kdl
```

Example configuration:

```kdl
server {
    port 32887
    max-clients 32

    map {
        path "path/to/map.vxl"

        blue-spawn {
            start 128 128 32
            end 128 384 32
        }

        green-spawn {
            start 384 128 32
            end 384 384 32
        }
    }
}
```

Relative map paths are resolved from the configuration file's directory. Spawns are line segments; players and tents are placed at random points between `start` and `end`, snapped to the top of solid ground. Tent positions are used for the CTF bases. The `serve` command accepts:

- `--config`, `-c` — KDL configuration file path
- `--port`, `-p` — UDP port, overriding the configured value
- `--map`, `-m` — VXL map path, overriding the configured value

`max-clients` is configured only through the KDL file. If no configuration is supplied, the defaults are port `32887`, `32` max clients, and an empty map.

## License

The license is EUPL v1.2. See `LICENSE` for the full text.
