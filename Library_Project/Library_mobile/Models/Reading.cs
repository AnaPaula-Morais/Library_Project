using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Library_mobile.Models
{
    public class Reading
    {
        public int LoanId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public DateTime LoanDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public bool Returned { get; set; }

        public string StatusText => Returned ? "Returned" : "Being read / Active";
    }

    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginResponse
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;

        [JsonPropertyName("readerId")]
        public int? ReaderId { get; set; }
    }
}
