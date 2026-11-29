using Microsoft.Data.SqlClient;
namespace fyp_Humrah.Infrastructure;

// Roman Urdu: startup sirf approved database ko parhta hai; DDL ya seed nahin chalata.
public static class MainDatabaseSchemaGuard
{
    public static async Task VerifyAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        if (!string.Equals(connection.Database, "fyp_Humrah", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Approved main catalog required.");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandTimeout = 120;
        // Columns, defaults, complete indexes, FKs aur CHECK definitions ka approved fingerprint.
        command.CommandText = """
SET NOCOUNT ON;
DECLARE @schema nvarchar(max)=
(SELECT t.name [table],c.name [column],ty.name [type],c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity,c.is_computed,c.column_id,dc.definition [default] FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id WHERE t.is_ms_shipped=0 AND NOT (SCHEMA_NAME(t.schema_id) = N'dbo' AND t.name = N'sysdiagrams')ORDER BY t.name,c.column_id FOR JSON PATH,INCLUDE_NULL_VALUES)+
(SELECT t.name [table],i.name,i.type,i.is_unique,i.is_primary_key,i.is_disabled,i.is_hypothetical,i.filter_definition,k.key_ordinal,k.is_included_column,k.is_descending_key,c.name [column] FROM sys.tables t JOIN sys.indexes i ON i.object_id=t.object_id JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id WHERE t.is_ms_shipped=0 ORDER BY t.name,i.name,k.key_ordinal,k.index_column_id FOR JSON PATH,INCLUDE_NULL_VALUES)+
(SELECT OBJECT_NAME(f.parent_object_id) [table],f.name,OBJECT_NAME(f.referenced_object_id) [references],c.name [column],r.name [referenceColumn],k.constraint_column_id,f.is_disabled,f.is_not_trusted,f.delete_referential_action,f.update_referential_action FROM sys.foreign_keys f JOIN sys.foreign_key_columns k ON k.constraint_object_id=f.object_id JOIN sys.columns c ON c.object_id=k.parent_object_id AND c.column_id=k.parent_column_id JOIN sys.columns r ON r.object_id=k.referenced_object_id AND r.column_id=k.referenced_column_id ORDER BY [table],f.name,k.constraint_column_id FOR JSON PATH,INCLUDE_NULL_VALUES)+
(SELECT OBJECT_NAME(parent_object_id) [table],name,definition,is_disabled,is_not_trusted FROM sys.check_constraints ORDER BY [table],name FOR JSON PATH,INCLUDE_NULL_VALUES);
SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',@schema),2);

""";
        string? actual = (string?)await command.ExecuteScalarAsync();
        if (!string.Equals(actual, "7EC7C0F3C2237E980907CE4B97A184EF1562AE55C49DCBAEE207188FCA3BC733", StringComparison.Ordinal))
            throw new InvalidOperationException("Main schema differs from the rehearsed upgrade. Review metadata before activation.");
    }
}
