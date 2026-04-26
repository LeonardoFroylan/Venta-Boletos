using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Venta_Boletos.Models
{
    public class Juego
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string? EquipoLocal { get; set; }
        public string? EquipoVisita { get; set; }
        public DateTime FechaHora { get; set; }
        public string? EstadioId { get; set; }
        public string? EstadioNombre { get; set; }

        // PROPIEDADES FALTANTES QUE CORRIGEN LOS ERRORES:

        // Corregirá: CS1061 - 'Juego' no contiene una definición para 'Precio'
        public double Precio { get; set; }

        // Corregirá: CS0117 - 'Juego' no contiene una definición para 'BoletosTotales'
        public int BoletosTotales { get; set; }

        // Corregirá: CS1061 - 'Juego' no contiene una definición para 'EsActivo'
        // Esto permite al controlador filtrar juegos vigentes o terminados
        public bool EsActivo { get; set; }

        public override string ToString()
        {
            return $"{EquipoLocal} vs {EquipoVisita}";
        }
    }
}
