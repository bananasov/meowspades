using System.CommandLine;
using MeowSpades.Cli.Commands;

var rootCommand = new RootCommand("MeowSpades server");
rootCommand.Subcommands.Add(ServeCommand.Create());

return rootCommand.Parse(args).Invoke();
