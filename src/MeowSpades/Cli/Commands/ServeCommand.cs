using System.CommandLine;
using MeowSpades.Game;

namespace MeowSpades.Cli.Commands;

/// <summary>Defines the command that runs the server.</summary>
internal static class ServeCommand
{
    /// <summary>Creates the serve command and its options.</summary>
    /// <returns>The configured command.</returns>
    internal static Command Create()
    {
        var configOption = new Option<string?>("--config", "-c")
        {
            Description = "Path to the server configuration file. Loading is not implemented yet.",
        };

        var portOption = new Option<int>("--port", "-p")
        {
            Description = "UDP port to listen on.",
            DefaultValueFactory = _ => 32887,
        };

        portOption.Validators.Add(result =>
        {
            int port = result.GetValueOrDefault<int>();
            if (port is < 1 or > ushort.MaxValue)
            {
                result.AddError("Port must be between 1 and 65535.");
            }
        });

        var mapOption = new Option<string?>("--map", "-m")
        {
            Description = "Path to the VXL map. An empty map is used when omitted.",
        };

        var command = new Command("serve", "Run the MeowSpades server");
        command.Options.Add(configOption);
        command.Options.Add(portOption);
        command.Options.Add(mapOption);

        command.SetAction(parseResult =>
        {
            var options = new ServeOptions(
                parseResult.GetValue(configOption),
                (ushort)parseResult.GetValue(portOption),
                parseResult.GetValue(mapOption));

            return ServerRunner.Run(options);
        });

        return command;
    }
}
