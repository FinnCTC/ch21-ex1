using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Data;

namespace ProductMaintenance.Models.DataLayer;

public class MMABooksDataAccess
{
    // the code to get the connection string
    private string ConnectionString =>
        ConfigurationManager.ConnectionStrings["MMABooks"].ConnectionString;

    public Product? FindProduct(string productCode)
    {
        try
        {
            Product product = null!; // default return value

            // the code to get the product
            string selectStatement =
                "SELECT p.ProductCode, p.Description, p.UnitPrice, p.OnHandQuantity, p.RowVersion " +
                "FROM Products AS p " +
                "WHERE p.ProductCode = @ProductCode";

            using SqlConnection connection = new(ConnectionString);
            using SqlCommand command = new(selectStatement, connection);
            command.Parameters.AddWithValue("@ProductCode", productCode);
            connection.Open();

            using SqlDataReader reader = command.ExecuteReader(
                CommandBehavior.SingleRow & CommandBehavior.CloseConnection);

            if (reader.Read())
            {
                product = new Product
                {
                    ProductCode = reader["ProductCode"].ToString()!,
                    Description = reader["Description"].ToString()!,
                    UnitPrice = (decimal)reader["UnitPrice"],
                    OnHandQuantity = (int)reader["OnHandQuantity"],
                    Rowversion = (byte[])reader["RowVersion"]
                };
            }
               return product;
        }
        catch (SqlException ex)
        {
            throw CreateDataAccessException(ex);
        }
    }

    public void AddProduct(Product product)
    {
        try
        {
            // the code to add the product
            string insertStatement =
                "INSERT Products (ProductCode, Description, UnitPrice, OnHandQuantity) " +
                "VALUES (@ProductCode, @Description, @UnitPrice, @OnHandQuantity)";

            using SqlConnection connection = new(ConnectionString);
            using SqlCommand command = new(insertStatement, connection);
            command.Parameters.AddWithValue("@ProductCode", product.ProductCode);
            command.Parameters.AddWithValue("@Description", product.Description);
            command.Parameters.AddWithValue("@UnitPrice", product.UnitPrice);
            command.Parameters.AddWithValue("@OnHandQuantity", product.OnHandQuantity);
            connection.Open();
            int count = command.ExecuteNonQuery();

            if (count > 0)
            {
                command.CommandText =
                    "SELECT INDENT_CURRENT('Products') FROM Products";
                Reload(product);
            }
        }
        catch (SqlException ex)
        {
            throw CreateDataAccessException(ex);
        }
    }

    private string Reload(Product product)
    {
        Product current = FindProduct(product.ProductCode);
        if (current == null)
        {
            return "Deleted";
        }
        else {
            product.ProductCode = current.ProductCode;
            product.Description = current.Description;
            product.UnitPrice = current.UnitPrice;
            product.OnHandQuantity = current.OnHandQuantity;
            product.Rowversion = current.Rowversion;
        };
        return "Updated";
    }

    public void UpdateProduct(Product product)
    {
        try
        {
            // the code to update the product
            string updateStatement =
                "UPDATE Products SET " +
                    "Description = @Description, UnitPrice = @UnitPrice, OnHandQuantity = @OnHandQuantity " +
                "WHERE ProductCode = @ProductCode " +
                "AND Rowversion = @Rowversion";

            using SqlConnection connection = new(ConnectionString);
            using SqlCommand command = new(updateStatement, connection);
            command.Parameters.AddWithValue("@Description", product.Description);
            command.Parameters.AddWithValue("@UnitPrice", product.UnitPrice);
            command.Parameters.AddWithValue("@OnHandQuantity", product.OnHandQuantity);
            command.Parameters.AddWithValue("@ProductCode", product.ProductCode);
            command.Parameters.AddWithValue("@Rowversion", product.Rowversion);
            connection.Open();
            int count = command.ExecuteNonQuery();

            string status = Reload(product);
            if (count == 0)
            {
                throw CreateConcurrencyException(status);
            }
        }
        catch (SqlException ex) 
        { 
            throw CreateDataAccessException(ex);
        }
    }

    public void RemoveProduct(Product product)
    {
        try
        {
            // the code to delete the product
            string deleteStatement =
                "DELETE FROM Products " +
                "WHERE ProductCode = @ProductCode " +
                "AND Rowversion = @Rowversion";

            using SqlConnection connection = new(ConnectionString);
            using SqlCommand command = new(deleteStatement, connection);
            command.Parameters.AddWithValue("@ProductCode", product.ProductCode);
            command.Parameters.AddWithValue("@Rowversion", product.Rowversion);
            connection.Open();
            int count = command.ExecuteNonQuery();

            if (count == 0)
            {
                string status = Reload(product);
                throw CreateConcurrencyException(status);
            }
        }
        catch (SqlException ex)
        {
            throw CreateDataAccessException(ex);
        }
    }

    private DataAccessException CreateConcurrencyException(string status)
    {
        string msg = "";
        if (status.ToLower() == "deleted")
            msg = "Another user has deleted that record.";
        else
            msg = "Another user has updated that record.\n" +
            "The current database values will be displayed.";

        return new DataAccessException(msg, "Concurrency Error");
    }

    private DataAccessException CreateDataAccessException(SqlException ex)
    {
        string msg = "";
        foreach (SqlError error in ex.Errors)
        {
            msg += $"ERROR CODE {error.Number}: {error.Message}\n";
        }

        return new DataAccessException(msg, "Database Error");
    }

    public void SimulateConcurrentUpdate(Product product)
    {
            // the code to simulate a concurrent update
            string updateStatement =
                "UPDATE Products SET OnHandQuantity = -1 " +
                "WHERE ProductCode = @ProductCode";

            using SqlConnection connection = new(ConnectionString);
            using SqlCommand command = new(updateStatement, connection);
            command.Parameters.AddWithValue("@ProductCode", product.ProductCode);
            connection.Open();
            command.ExecuteNonQuery();
     }
}
