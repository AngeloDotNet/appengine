namespace AppEngine.Permissions.Interfaces;

/// <summary>
/// Tells the permission databases apart, so that what is cached for one never answers for another. The default uses
/// the server and database of the connection; register another implementation when two databases share both
/// (for example one schema for each tenant).
/// </summary>
public interface IPermissionDatabaseKey
{
    /// <summary>
    /// Gets the key of the database the context is connected to.
    /// </summary>
    /// <param name="context">The context that reads or writes the permissions.</param>
    /// <returns>A value that is different for every permission database, and stable for the same one.</returns>
    string GetKey(DbContext context);
}
