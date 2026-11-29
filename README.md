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

Run the server:

```sh
dotnet run --project src/MeowSpades
```

## License

The license is EUPL v1.2. See `LICENSE` for the full text.
