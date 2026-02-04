using MySql.Data.MySqlClient;
using Mysqlx.Crud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Service;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Web.Http;


namespace ITJ_4000_API.Controllers
{
    public class TaskExeController : ApiController
    {
        #region GLOBAL VARIABLE
        public string mysqlconnectstring = WebApiConfig.Mysqlconnectstring();
        public string apicontroller_text = "TaskExeController";
        public int GBLTIMEOUT = 60;
        #endregion

        [HttpPost]
        public async Task<JObject> Get_counter_tts_log([FromBody] JObject value)
        {
            Response res = new Response();
            res.status = false;
            res.result = new JObject();
            res.message = "";


            string database = Request.Properties["COMDB"] as string;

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
                    res.message = "Get Successfully";

                    string controller_session = "";

                    int curlogpoint = 0;

                    using (var con_mysql = new MySqlConnection(mysqlconnectstring))
                    {
                        con_mysql.Open();

                        try
                        {
                            #region GET TTS_LOG_IN
                            controller_session = "Get_counter_tts_log - GET TTS_LOG_IN_LAST_POINT";
                            string sql_get = "SELECT (curlogpoint + 1) AS curlogpoint FROM " + database + ".TTS_LOG_IN_LAST_POINT LIMIT 1;";
                            System.Diagnostics.Debug.WriteLine(sql_get);
                            using (var cmd_get = new MySqlCommand(sql_get, con_mysql))
                            {
                                using (var reader_get = cmd_get.ExecuteReader())
                                {
                                    if (reader_get.HasRows)
                                    {
                                        while (reader_get.Read())
                                        {
                                            curlogpoint = !reader_get.IsDBNull(reader_get.GetOrdinal("curlogpoint")) ? reader_get.GetInt32(reader_get.GetOrdinal("curlogpoint")) : 0;
                                        }
                                    }
                                }
                            }
                            #endregion       

                        }
                        catch (Exception ex)
                        {
                            string exception_message = ex.ToString();
                            res.status = false;
                            res.message = exception_message;
                            Boolean error_log_status = WebApiConfig.Error_log_general(exception_message, apicontroller_text, controller_session, "");
                        }

                        con_mysql.Close();
                    }

                    await Task.Delay(5000);
                    var db = "";
                    await Task.Run(() => {
                         db = Request.Properties["COMDB"] as string;
                    });

                    res.result = new JObject()
                    {
                        ["counter"] = curlogpoint,
                        ["comcode"] = db,
                    };
                }
            }
            catch (Exception ex)
            {
                string exception_message = ex.ToString();
                res.status = false;
                res.message = exception_message;
                Boolean error_log_status = WebApiConfig.Error_log_general(exception_message, apicontroller_text, "Get_counter_tts_log", database);
            }

            String data = JsonConvert.SerializeObject(res);
            JObject jdata = JObject.Parse(data);
            return jdata;
        }// close Get_counter_tts_log

        [HttpPost]
        public JObject Execute_insert_tts_log_in([FromBody] JObject value)
        {
            Response res = new Response();
            res.status = false;
            res.result = new JObject();
            res.message = "";

            string database = Request.Properties["COMDB"] as string;

            try
            {
                if (value == null || value["tts_log_list"] == null)
                {
                    res.status = false;
                    res.message = "Parameter not passed";
                }
                else
                {
                    res.status = true;
                    res.message = "Get Successfully";

                    string controller_session = "";

                    var tts_log_list = value["tts_log_list"] as JArray;

                    int total_success_insert = 0;
                    string exception_message = "";

                    int current_ttsid = 0;

                    res.status = true;
                    res.message = "Execute Successfully";

                    #region EXECUTE                 
                    try
                    {
                        using (var con_execute = new MySqlConnection(mysqlconnectstring))
                        {

                            con_execute.Open();

                            foreach (var row in tts_log_list)
                            {
                                int ttsid = Convert.ToInt32(row["TTSID"]);
                                string ttsscript = row["TTSSCRIPT"].ToString();
                                string ttsdate = row["TTSDATE"].ToString();
                                string ttsrem = row["TTSREM"].ToString();
                                current_ttsid = ttsid;

                                using (var transaction = con_execute.BeginTransaction())
                                {
                                    #region INSERT TTS_LOG_IN
                                    controller_session = "Execute_insert_tts_log_in - INSERT TTS_LOG_IN";
                                    string sql_insert = "INSERT INTO " + database + ".tts_log_in (ttsid, ttsscript, ttsdate, ttsrem) VALUES " +
                                           "(@ttsid, @ttsscript, @ttsdate, @ttsrem); ";                                
                                    System.Diagnostics.Debug.WriteLine(sql_insert);

                                    using (var cmd_execute = new MySqlCommand(sql_insert, con_execute))
                                    {
                                        cmd_execute.CommandTimeout = GBLTIMEOUT;

                                        cmd_execute.Parameters.AddWithValue("@ttsid", ttsid);
                                        cmd_execute.Parameters.AddWithValue("@ttsscript", ttsscript);
                                        cmd_execute.Parameters.AddWithValue("@ttsdate", ttsdate);
                                        cmd_execute.Parameters.AddWithValue("@ttsrem", ttsrem);

                                        cmd_execute.ExecuteNonQuery();

                                        cmd_execute.Parameters.Clear();
                                    }
                                    #endregion

                                    transaction.Commit();
                                }

                                total_success_insert++;
                            }

                            con_execute.Close();
                        }
                    }
                    catch (Exception ex)
                    {
                        exception_message = ex.Message;
                        Boolean error_log_status = WebApiConfig.Error_log_general(ex.ToString(), apicontroller_text, controller_session, database);
                        res.status = false;
                        res.message = exception_message;
                    }
                    #endregion

                    if (exception_message != "")
                    {
                        res.status = false;
                        res.message = "Error insert on TTSID(" + current_ttsid + ") (Msg : " + exception_message + ")";
                    }
                }
            }
            catch (Exception ex)
            {
                string exception_message = ex.ToString();
                res.status = false;
                res.message = exception_message;
                Boolean error_log_status = WebApiConfig.Error_log_general(exception_message, apicontroller_text, "Execute_insert_tts_log_in", database);
            }

            String data = JsonConvert.SerializeObject(res);
            JObject jdata = JObject.Parse(data);
            return jdata;
        }// close Execute_insert_tts_log_in

    }
}