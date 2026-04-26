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
        [BsonId] // Le dice a Mongo: "Este es tu _id principal"
        [BsonRepresentation(BsonType.ObjectId)] // Convierte el código raro de Mongo a string de C#
        public string? Id { get; set; }

        public string? Nombre { get; set; }
        public double Latitud { get; set; }
        public double Longitud { get; set; }

        public override string ToString()
        {
            return Nombre ?? "Sin Nombre";
        }
    }
}
