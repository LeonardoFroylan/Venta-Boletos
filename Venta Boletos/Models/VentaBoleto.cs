using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Venta_Boletos.Models
{
    public class VentaBoleto
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        public string JuegoId { get; set; }
        public int Cantidad { get; set; }
        public decimal TotalPagado { get; set; }
        public string ClienteTelefono { get; set; }
        public DateTime FechaVenta { get; set; }
    }
}
