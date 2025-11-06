using Kitana.Api.KitanaCore.Models;
using Kitana.Service.Model.ResponseHandlers;
using Kitana.Service.Services;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using Microsoft.Extensions.Logging;
using Kitana.Service.Model;
using Kitana.Core.Logger;
using Kitana.Api.Middleware;

namespace Kitana.Api.Controllers
{
    /// <summary>
    /// This is a controller that handles all requests related to events 
    /// </summary>
    [Route("application")]
    [ApiController]
    public class EventsController : BaseController
    {
        private readonly EventsService _eventsService;
        /// <summary>
        /// This is the Events controller that takes events services, response handler, app settings service and logger as parameter for dependency injection
        /// </summary>
        public EventsController(EventsService eventsService, CloudWatchLogger CWLogger, Serilog.Core.Logger logger) : base(CWLogger, logger)
        {
            _eventsService = eventsService;
        }


        /// <summary>
        /// This API Endpoint is used to insert event based on AppCode, ActionTitle and TargetType.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier for the application associated with the event.
        /// </param>
        /// <param name="eventModel">
        ///  - actionTitle : The name that your app uses to refer to this event.
        ///  - targetType : One or more objects in your app affected by this event.
        ///  - eventCode : A unique identifier for the event.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpPost("{appCode}/events")]
        [Permissions("auditlog-event::create")]
        public async Task<IActionResult> InsertEvent(string appCode, [FromBody] EventsRQ eventModel)
        {
            try
            {
                var response = await _eventsService.InsertEventAsync(appCode, eventModel);

                    return Ok(ResponseHandler.HandleSuccess<List<EventsRS>>("Event added successfully", response));

            }
            catch (InvalidOperationException ex)
            {
                LogError($"An error occurred during event insertion: {ex.Message}", ex);
                return Ok(ResponseHandler.HandleError<OrgConfig>("UnableToLog", ex.Message));
            }
            catch(ArgumentException ex){
                return Ok(ResponseHandler.HandleError<Event>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                LogError($"An error occurred during event insertion: {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<Event>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }

        /// <summary>
        /// This API Endpoint is used to delete event based on AppCode and ActionTitle.
        /// </summary>
        /// <param name="eventCode">
        /// eventCode : A unique identifier for the event.      
        /// </param>
        /// <param name="appCode">
        ///  appCode : A unique identifier for the application associated with the event.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpDelete("{appCode}/event/{eventCode}")]
        [Permissions("auditlog-event::delete")]
        public async Task<IActionResult> DeleteEvent(string eventCode, string appCode)
        {
            if (eventCode == null)
            {
                return BadRequest("Invalid eventCode provided.");
            }
            try
            {
                await _eventsService.DeleteEventAsync(appCode, eventCode);
                return Ok(ResponseHandler.HandleSuccess<Event>("Event deleted successfully"));
                
            }
            catch (ArgumentException ex)
            {
                LogError("An error occurred during event deletion", ex);
                return Ok(ResponseHandler.HandleError<Event>(ex.Message,ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return Ok(ResponseHandler.HandleError<OrgConfig>("UnableToLog", ex.Message));
            }
            catch (Exception ex)
            {
                LogError("An error occurred during event deletion", ex);
                return Ok(ResponseHandler.HandleError<Event>(HttpStatusCode.NotFound.ToString(), ex.Message));
            }
        }


        /// <summary>
        /// This API Endpoint is used to fetch event based on AppCode and ActionTitle.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier for the application associated with the event.
        /// </param>
        /// <param name="actionTitle">
        ///  actionTitle : The name that your app uses to refer to this event.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpGet("{appCode}/events")]
        [Permissions("auditlog-event::view")]
        public async Task<IActionResult> GetEventsByCriteria(string appCode, [FromQuery] string actionTitle)
        {
            try
            {
                var events = await _eventsService.GetEventsByCriteriaAsync(appCode, actionTitle);

                if (events == null || events.Count == 0)
                {
                    return Ok(ResponseHandler.HandleError<EventsRS>(HttpStatusCode.NotFound.ToString(), "No events found for the specified criteria"));
                }
                return Ok(ResponseHandler.HandleSuccess("Successfully fetched events", events));
            }
            catch (ArgumentException ex)
            {
                return Ok(ResponseHandler.HandleError<Application>(ex.Message, ex.Message));
            }
            catch (Exception ex)
            {
                LogError($"An application exception occurred : {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<Event>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }


        /// <summary>
        /// This API Endpoint is used to Update event based on AppCode and ActionTitle.
        /// </summary>
        /// <param name="eventCode">
        /// eventCode : A unique identifier for the event. 
        /// </param>
        /// <param name="appCode">
        ///  appCode : A unique identifier for the application associated with the event.
        /// </param>
        /// <param name="eventModel">
        /// ActionTitle : The name that your app uses to refer to this event.
        /// TargetType : One or more objects in your app affected by this event.
        /// </param>
        /// <param name="isActive">
        ///  isActive :(Optional) States the status of the event and works as a toggle.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpPut("{appCode}/events/{eventCode}")]
        [Permissions("auditlog-event::edit")]
        public async Task<IActionResult> UpdateEvent(string appCode, string eventCode, [FromQuery] EventsUpdateRQ eventModel, bool isActive = true)
        {
            try
            {

                var events = await _eventsService.UpdateEventAsync(appCode, eventCode, eventModel, isActive);

                if (events == null || events.Count == 0)
                {
                    return BadRequest(ResponseHandler.HandleError<EventsRS>(HttpStatusCode.BadRequest.ToString(), "No update data found"));
                }
                return Ok(ResponseHandler.HandleSuccess("Successfully updated events", events));
            }
            catch (InvalidOperationException ex)
            {
                LogError("EventCode not found for logging in Kitana", ex);
                return BadRequest(ResponseHandler.HandleError<EventsRS>("UnableToLog", ex.Message));
            }
            catch (ArgumentException ex)
            {
                LogError("AppCode not found", ex);
                return Ok(ResponseHandler.HandleError<Event>(ex.Message, ex.Message));
            }
            catch (Exception ex)
            {
                LogError("An error occurred during event updation of event", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<Event>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }
    }
}
