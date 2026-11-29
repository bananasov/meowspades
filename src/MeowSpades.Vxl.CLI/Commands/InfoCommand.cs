using System.CommandLine;
using MeowSpades.Vxl.CLI.Reports;

namespace MeowSpades.Vxl.CLI.Commands;

internal static class InfoCommand
{
    public static Command Create()
    {
        Argument<FileInfo> fileArgument = CliSupport.CreateFileArgument();
        Option<int> topOption = CliSupport.CreateTopOption();

        var command = new Command("info", "Show a summary of a VXL map.");
        command.Arguments.Add(fileArgument);
        command.Options.Add(topOption);

        command.SetAction(parseResult =>
        {
            var file = parseResult.GetRequiredValue(fileArgument);
            var top = parseResult.GetValue(topOption);
            bool json = parseResult.GetValue(GlobalOptions.Json);

            return CommandRunner.Run(() =>
            {
                VxlFile vxl = VxlFile.Load(file);
                MapSummary summary = MapSummary.Create(vxl, top);
                if (json)
                {
                    JsonOutput.Write(summary);
                }
                else
                {
                    summary.WriteText(Console.Out);
                }

                return 0;
            });
        });

        return command;
    }
}
