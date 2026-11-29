using System.Buffers;
using System.CommandLine;
using System.Numerics;
using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.CLI.Commands;

internal static class VerifyCommand
{
    public static Command Create()
    {
        Argument<FileInfo> fileArgument = CliSupport.CreateFileArgument();

        var command = new Command("verify", "Round-trip a VXL map through the reader and writer.");
        command.Arguments.Add(fileArgument);
        command.SetAction(parseResult =>
        {
            FileInfo file = parseResult.GetRequiredValue(fileArgument);
            bool json = parseResult.GetValue(GlobalOptions.Json);

            return CommandRunner.Run(() =>
            {
                byte[] original = File.ReadAllBytes(file.FullName);
                VoxelMap first = VxlReader.Read(original);
                byte[] encoded = WriteMap(first);
                VoxelMap second = VxlReader.Read(encoded);

                string? mismatch = FindMismatch(first, second);
                bool passed = mismatch is null;

                if (json)
                {
                    JsonOutput.Write(new VerifyReport(
                        file.FullName,
                        original.Length,
                        encoded.Length,
                        passed,
                        mismatch));
                }
                else
                {
                    Console.WriteLine($"File:        {file.FullName}");
                    Console.WriteLine($"Original:    {original.Length:N0} bytes");
                    Console.WriteLine($"Re-encoded:  {encoded.Length:N0} bytes");
                    Console.WriteLine($"Round-trip:  {(passed ? "OK" : "FAILED")}");
                    if (!passed)
                    {
                        Console.WriteLine($"Mismatch:    {mismatch}");
                    }
                }

                return passed ? 0 : 1;
            });
        });

        return command;
    }

    private static byte[] WriteMap(VoxelMap map)
    {
        byte[] buffer = ArrayPool<byte>.Shared.Rent(VxlWriter.GetMaxSize());
        try
        {
            int written = VxlWriter.Write(map, buffer);
            return buffer.AsSpan(0, written).ToArray();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static string? FindMismatch(VoxelMap expected, VoxelMap actual)
    {
        for (int y = 0; y < VoxelMap.SizeY; y++)
        {
            for (int x = 0; x < VoxelMap.SizeX; x++)
            {
                ulong expectedSolid = expected.GetSolidColumn(x, y);
                ulong actualSolid = actual.GetSolidColumn(x, y);
                if (expectedSolid != actualSolid)
                {
                    return $"solidity at ({x}, {y}): expected 0x{expectedSolid:X16}, actual 0x{actualSolid:X16}";
                }

                ulong remaining = expectedSolid;
                while (remaining != 0)
                {
                    int z = BitOperations.TrailingZeroCount(remaining);
                    remaining &= remaining - 1;

                    VoxelColor expectedColor = expected.GetColor(x, y, z);
                    VoxelColor actualColor = actual.GetColor(x, y, z);
                    if (expectedColor != actualColor)
                    {
                        return $"color at ({x}, {y}, {z}): expected {expectedColor}, actual {actualColor}";
                    }
                }
            }
        }

        return null;
    }
}

internal sealed record VerifyReport(
    string File,
    int OriginalSize,
    int ReencodedSize,
    bool Passed,
    string? Mismatch);
