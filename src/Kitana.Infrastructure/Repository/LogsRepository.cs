using Kitana.Core.Interfaces;
using Kitana.Core.Models;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using Newtonsoft.Json;
using Serilog;
using System.Globalization;
using System.Reflection.Emit;
using System.Linq;

namespace Kitana.Infrastructure.Repository
{
    public class LogsRepository : GenericRepository<Logs>, IDBLogs
    {
        private readonly IMongoCollection<Logs> _logs;
        private readonly KitanaDBContext _dbContext;
        private readonly IDBAppConfig _appRepo;

        public LogsRepository(IMongoDbConnection dbConnection, KitanaDBContext context, IDBAppConfig appRepo) : base(context)
        {
            _logs = dbConnection.GetCollection<Logs>("Logs");
            _dbContext = context;
            _appRepo = appRepo;
        }

        public async Task<int> InsertLogs(string appCode, Logs logs)
        {
            try
            {
                var config = await _appRepo.GetSettingsById(appCode);
                var isValidEventCode = _dbContext.Events.FirstOrDefault(x => x.EventCode.Equals(logs.EventCode) && x.AppConfigId == config.AppConfigId && x.IsActive == true);
                if (isValidEventCode == null)
                {
                    return 0;
                }
                var AppId = _dbContext.AppConfigs.FirstOrDefault(o => o.AppCode.Equals(appCode) && o.IsActive == true);
                var orgSettings = _dbContext.OrgConfigs.FirstOrDefault(o => o.OrgConfigId == AppId.OrgId);
                if (orgSettings == null)
                {
                    throw new InvalidOperationException($"Unable to find related Organization with OrgId: {AppId.OrgId}");
                }
                var orgConfigs = JsonConvert.DeserializeObject<OrganizationConfigSettings>(orgSettings.OrgConfigs);
                long logLimit = (long)orgConfigs.LogLimit;
                var filter = Builders<Logs>.Filter.Empty;
                var logsCollection = _logs.Database.GetCollection<Logs>(appCode);
                if (logLimit - 1 < logsCollection.CountDocuments(filter))
                {
                    throw new InvalidOperationException("Log Limit reached, please consider upgrading your plan");
                }
                else
                {
                    logsCollection.InsertOne(logs);
                    return 1;
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An error occurred in InsertLogs");
                throw;
            }
        }

        public void CreateLogsIndex()
        {
            var keys = Builders<Logs>.IndexKeys
                .Ascending(x => x.EventCode)
                .Ascending(x => x.ObjectName)
                .Ascending(x => x.ObjectCode)
                .Ascending(x => x.ActionType)
                .Ascending(x => x.ExecutedOn)
                .Ascending(x => x.ExecutedBy)
                .Ascending(x => x.Channel)
                .Ascending(x => x.ServerName)
                .Ascending(x => x.ServerIpAddress)
                .Ascending(x => x.CreatedAt);

            var indexModel = new CreateIndexModel<Logs>(keys);

            _logs.Indexes.CreateOne(indexModel);
        }

        public List<Logs> FilterLogs(string appCode, string objectType, DateTime? startDate, DateTime? endDate, int pageNumber, int? pageSize)
        {
            try
            {
                var actualPageSize = pageSize ?? GetPaginationConfiguration(appCode);
                var response = new List<Logs>();
                var logs = _logs.Database.GetCollection<Logs>(appCode);

                if (startDate == null && endDate == null && objectType != null)
                {
                    response = logs.Find(o => o.ObjectName == objectType).Skip((pageNumber - 1) * actualPageSize).Limit(actualPageSize).ToList();
                }
                else if (objectType == null && startDate != null && endDate != null)
                {
                    if (endDate >= startDate)
                    {
                        var filter = Builders<Logs>.Filter.Gte(o => o.CreatedAt, startDate) & Builders<Logs>.Filter.Lte(o => o.CreatedAt, endDate);
                        response = logs.Find(filter).Skip((pageNumber - 1) * actualPageSize).Limit(actualPageSize).ToList();
                    }
                    else
                    {
                        throw new ArgumentException("Invalid end date");
                    }
                }
                else if (objectType == null && startDate == null && endDate == null)
                {
                    var filter = Builders<Logs>.Filter.Empty;
                    response = logs.Find(filter).Skip((pageNumber - 1) * actualPageSize).Limit(actualPageSize).ToList();
                }
                else
                {
                    var filter = Builders<Logs>.Filter.Eq(o => o.ObjectName, objectType) & Builders<Logs>.Filter.Gte(o => o.CreatedAt, startDate)
                        & Builders<Logs>.Filter.Lte(o => o.CreatedAt, endDate);

                    response = logs.Find(filter).Skip((pageNumber - 1) * actualPageSize).Limit(actualPageSize).ToList();
                }
                if (response.Count == 0)
                {
                    return response;
                }
                return response;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An error occurred in FilterLogs");
                throw new ArgumentException("Invalid filter parameters", ex);
            }
        }

        public List<Logs> FilterLogsByCondition(string appCode, List<string> fields, List<string> values, List<string> conditions, int pageNumber, int? pageSize)
        {
            try
            {
                var actualPageSize = pageSize ?? GetPaginationConfiguration(appCode);
                var response = new List<Logs>();
                var logs = _logs.Database.GetCollection<Logs>(appCode);
                var filterDefinition = Builders<Logs>.Filter.Empty;
                var filterDefinitions = new List<FilterDefinition<Logs>>();

                if (fields.Count > 0)
                {
                    for (int i = 0; i < fields.Count; i++)
                    {
                        string field;
                        if ((fields[i]).StartsWith("target"))
                        {
                            field = fields[i];
                        }
                        else
                        {
                            field = fields[i].ToLower();
                        }
                        var value = values[i];
                        var condition = conditions[i];

                        if (field == "executedon" || field == "createdat")
                        {
                            var valueDate = DateTime.Parse(value);
                            var nextDay = valueDate.Date.AddDays(1);

                            var filter = Builders<Logs>.Filter.Empty;

                            if (condition.Equals("eq"))
                            {
                                filter = field == "executedon"
                                    ? Builders<Logs>.Filter.Gte(x => x.ExecutedOn, valueDate) & Builders<Logs>.Filter.Lt(x => x.ExecutedOn, nextDay)
                                    : Builders<Logs>.Filter.Gte(x => x.CreatedAt, valueDate) & Builders<Logs>.Filter.Lt(x => x.CreatedAt, nextDay);
                            }
                            else if (condition.Equals("lt"))
                            {
                                filter = field == "executedon"
                                    ? Builders<Logs>.Filter.Lt(x => x.ExecutedOn, valueDate)
                                    : Builders<Logs>.Filter.Lt(x => x.CreatedAt, valueDate);
                            }
                            else if (condition.Equals("gt"))
                            {
                                filter = field == "executedon"
                                    ? Builders<Logs>.Filter.Gt(x => x.ExecutedOn, nextDay)
                                    : Builders<Logs>.Filter.Gt(x => x.CreatedAt, nextDay);
                            }
                            else if (condition.Equals("lte"))
                            {
                                filter = field == "executedon"
                                    ? Builders<Logs>.Filter.Lte(x => x.ExecutedOn, nextDay)
                                    : Builders<Logs>.Filter.Lte(x => x.CreatedAt, nextDay);
                            }
                            else if (condition.Equals("gte"))
                            {
                                filter = field == "executedon"
                                    ? Builders<Logs>.Filter.Gte(x => x.ExecutedOn, valueDate)
                                    : Builders<Logs>.Filter.Gte(x => x.CreatedAt, valueDate);
                            }
                            else
                            {
                                throw new ArgumentException($"Condition '{condition}' is not valid for the field '{field}'");
                            }

                            filterDefinitions.Add(filter);
                        }
                        else
                        {
                            switch (field)
                            {
                                case "eventcode":
                                    filterDefinition = FilterLogsHelper(filterDefinition, "EventCode", value, condition);
                                    break;
                                case "objectname":
                                    filterDefinition = FilterLogsHelper(filterDefinition, "ObjectName", value, condition);
                                    break;
                                case "objectcode":
                                    filterDefinition = FilterLogsHelper(filterDefinition, "ObjectCode", value, condition);
                                    break;
                                case "actiontype":
                                    filterDefinition = FilterLogsHelper(filterDefinition, "ActionType", value, condition);
                                    break;
                                case "executedby":
                                    filterDefinition = FilterLogsHelper(filterDefinition, "ExecutedBy", value, condition);
                                    break;
                                case "channel":
                                    filterDefinition = FilterLogsHelper(filterDefinition, "Channel", value, condition);
                                    break;
                                case "servername":
                                    filterDefinition = FilterLogsHelper(filterDefinition, "ServerName", value, condition);
                                    break;
                                case "serveripaddress":
                                    filterDefinition = FilterLogsHelper(filterDefinition, "ServerIpAddress", value, condition);
                                    break;

                                case var nestedField when nestedField.Contains("."):
                                    var nestedProperties = nestedField.Split('.');
                                    var target = nestedProperties[0];

                                    var nestedProperty = nestedProperties[1];
                                    filterDefinition = FilterLogsHelper(filterDefinition, $"{target}.{nestedProperty}", value, condition);
                                    break;

                                default:
                                    throw new ArgumentException($"Invalid field: {field}");
                            }
                            filterDefinitions.Add(filterDefinition);
                        }
                    }

                    var andFilter = Builders<Logs>.Filter.And(filterDefinitions);

                    response = logs.Find(andFilter).Skip((pageNumber - 1) * actualPageSize).Limit(actualPageSize).ToList();
                }

                else
                {
                    response = logs.Find(_ => true)
                           .Skip((pageNumber - 1) * actualPageSize)
                           .Limit(actualPageSize)
                           .ToList();
                }
                if (response.Count == 0)
                {
                    throw new ArgumentException("No Log Data found");
                }

                return response;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An error occurred in FilterLogs");
                throw;
            }
        }

        private static FilterDefinition<Logs> FilterLogsHelper(FilterDefinition<Logs> filterDefinition, string propertyName, string value, string condition)
        {
            if (propertyName.Contains("."))
            {
                var nestedProperties = propertyName.Split('.');
                var nestedField = nestedProperties[0];
                var nestedProperty = nestedProperties[1];

                var nestedFilter = Builders<Logs>.Filter.Empty;

                if (condition.ToLower() == "like")
                {
                    nestedFilter = Builders<Logs>.Filter.Regex($"{nestedField}.{nestedProperty}", new BsonRegularExpression(value, "i"));
                }
                else if (condition.ToLower() == "eq")
                {
                    nestedFilter = Builders<Logs>.Filter.Regex($"{nestedField}.{nestedProperty}", new BsonRegularExpression($"^{value}$", "i"));
                }
                else
                {
                    throw new ArgumentException($"Condition {condition} is not valid for the field {propertyName}");
                }

                filterDefinition &= nestedFilter;
            }
            else
            {
                if (condition.ToLower() == "like")
                {
                    filterDefinition &= Builders<Logs>.Filter.Regex(propertyName, new BsonRegularExpression(value, "i"));
                }
                else if (condition.ToLower() == "eq")
                {
                    filterDefinition &= Builders<Logs>.Filter.Regex(propertyName, new BsonRegularExpression($"^{value}$", "i"));
                }
                else
                {
                    throw new ArgumentException($"Condition {condition} is not valid for the field {propertyName}");
                }
            }

            return filterDefinition;
        }

        public int GetPaginationConfiguration(string appCode)
        {
            try
            {
                var config = _dbContext.AppConfigs.Where(a => a.AppCode.Equals(appCode)).FirstOrDefault();
                if (config == null)
                {
                    throw new ArgumentException("App code doesn't exists!");
                }
                var configurations = JsonConvert.DeserializeObject<ApplicationConfigSettings>(config.AppConfigs);
                return configurations.PaginationConfiguration;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public List<Logs> ViewLogs(string appCode, string logId)
        {
            try
            {
                var logs = _logs.Database.GetCollection<Logs>(appCode);
                var fetchLog = logs.Find(log => log.Id == logId).FirstOrDefault();
                List<Logs> response = new List<Logs>(1);
                List<Logs> filter;
                filter = logs.Find(x => x.ObjectName == fetchLog.ObjectName && x.ActionType == fetchLog.ActionType && x.EventCode == fetchLog.EventCode)
                    .SortByDescending(o => o.CreatedAt).Limit(2).ToList();

                response.Add(filter[0]);
                if (filter.Count > 1)
                {
                    response.Add(filter[1]);
                }
                else
                {
                    response.Add(null);
                }

                return response;
            }
            catch
            {
                throw;
            }
        }

        public int GetRetentionPeriod(string appCode)
        {
            try
            {
                var config = _dbContext.AppConfigs.Where(a => a.AppCode.Equals(appCode)).FirstOrDefault();
                if (config == null)
                {
                    throw new ArgumentException("AppCode doesn't exist!");
                }
                var configurations = JsonConvert.DeserializeObject<ApplicationConfigSettings>(config.AppConfigs);
                return configurations.RetentionPeriod;
            }
            catch
            {
                throw;
            }
        }

        public bool DeleteLogs(string appCode, List<string> logId)
        {
            try
            {
                var logs = _logs.Database.GetCollection<Logs>(appCode);
                foreach (var item in logId)
                {
                    var filter = Builders<Logs>.Filter.Eq(a => a.Id, item);
                    logs.DeleteOne(filter);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public List<string> GetLogIdForExpiredLogs(string appCode)
        {
            var logs = _logs.Database.GetCollection<Logs>(appCode);
            var retentionPeriod = GetRetentionPeriod(appCode);
            var filterDate = DateTime.Now.AddDays(-retentionPeriod);
            var filter = Builders<Logs>.Filter.Lt(log => log.CreatedAt, filterDate);
            var listLogs = logs.Find(filter).ToList();

            List<string> logId = new List<string>();
            foreach (var item in listLogs)
            {
                logId.Add(item.Id);
            }
            return logId;
        }

        public async Task<int> LogTTL(string appCode)
        {
            try
            {
                var config = await _appRepo.GetSettingsById(appCode);
                var applicationConfig = JsonConvert.DeserializeObject<ApplicationConfigSettings>(config.AppConfigs);
                var logsCollection = _logs.Database.GetCollection<Logs>(appCode);
                logsCollection.Indexes.DropAll();
                logsCollection.Indexes.CreateOne(Builders<Logs>.IndexKeys.Ascending(x => x.CreatedAt), new CreateIndexOptions { ExpireAfter = new TimeSpan(applicationConfig.RetentionPeriod, 0, 0, 0) });
                return 1;
            }
            catch
            {
                throw;
            }
        }
    }
}