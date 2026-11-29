using System.CommandLine;
using MeowSpades.Vxl.CLI.Reports;
using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.CLI.Commands;

internal static class SliceCommand
{
    public static Command Create()
    {
        Argument<FileInfo> fileArgument = CliSupport.CreateFileArgument();
        Option<int> zOption = CliSupport.CreateCoordinateOption("--z", "-z", VoxelMap.SizeZ, "Z level to slice.");
        Option<int> scaleOption = CliSupport.CreateScaleOption();

        var command = new Command("slice", "Render an ASCII horizontal slice.");
        command.Arguments.Add(fileArgument);
        command.Options.Add(zOption);
        command.Options.Add(scaleOption);
        command.SetAction(parseResult =>
        {
            FileInfo file = parseResult.GetRequiredValue(fileArgument);
            int z = parseResult.GetRequiredValue(zOption);
            int scale = parseResult.GetValue(scaleOption);
            bool json = parseResult.GetValue(GlobalOptions.Json);

            return CommandRunner.Run(() =>
            {
                VxlFile vxl = VxlFile.Load(file);
                SliceReport report = SliceReport.Create(vxl.Map, z, scale);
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
