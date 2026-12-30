namespace AppEngine.Results;

/// <summary>
/// A file returned by an operation as bytes.
/// </summary>
/// <param name="Content">The content of the file.</param>
/// <param name="ContentType">The media type of the file.</param>
/// <param name="DownloadFileName">The name proposed for the download.</param>
public sealed record ByteArrayFileContent(byte[] Content, string ContentType, string? DownloadFileName = null);
