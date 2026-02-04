using Microsoft.IdentityModel.Tokens;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Service;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Http;

namespace ITJ_4000_API.Controllers
{
    public class GeneralFunctionController : ApiController
    {
        #region GLOBAL VARIABLE
        public string mysqlconnectstring = WebApiConfig.Mysqlconnectstring();
        public string apicontroller_text = "TaskExeController";
        public int GBLTIMEOUT = 60;
        public string error_message = "An unexpected error occurred. Please try again later.";
        #endregion

        [IgnoreToken]
        [HttpPost]
        public JObject Generate_jwttoken([FromBody] JObject value)
        {
            Response res = new Response();
            res.status = false;
            res.result = new JObject();
            res.message = "";

            try
            {
                if (value == null || value["id"] == null || value["type"] == null || value["comcode"] == null)
                {
                    res.status = false;
                    res.message = "Parameter not passed";
                }
                else
                {
                    res.status = true;
                    res.message = "Generate Successful.";

                    string id = value["id"].ToString();
                    string type = value["type"].ToString();
                    string comcode = value["comcode"].ToString();

                    string issuer_jwt = "";

                    #region CHECK TYPE
                    if (type == "01")
                    {
                        issuer_jwt = "ITJ_4000_EXE";
                    }
                    else if (type == "02")
                    {
                        issuer_jwt = "ITJ_4000_WEB";
                    }
                    else
                    {
                        return new JObject()
                        {
                            ["status"] = false,
                            ["message"] = "Invalid type",
                        };
                    }
                    #endregion

                    string jwt_key = WebApiConfig.Get_setup("JWTK").value;

                    var check_comcode_r = WebApiConfig.Check_comcode(comcode);
                    if(check_comcode_r.status == false)
                    {
                        return new JObject()
                        {
                            ["status"] = false,
                            ["message"] = check_comcode_r.msg,
                        };
                    }

                    string controller_session = "";

                    try
                    {
                        #region GENERATE JWT TOKEN
                        controller_session = "Generate_jwttoken - GENERATE JWT TOKEN";
                        var claims = new[]
                        {
                            new Claim("Id", id),      // ✅ custom claim
                            new Claim("Type", type),
                            new Claim("Comcode", comcode),
                        };

                        var key = new SymmetricSecurityKey(Convert.FromBase64String(jwt_key));
                        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                        var token = new JwtSecurityToken(
                            issuer: issuer_jwt,
                            audience: "ITJ_4000_API",
                            claims: claims,
                            expires: DateTime.Now.AddHours(1), // token expiry
                            signingCredentials: creds
                        );

                        string jwt_token = new JwtSecurityTokenHandler().WriteToken(token);

                        #endregion

                        res.result = new JObject()
                        {
                            ["jwt_token"] = jwt_token,
                        };

                    }
                    catch (Exception ex)
                    {
                        string exception_message = ex.ToString();
                        res.status = false;
                        res.message = error_message;
                        Boolean error_log_status = WebApiConfig.Error_log_general(exception_message, apicontroller_text, controller_session, "");
                    }

                }
            }
            catch (Exception ex)
            {
                string exception_message = ex.ToString();
                res.status = false;
                res.message = error_message;
                Boolean error_log_status = WebApiConfig.Error_log_general(exception_message, apicontroller_text, "Generate_jwttoken", "Anonymous");
            }

            String data = JsonConvert.SerializeObject(res);
            JObject jdata = JObject.Parse(data);
            return jdata;
        }// close Generate_jwttoken

        [IgnoreToken]
        [HttpPost]
        public JObject Generate_jwtkey([FromBody] JObject value)
        {
            Response res = new Response();
            res.status = false;
            res.result = new JObject();
            res.message = "";

            try
            {
                if (value == null)
                {
                    res.status = false;
                    res.message = "Parameter not passed";
                }
                else
                {
                    res.status = true;
                    res.message = "Generate Successful.";

                    try
                    {
                        var bytes = new byte[32]; // 256-bit
                        using (var rng = RandomNumberGenerator.Create())
                        {
                            rng.GetBytes(bytes);
                        }

                        string jwt_key = Convert.ToBase64String(bytes);

                        res.result = new JObject()
                        {
                            ["jwt_key"] = jwt_key,
                        };

                    }
                    catch (Exception ex)
                    {
                        string exception_message = ex.ToString();
                        res.status = false;
                        res.message = error_message;
                        Boolean error_log_status = WebApiConfig.Error_log_general(exception_message, apicontroller_text, "Generate_jwtkey", "");
                    }

                }
            }
            catch (Exception ex)
            {
                string exception_message = ex.ToString();
                res.status = false;
                res.message = error_message;
                Boolean error_log_status = WebApiConfig.Error_log_general(exception_message, apicontroller_text, "Generate_jwtkey", "Anonymous");
            }

            String data = JsonConvert.SerializeObject(res);
            JObject jdata = JObject.Parse(data);
            return jdata;
        }// close Generate_jwtkey
    }
}