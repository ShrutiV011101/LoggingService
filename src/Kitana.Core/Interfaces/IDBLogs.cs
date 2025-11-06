using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Models;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Core.Interfaces
{
    public interface IDBLogs : IDBGenericRepository<Logs>
    {
        public Task<int> InsertLogs(string appCode, Logs logs);
        public void CreateLogsIndex();
        public List<Logs> FilterLogs(string appCode, string objectType, DateTime? startDate, DateTime? endDate, int pageNumber, int? pageSize);
        public Task<int> LogTTL(string appCode);
        public List<Logs> FilterLogsByCondition(string appCode, List<string> fields, List<string> values, List<string> conditions, int pageNumber, int? pageSize);
        public List<Logs> ViewLogs(string appCode, string logId);

    }
}
