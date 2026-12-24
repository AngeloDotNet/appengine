namespace AppEngine.Tools.OperationResults;

/// <summary>
/// Content of a result that is returned as a file from a stream.
/// </summary>
/// <param name="Content">The stream with the file content.</param>
/// <param name="ContentType">The media type of the file.</param>
/// <param name="DownloadFileName">Optional name suggested for the downloaded file.</param>
public record class StreamFileContent(Stream Content, string ContentType, string? DownloadFileName = null);

/// <summary>
/// Content of a result that is returned as a file from a byte array.
/// </summary>
/// <param name="Content">The bytes of the file.</param>
/// <param name="ContentType">The media type of the file.</param>
/// <param name="DownloadFileName">Optional name suggested for the downloaded file.</param>
public record class ByteArrayFileContent(byte[] Content, string ContentType, string? DownloadFileName = null);