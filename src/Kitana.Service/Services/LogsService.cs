using CsvHelper;
using CsvHelper.Configuration;
using Kitana.Core.Interfaces;
using Kitana.Core.Models;
using Kitana.Infrastructure;
using Kitana.Infrastructure.Repository;
using Kitana.Service.Model;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using MongoDB.Bson.IO;
using System.Security.AccessControl;
using System.Threading.Channels;
using System.Text.Json;
using System.Collections.Generic;
using MongoDB.Bson;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;
using Amazon.Auth.AccessControlPolicy;
using MongoDB.Driver;
using Kitana.Service.Model.ResponseHandlers;

namespace Kitana.Service.Services
{
    public class LogsService
    {
        private readonly IDBLogs _repository;

        public LogsService(IDBLogs repo)
        {
            _repository = repo;
        }

        public async Task<Logs> InsertLogs(string appCode, LogsRQ logs)
        {
            try
            {

                var Logs = new Logs
                {
                    ExecutedOn = logs.ExecutedOn,

                    EventCode = logs.EventCode,

                    ObjectName = logs.ObjectName,

                    ObjectCode = logs.ObjectCode,

                    ActionType = logs.ActionType,

                    Targets = logs.Targets,

                    ExecutedBy = logs.ExecutedBy,

                    Channel = logs.Channel,

                    ServerName = logs.ServerName,

                    ServerIpAddress = logs.ServerIpAddress,

                    LogData = JsonSerializer.Serialize(logs.LogData),

                    CreatedAt = DateTime.Now
                };

                if (await _repository.InsertLogs(appCode, Logs) == 0)
                {
                    return null;
                }
                return Logs;
            }
            catch
            {
                throw;
            }
        }

        public List<Logs> FilterLogsByCondition(string appCode, List<string> fields, List<string> values, List<string> conditions, int pageNumber, int? pageSize)
        {
            return _repository.FilterLogsByCondition(appCode, fields, values, conditions, pageNumber, pageSize);
        }

        public List<Logs> FilterLogs(string appCode, string objectType, DateTime? startDate, DateTime? endDate, int pageNumber, int? pageSize)
        {
            return _repository.FilterLogs(appCode, objectType, startDate, endDate, pageNumber, pageSize);
        }

        public string GetAllLogs(string appCode, string objectType, DateTime? startDate, DateTime? endDate, int pageNumber, int? pageSize)
        {
            try
            {
                var logs = FilterLogs(appCode, objectType, startDate, endDate, pageNumber, pageSize);
                if (logs.Count == 0)
                {
                    return null;
                }
                return WriteCSV(appCode, logs);
            }
            catch (Exception)
            {
                throw;
            }
        }

        public static string WriteCSV(string appCode, List<Logs> logsList)
        {
            try
            {
                string fileName = $"{appCode}.csv";
                var filePath = Path.Combine(Path.GetTempPath(), fileName);
                var configPersons = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HasHeaderRecord = true
                };

                using (StreamWriter streamWriter = new StreamWriter(filePath))
                using (CsvWriter csvWriter = new CsvWriter(streamWriter, configPersons))
                {
                    csvWriter.WriteRecords(logsList);
                }
                return filePath;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public LogsVersionRS ViewLogs(string appCode, string logId)
        {
            try
            {

                var logs = _repository.ViewLogs(appCode, logId);

                if (logs.Count == 0)
                {
                    throw new InvalidDataException("No logs Found");
                }

                LogsVersionRS versionedLog = new()
                {
                    EventCode = logs[0].EventCode,
                    ObjectName = logs[0].ObjectName,
                    ObjectCode = logs[0].ObjectCode,
                    ActionType = logs[0].ActionType,
                    CurrentVersion = BsonTypeMapper.MapToDotNetValue(logs[0].LogData)
                };
                if (logs[1] != null)
                {
                    versionedLog.PreviousVersion = BsonTypeMapper.MapToDotNetValue(logs[1].LogData);
                }
                else
                {
                    versionedLog.PreviousVersion = null;
                }
                return versionedLog;
            }
            catch (ArgumentException)
            {
                throw;
            }
            catch (Exception)
            {
                throw;
            }
        }
    }
}