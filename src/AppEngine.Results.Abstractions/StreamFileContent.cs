namespace AppEngine.Results;

/// <summary>
/// A file returned by an operation as stream.
/// </summary>
/// <param name="Content">The content of the file.</param>
/// <param name="ContentType">The media type of the file.</param>
/// <param name="DownloadFileName">The name proposed for the download.</param>
public sealed record StreamFileContent(Stream Content, string ContentType, string? DownloadFileName = null);
