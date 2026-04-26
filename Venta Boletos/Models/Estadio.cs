using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Venta_Boletos.Models
{
    public class Estadio
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string? Nombre { get; set; }
        public double Latitud { get; set; }
        public double Longitud { get; set; }

        // Esto soluciona el problema visual del Picker
        public override string ToString()
        {
            return Nombre ?? "Sin Nombre";
        }
    }
}
