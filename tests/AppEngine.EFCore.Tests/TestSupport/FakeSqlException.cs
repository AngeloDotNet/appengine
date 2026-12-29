using System.Data.Common;

// Imita l'eccezione di SQL Server, che i test non possono creare senza un server: il riconoscimento guarda il nome del tipo e Number
namespace Microsoft.Data.SqlClient;

public sealed class SqlException(int number) : DbException("fake")
{
    public int Number { get; } = number;
}
