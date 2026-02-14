using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace ERPSalesInvoice
{
    public class DBHelper
    {
        // Get Connection String from App.config
        private static string connectionString =
            ConfigurationManager.ConnectionStrings["ERPConnection"].ConnectionString;

        // Open Connection
        public static SqlConnection GetConnection()
        {
            SqlConnection conn = new SqlConnection(connectionString);
            try
            {
                conn.Open();
                return conn;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database connection error: " + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        // Execute SELECT query and return DataTable
        public static DataTable ExecuteQuery(string query)
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = GetConnection())
            {
                if (conn != null)
                {
                    try
                    {
                        SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                        adapter.Fill(dt);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error executing query: " + ex.Message,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            return dt;
        }

        // Execute INSERT/UPDATE/DELETE query
        public static bool ExecuteNonQuery(string query)
        {
            using (SqlConnection conn = GetConnection())
            {
                if (conn != null)
                {
                    try
                    {
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.ExecuteNonQuery();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error executing command: " + ex.Message,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }
                }
            }
            return false;
        }

        // Execute query and return a single value
        public static object ExecuteScalar(string query)
        {
            using (SqlConnection conn = GetConnection())
            {
                if (conn != null)
                {
                    try
                    {
                        SqlCommand cmd = new SqlCommand(query, conn);
                        return cmd.ExecuteScalar();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error executing query: " + ex.Message,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return null;
                    }
                }
            }
            return null;
        }
    }
}