using System;
using System.Collections.Generic;
using System.Text;

namespace Common.Models
{
    public class ConsultationBooking
    {
        public long Id { get; set; }
        public long ConsultationId { get; set; }
        public long StudentId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
