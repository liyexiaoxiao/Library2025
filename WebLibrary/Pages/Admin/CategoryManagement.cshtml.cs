using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;

namespace WebLibrary.Pages.Admin
{
    public class CategoriesModel : PageModel
    {
        private readonly IConfiguration _cfg;

        public CategoriesModel(IConfiguration cfg) => _cfg = cfg;

        public List<Category> Categories { get; set; } = new();

        public void OnGet()
        {
            LoadCategories();
        }

        public IActionResult OnPostCreate(string categoryName)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO ADMINISTRATOR.CATEGORY (CATEGORY_NAME) VALUES (:name)";
            cmd.Parameters.Add("name", categoryName);
            cmd.ExecuteNonQuery();
            return RedirectToPage();
        }

        public IActionResult OnPostEdit(int id, string categoryName)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE ADMINISTRATOR.CATEGORY SET CATEGORY_NAME = :name WHERE CATEGORY_ID = :id";
            cmd.Parameters.Add("name", categoryName);
            cmd.Parameters.Add("id", id);
            cmd.ExecuteNonQuery();
            return RedirectToPage();
        }

        public IActionResult OnPostDelete(int id)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM ADMINISTRATOR.CATEGORY WHERE CATEGORY_ID = :id";
            cmd.Parameters.Add("id", id);
            cmd.ExecuteNonQuery();
            return RedirectToPage();
        }

        private void LoadCategories()
        {
            Categories.Clear();
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT CATEGORY_ID, CATEGORY_NAME FROM ADMINISTRATOR.CATEGORY ORDER BY CATEGORY_NAME";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
            {
                Categories.Add(new Category
                {
                    CategoryId = rdr.GetInt32(0),
                    CategoryName = rdr.GetString(1)
                });
            }
        }
    }

    public class Category
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
    }
}