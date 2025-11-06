using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Kitana.Api.KitanaCore.Models;

namespace Kitana.Core.Models
{
    public class ApplicationConfigSettings
    {
        public int RetentionPeriod { get; set; }

        public int PaginationConfiguration { get; set; }

    }
}