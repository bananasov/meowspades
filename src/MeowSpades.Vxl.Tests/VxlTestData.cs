namespace MeowSpades.Vxl.Tests;

/// <summary>Locates the VXL fixtures copied to the test output directory.</summary>
internal static class VxlTestData
{
    public const string Hallway = "Hallway.vxl";
    public const string Remus = "Remus.vxl";

    public static string GetPath(string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "TestData", fileName);

    public static byte[] Read(string fileName) =>
        File.ReadAllBytes(GetPath(fileName));
}
