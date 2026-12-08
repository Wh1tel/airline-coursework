using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Data;

public static class DatabaseErrors
{
    public static bool IsConstraintViolation(this DbUpdateException error) => error.InnerException switch
    {
        SqliteException { SqliteErrorCode: 19 } => true,
        SqlException { Number: 2601 or 2627 or 547 } => true,
        _ => false
    };
}
