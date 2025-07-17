using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;

namespace WebLibrary.Pages.Borrow
{
    public class ReservationModel : PageModel
    {
        public List<ReservationItem> Reservations { get; set; } = new List<ReservationItem>();
        private readonly IConfiguration _configuration;

        public ReservationModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void OnGet()
        {
            string connStr = _configuration.GetConnectionString("OracleDb");
            using (var conn = new OracleConnection(connStr))
            {
                conn.Open();
                using (var cmd = new OracleCommand("SELECT reservation_id, user_id, book_id, reservation_date,status,expiry_date,queue_position FROM Reservation", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Reservations.Add(new ReservationItem
                        {
                            ReservationId = reader["reservation_id"].ToString(),
                            UserId = reader["user_id"].ToString(),
                            BookId = reader["book_id"].ToString(),
                            ReservationDate = reader["reservation_date"].ToString()
                        });
                    }
                }
            }
        }

        public class ReservationItem
        {
            public string ReservationId { get; set; }
            public string UserId { get; set; }
            public string BookId { get; set; }
            public string ReservationDate { get; set; }
        }
    }
}
