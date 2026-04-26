using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Venta_Boletos.Models
{
    [BsonIgnoreExtraElements]
    public class VentaBoleto
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        public string JuegoId { get; set; }
        public int Cantidad { get; set; }
        public decimal TotalPagado { get; set; }
        public string? NombreCliente { get; set; }
        public string? TelefonoCliente { get; set; }
        public DateTime FechaVenta { get; set; }
    }
}
