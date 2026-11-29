using System.CommandLine;
using MeowSpades.Vxl.CLI.Reports;
using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.CLI.Commands;

internal static class ColumnCommand
{
    public static Command Create()
    {
        Argument<FileInfo> fileArgument = CliSupport.CreateFileArgument();
        Option<int> xOption = CliSupport.CreateCoordinateOption("--x", "-x", VoxelMap.SizeX, "Column X coordinate.");
        Option<int> yOption = CliSupport.CreateCoordinateOption("--y", "-y", VoxelMap.SizeY, "Column Y coordinate.");

        var command = new Command("column", "Show the solidity and colors of a single column.");
        command.Arguments.Add(fileArgument);
        command.Options.Add(xOption);
        command.Options.Add(yOption);

        command.SetAction(parseResult =>
        {
            var file = parseResult.GetRequiredValue(fileArgument);
            var x = parseResult.GetRequiredValue(xOption);
            var y = parseResult.GetRequiredValue(yOption);
            bool json = parseResult.GetValue(GlobalOptions.Json);

            return CommandRunner.Run(() =>
            {
                VxlFile vxl = VxlFile.Load(file);
                ColumnReport report = ColumnReport.Create(vxl.Map, x, y);

                if (json)
                {
                    JsonOutput.Write(report);
                }
                else
                {
                    report.WriteText(Console.Out);
                }

                return 0;
            });
        });

        return command;
    }
}
