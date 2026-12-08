
using System;
using System.Collections.Generic;

namespace SIGEVA_Web.Models
{
    public class ConflictoCitaModel
    {
        public string Mensaje { get; set; } = string.Empty;

        public List<DateTime> Alternativas { get; set; } = new();
    }
}
