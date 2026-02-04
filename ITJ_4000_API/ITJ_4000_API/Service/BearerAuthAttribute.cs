using Google.Protobuf.WellKnownTypes;
using ITJ_4000_API;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Asn1.Ocsp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using System.Web.Mvc;


namespace Service
{
    public class BearerAuthAttribute : System.Web.Http.Filters.ActionFilterAttribute
    {
        public override void OnActionExecuting(HttpActionContext actionContext)
        {
            try
            {
                // ✅ Skip validation if method has [IgnoreToken]
                var hasIgnore = actionContext.ActionDescriptor
                    .GetCustomAttributes<IgnoreTokenAttribute>()
                    .Any();

                if (hasIgnore)
                {
                    actionContext.Request.Properties["COMDB"] = WebApiConfig.GBLDB;
                    base.OnActionExecuting(actionContext);
                    return;
                }

                #region STEP 1: VERIFY BEARER TOKEN
                var authHeader = actionContext.Request.Headers.Authorization;
                if (authHeader == null || string.IsNullOrEmpty(authHeader.ToString()))
                {
                    ReturnUnauthorized(actionContext, "Authorization header missing");
                    return;
                }

                var verifyToken = WebApiConfig.Verify_token(authHeader);
                bool verifyToken_status = Convert.ToBoolean(verifyToken.status);

                if (!verifyToken_status)
                {
                    ReturnUnauthorized(actionContext, verifyToken.message.ToString());
                    return;
                }

                string token_id = verifyToken.result["Id"]?.ToString();
                string token_type = verifyToken.result["Type"]?.ToString();
                string token_comcode = verifyToken.result["Comcode"]?.ToString();
                var jsonBody = actionContext.ActionArguments.Values.OfType<JObject>().FirstOrDefault();
                string user_guid = jsonBody["user_guid"]?.ToString();

                if (string.IsNullOrEmpty(user_guid))
                {
                    LogAndReturnError(actionContext, "Parameter user_guid not passed",
                        token_id, "", jsonBody.ToString());
                    return;
                }

                if (user_guid != token_id)
                {
                    LogAndReturnError(actionContext, "The authenticated id and json id is not matching ",
                        token_id, "", jsonBody.ToString());
                    return;
                }
                #endregion

                // ✅ Skip validation if method has [IgnoreComcode]
                var hasIgnore2 = actionContext.ActionDescriptor
                    .GetCustomAttributes<IgnoreComcodeAttribute>()
                    .Any();

                if (hasIgnore2)
                {
                    actionContext.Request.Properties["COMDB"] = WebApiConfig.GBLDB;
                    base.OnActionExecuting(actionContext);
                    return;
                }

                #region STEP 2: EXTRACT AND VALIDATE COMCODE
                string comcode = jsonBody["comcode"]?.ToString();

                if (string.IsNullOrEmpty(comcode))
                {
                    LogAndReturnError(actionContext, "Parameter comcode not passed",
                        token_id, token_comcode, jsonBody.ToString());
                    return;
                }

                if (comcode != token_comcode)
                {
                    LogAndReturnError(actionContext, "The authenticated comcode and json comcode is not matching ",
                        token_id, token_comcode, jsonBody.ToString());
                    return;
                }
                #endregion

                #region STEP 3: VERIFY COMCODE WITH DATABASE
                var check_comcode_r = WebApiConfig.Check_comcode(comcode);
                if (check_comcode_r.status == false)
                {
                    LogAndReturnError(actionContext, check_comcode_r.msg,
                       token_id, token_comcode, jsonBody.ToString());
                    return;
                }
                #endregion

                #region STEP 4: SECURELY SET DATABASE CONTEXT
                actionContext.Request.Properties["COMDB"] = comcode;
                #endregion

                base.OnActionExecuting(actionContext);
            }
            catch (Exception ex)
            {
                // ✅ Prevent information leakage
                WebApiConfig.Error_log_general($"Critical error in BearerAuth: {ex.Message}",
                    "BearerAuth", "Security failure", "");

                ReturnError(actionContext, HttpStatusCode.InternalServerError,
                    "Internal server error");
            }
        }

        #region PRIVATE HELPER METHODS
        private void ReturnUnauthorized(HttpActionContext context, string message)
        {
            ReturnError(context, HttpStatusCode.Unauthorized, message);
        }

        private void ReturnError(HttpActionContext context, HttpStatusCode status, string message)
        {
            context.Response = context.Request.CreateResponse(status,
                new { status = false, message = message, result = new JObject() });
        }

        private void LogAndReturnError(HttpActionContext context, string message, string Id, string comcode, string json)
        {
            var requestUri = context.Request.RequestUri.ToString();
            var controllerName = context.ActionDescriptor.ControllerDescriptor.ControllerName;
            var actionName = context.ActionDescriptor.ActionName;

            WebApiConfig.Error_log_general(
                $"{message} - (URL: {requestUri}, Controller: {controllerName}, Action: {actionName})",
                "BearerAuth",
                $"(Comcode: {comcode}), (Id: {Id})", ""
            );

            ReturnError(context, HttpStatusCode.BadRequest, message);
        }

        #endregion
    }


    [AttributeUsage(AttributeTargets.Method)]
    public class IgnoreTokenAttribute : Attribute
    {
    }

    public class IgnoreComcodeAttribute : Attribute
    {
    }


}
