using System.CommandLine;
using MeowSpades.Vxl.CLI;
using MeowSpades.Vxl.CLI.Commands;

var rootCommand = new RootCommand("Inspect and validate VXL voxel maps.");
rootCommand.Options.Add(GlobalOptions.Json);
rootCommand.Subcommands.Add(InfoCommand.Create());
rootCommand.Subcommands.Add(ColumnCommand.Create());
rootCommand.Subcommands.Add(VerifyCommand.Create());
rootCommand.Subcommands.Add(SliceCommand.Create());

return rootCommand.Parse(args).Invoke();
