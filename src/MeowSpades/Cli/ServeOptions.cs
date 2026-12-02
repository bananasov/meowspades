namespace MeowSpades.Cli;

/// <summary>Contains the options parsed by the serve command.</summary>
/// <param name="ConfigPath">The configuration file path, or <see langword="null"/> when omitted.</param>
/// <param name="Port">The UDP port to listen on, or <see langword="null"/> when omitted.</param>
/// <param name="MapPath">The VXL map path, or <see langword="null"/> when omitted.</param>
internal readonly record struct ServeOptions(string? ConfigPath, ushort? Port, string? MapPath);
