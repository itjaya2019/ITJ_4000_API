using Microsoft.IdentityModel.Tokens;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Encodings;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;
using Service;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;

namespace ITJ_4000_API
{
    #region class

    #region Response
    public class Response
    {
        public Boolean status { get; set; }
        public string message { get; set; }
        public JObject result { get; set; }
    }
    #endregion

    #region
    public class ApiResponse
    {
        public int StatusCode { get; set; }
        public string Content { get; set; }
    }
    #endregion

    #endregion

    public static class WebApiConfig
    {
        #region variable
        public static String sAppPath = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
        public static Boolean readSucc = false;
        public static Boolean readInit = false;
        public static Boolean exec_status = false;

        // [dbconnection]
        public static String GBLSERVERTYPE;

        // [mysqldbconnection]
        public static String GBLSERVER;
        public static String GBLUID;
        public static String GBLPWD;
        public static String GBLDB;
        public static String GBLPORT;

        // [setup]
        public static string FOLDER_NAME;
        //public static string SYSKY;
        //public static string SYSIV;
        //public static string WEB_LINK;
        //public static int VERIFY_EMAIL_VALID_SECOND;
        //public static int RESET_PASSEORD_VALID_SECOND;
        #endregion

        #region inifile
        public class IniFile
        {
            string Path;
            string EXE = Assembly.GetExecutingAssembly().GetName().Name;

            [DllImport("kernel32", CharSet = CharSet.Unicode)]
            static extern long WritePrivateProfileString(string Section, string Key, string Value, string FilePath);

            [DllImport("kernel32", CharSet = CharSet.Unicode)]
            static extern int GetPrivateProfileString(string Section, string Key, string Default, StringBuilder RetVal, int Size, string FilePath);

            public IniFile(string IniPath = null)
            {
                Path = new FileInfo(IniPath ?? EXE + ".ini").FullName.ToString();
            }

            public string Read(string Key, string Section = null)
            {
                var RetVal = new StringBuilder(255);
                GetPrivateProfileString(Section ?? EXE, Key, "", RetVal, 255, Path);
                return RetVal.ToString();
            }

            public bool KeyExists(string Key, string Section = null)
            {
                return Read(Key, Section).Length > 0;
            }

        }
        #endregion

        public static void Register(HttpConfiguration config)
        {
            // Web API configuration and services
            ReadInitialVariable();

            // Web API routes
            config.MapHttpAttributeRoutes();

            config.Filters.Add(new BearerAuthAttribute());

            //config.Routes.MapHttpRoute(
            //    name: "DefaultApi",
            //    routeTemplate: "api/{controller}/{id}",
            //    defaults: new { id = RouteParameter.Optional }
            //);
            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: FOLDER_NAME + "/{controller}/{action}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );
        }

        public static Boolean ReadInitialVariable()
        {
            String sIniPath = HttpContext.Current.Server.MapPath("~/Config");
            String filename = Path.Combine(sIniPath, "INIT.ini");

            if (System.IO.File.Exists(filename))
            {
                try
                {
                    IniFile ini = new IniFile(filename);

                    // [dbconnection]
                    GBLSERVERTYPE = ini.Read("GBLSERVERTYPE", "dbconnection").Trim();

                    // [mysqldbconnection]
                    GBLSERVER = ini.Read("GBLSERVER", "mysqldbconnection").Trim();
                    GBLUID = ini.Read("GBLUID", "mysqldbconnection").Trim();
                    GBLPWD = ini.Read("GBLPWD", "mysqldbconnection").Trim();
                    GBLPORT = ini.Read("GBLPORT", "mysqldbconnection").Trim();
                    GBLDB = ini.Read("GBLDB", "mysqldbconnection").Trim();

                    if (String.IsNullOrEmpty(GBLPWD) || String.IsNullOrWhiteSpace(GBLPWD))
                    {
                        GBLPWD = "masterkey";
                    }

                    readSucc = true;

                    if (readSucc == true)
                    {
                        // [setup]
                        FOLDER_NAME = ini.Read("FOLDER_NAME", "setup").Trim();
                        //SYSKY = ini.Read("SYSKY", "setup").Trim();
                        //SYSIV = ini.Read("SYSIV", "setup").Trim();
                        //WEB_LINK = ini.Read("WEB_LINK", "setup").Trim();
                        //VERIFY_EMAIL_VALID_SECOND = Convert.ToInt32(ini.Read("VERIFY_EMAIL_VALID_SECOND", "setup").Trim());
                        //RESET_PASSEORD_VALID_SECOND = Convert.ToInt32(ini.Read("RESET_PASSEORD_VALID_SECOND", "setup").Trim());
                    }
                }
                catch (Exception fe)
                {
                    readSucc = false;
                    Boolean error_log_status = WebApiConfig.Error_log_general(fe.ToString(), "WebApiConfig", "ReadInitialVariable", "Anonymous");
                }
            }
            else
            {
                /*Console.WriteLine("\r\nFailed to read INIT file");*/
                readSucc = false;
            }
            /*System.Diagnostics.Debug.WriteLine("success");*/
            return readSucc;
        }

        public static Boolean Error_log_general(string exception_message, string type, string controller, string comcode)
        {
            try
            {
                if (comcode == "")
                {
                    comcode = "Anonymous";
                }

                StringBuilder sb_error_log = new StringBuilder();
                String sAppPath_error_log = HttpContext.Current.Server.MapPath("~/Temp/API");
                string sFilePath_error_log = "";

                string day = DateTime.Now.ToString("yyyy-MM-dd");
                string only_day = DateTime.Now.ToString("dd");
                string datetime = DateTime.Now.ToString("yyyy-MM");
                string date_path = sAppPath_error_log + "/" + datetime + "/" + only_day + "/" + comcode;

                if (!Directory.Exists(sAppPath_error_log))
                {
                    Directory.CreateDirectory(sAppPath_error_log);
                }
                if (!Directory.Exists(date_path))
                {
                    Directory.CreateDirectory(date_path);
                }
                sFilePath_error_log = Path.Combine(date_path, type + "_" + day + ".txt");
                if (!File.Exists(sFilePath_error_log))
                {
                    File.Create(sFilePath_error_log).Dispose();
                }

                sb_error_log.AppendLine(DateTime.Now.ToString());
                sb_error_log.AppendLine(controller);
                sb_error_log.AppendLine(exception_message);
                sb_error_log.AppendLine();
                File.AppendAllText(sFilePath_error_log, sb_error_log.ToString());
                sb_error_log.Clear();
            }
            catch (Exception ex)
            {
                string ex_message = ex.ToString();
            }


            return true;
        }

        public static string Mysqlconnectstring()
        {
            string empty_database = "";
            string d_port_string = "";
            if (GBLPORT == "" || GBLPORT == null)
            {
                d_port_string = "";
            }
            else
            {
                d_port_string = ";Port=" + GBLPORT;
            }

            //string MySqlConnectionString = "server=" + GBLSERVER + d_port_string + ";userid=" + GBLUID + ";password=" + GBLPWD + ";database=" + GBLDB + ";";

            string MySqlConnectionString =
                "Server=" + GBLSERVER + d_port_string + ";" +
                "Database=" + empty_database + ";" +
                "User Id=" + GBLUID + ";" +
                "Password=" + GBLPWD + ";" +
                "Charset=utf8;" +
                "Convert Zero Datetime = True;";

            return MySqlConnectionString;
        }

        public static string uuid()
        {
            // Generate a UUID (GUID) and remove the hyphens
            string uuid = Guid.NewGuid().ToString("N").ToUpper();
            return uuid;
        }

        public static async Task<ApiResponse> PostURI(Uri u, HttpContent c)
        {
            var response = new ApiResponse();
            try
            {
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(60);
                    HttpResponseMessage result = await client.PostAsync(u, c);
                    response.StatusCode = (int)result.StatusCode;
                    response.Content = await result.Content.ReadAsStringAsync();
                }
            }
            catch (Exception ex)
            {
                var obj = new { status = false, message = ex.ToString(), url = u };
                response.Content = JsonConvert.SerializeObject(obj);
                response.StatusCode = 500;
            }
            return response;
        }

        public static string GenerateToken(int length = 32)
        {
            byte[] randomBytes = new byte[length];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            // Convert to Base64 URL-safe string
            string token = Convert.ToBase64String(randomBytes)
                .Replace("+", "-")
                .Replace("/", "_")
                .Replace("=", ""); // remove padding for URL safety

            return token;
        }

        public static string HashSHA256(string token)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(token));
                return Convert.ToBase64String(bytes);
            }
        }

        public static string HashPBKDF2(string plaintext)
        {
            using (var deriveBytes = new Rfc2898DeriveBytes(plaintext, 16, 10000)) // 16 byte salt, 10k iterations
            {
                byte[] salt = deriveBytes.Salt;
                byte[] key = deriveBytes.GetBytes(32); // 256-bit key

                var hashBytes = new byte[49]; // 16 + 32 + 1 bytes
                Buffer.BlockCopy(salt, 0, hashBytes, 1, 16);
                Buffer.BlockCopy(key, 0, hashBytes, 17, 32);
                hashBytes[0] = 0x00; // version byte

                return Convert.ToBase64String(hashBytes);
            }
        }

        public static bool VerifyPBKDF2(string plaintext, string hash_plaintext)
        {
            byte[] hashBytes = Convert.FromBase64String(hash_plaintext);
            byte[] salt = new byte[16];
            Buffer.BlockCopy(hashBytes, 1, salt, 0, 16);

            using (var deriveBytes = new Rfc2898DeriveBytes(plaintext, salt, 10000))
            {
                byte[] key = deriveBytes.GetBytes(32);
                for (int i = 0; i < 32; i++)
                {
                    if (hashBytes[i + 17] != key[i]) return false;
                }
                return true;
            }
        }

        public static Response Verify_token(System.Net.Http.Headers.AuthenticationHeaderValue authHeader)
        {
            var res = new Response();
            try
            {
                if (authHeader != null && authHeader.Scheme == "Bearer")
                {
                    string mysqlconnectstring = Mysqlconnectstring();
                    string database = GBLDB;

                    string token = authHeader.Parameter;

                    var tokenHandler = new JwtSecurityTokenHandler();

                    string jwt_key = Get_setup("JWTK").value;

                    var key = Convert.FromBase64String(jwt_key); // same key as signing

                    try
                    {
                        tokenHandler.ValidateToken(token, new TokenValidationParameters
                        {
                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = new SymmetricSecurityKey(key),
                            ValidateIssuer = true,
                            ValidIssuers = new[]
                            {
                                "ITJ_4000_EXE",
                                "ITJ_4000_WEB",
                            },
                            ValidateAudience = true,
                            ValidAudience = "ITJ_4000_API",
                            ValidateLifetime = true,
                            ClockSkew = TimeSpan.Zero // strict expiry
                        }, out SecurityToken validatedToken);

                        var jwtToken = (JwtSecurityToken)validatedToken;
                        string Id = jwtToken.Claims.FirstOrDefault(claim => claim.Type == "Id").Value;
                        string Type = jwtToken.Claims.FirstOrDefault(claim => claim.Type == "Type").Value;
                        string Comcode = jwtToken.Claims.FirstOrDefault(claim => claim.Type == "Comcode").Value;
                        string issuer = jwtToken.Issuer;

                        res.status = true;
                        res.message = "Valid jwt token";
                        res.result = new JObject()
                        {
                            ["Id"] = Id,
                            ["Type"] = Type,
                            ["Comcode"] = Comcode,
                        };

                        if (string.IsNullOrEmpty(Id) || string.IsNullOrEmpty(Type) || string.IsNullOrEmpty(Comcode))
                        {
                            res.status = false;
                            res.message = "Invalid token payload";
                            res.result = new JObject();
                        }
                        else if (issuer == "ITJ_4000_EXE")
                        {
                            if (Id != "AUTO EXE")
                            {
                                res.status = false;
                                res.message = "Token id does not match client id";
                                res.result = new JObject();
                            }
                        }
                        else if (issuer == "ITJ_4000_WEB")
                        {

                        }
                        else
                        {
                            res.status = false;
                            res.message = "Token issuer invalid";
                            res.result = new JObject();
                        }

                    }
                    catch (Exception ex)
                    {
                        res.status = false;
                        res.message = ex.Message.ToString() + " - Invalid jwt token";
                        res.result = new JObject();
                    }
                }
                else
                {
                    res.status = false;
                    res.message = "Missing Authorization token in header.";
                    res.result = new JObject();
                }
            }
            catch (Exception ex)
            {
                res.status = false;
                res.message = ex.Message.ToString() + " - Invalid jwt token";
                res.result = new JObject();
                Error_log_general(ex.ToString(), "Verify_token", "WebApiConfig", "");
            }

            return res;

        }//close Verify_token

        public static string Generate_md5(string input)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(input);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                StringBuilder builder = new StringBuilder();

                for (int i = 0; i < hashBytes.Length; i++)
                {
                    builder.Append(hashBytes[i].ToString("x2")); // Convert byte to hex format
                }

                return builder.ToString();
            }
        }

        public static string EncryptRSA(string input)
        {
            try
            {
                byte[] dataToEncrypt = Encoding.UTF8.GetBytes(input);
                string publicKeyPath = System.Web.Hosting.HostingEnvironment.MapPath($"~/RSA_KEY/public_key.pem");

                using (var reader = File.OpenText(publicKeyPath))
                {
                    PemReader pemReader = new PemReader(reader);
                    RsaKeyParameters keyPair = (RsaKeyParameters)pemReader.ReadObject();

                    var engine = new Pkcs1Encoding(new RsaEngine());
                    engine.Init(true, keyPair);

                    byte[] encryptedBytes = engine.ProcessBlock(dataToEncrypt, 0, dataToEncrypt.Length);
                    string encryptedBase64 = Convert.ToBase64String(encryptedBytes);

                    return encryptedBase64;
                }
            }
            catch (Exception ex)
            {
                string exception_message = ex.ToString();
                Boolean error_log_status = Error_log_general(exception_message, "EncryptRSA", "WebApiConfig", "");
                return "";
            }
        }

        public static string DecryptRSA(string base64EncryptedText)
        {
            try
            {
                string privateKeyPath = System.Web.Hosting.HostingEnvironment.MapPath($"~/RSA_KEY/private_key.pem");
                byte[] encryptedBytes = Convert.FromBase64String(base64EncryptedText);

                using (var reader = File.OpenText(privateKeyPath))
                {
                    PemReader pemReader = new PemReader(reader);
                    AsymmetricCipherKeyPair keyPair = (AsymmetricCipherKeyPair)pemReader.ReadObject();

                    var engine = new Pkcs1Encoding(new RsaEngine());
                    engine.Init(false, keyPair.Private);

                    byte[] decrypted = engine.ProcessBlock(encryptedBytes, 0, encryptedBytes.Length);
                    string decryptedText = Encoding.UTF8.GetString(decrypted);
                    return decryptedText;
                }
            }
            catch (Exception ex)
            {
                string exception_message = ex.ToString();
                Boolean error_log_status = Error_log_general(exception_message, "DecryptRSA", "WebApiConfig", "");
                return "";
            }
        }

        public static (string value, string value2) Get_setup(string code)
        {
            string database = GBLDB;
            string sqlconnectionstring = Mysqlconnectstring();

            string value = "";
            string value2 = "";

            try
            {
                #region get_setup
                using (var con_get_setup = new MySqlConnection(sqlconnectionstring))
                {
                    con_get_setup.Open();
                    string sql_get_setup = "SELECT a.* FROM " + database + ".SETUP a WHERE a.CODE = @code AND a.IS_ACTIVE = 1 ORDER BY a.CODE ASC LIMIT 1 OFFSET 0 ";
                    System.Diagnostics.Debug.WriteLine(sql_get_setup);
                    using (var cmd_get_setup = new MySqlCommand(sql_get_setup, con_get_setup))
                    {
                        cmd_get_setup.Parameters.AddWithValue("@code", code);
                        using (var reader_get_setup = cmd_get_setup.ExecuteReader())
                        {
                            if (reader_get_setup.HasRows)
                            {
                                while (reader_get_setup.Read())
                                {
                                    value = !reader_get_setup.IsDBNull(reader_get_setup.GetOrdinal("VALUE")) ? reader_get_setup.GetString(reader_get_setup.GetOrdinal("VALUE")) : "";
                                    value2 = !reader_get_setup.IsDBNull(reader_get_setup.GetOrdinal("VALUE2")) ? reader_get_setup.GetString(reader_get_setup.GetOrdinal("VALUE2")) : "";
                                }//close while
                            }//close if has rows
                        }//close reader
                        cmd_get_setup.Parameters.Clear();
                    }//close sql command
                    con_get_setup.Close();
                }//close connection
                #endregion

                return (value, value2);
            }
            catch (Exception ex)
            {

                Error_log_general(ex.ToString(), "WebApiConfig", "Get_setup", "");

                return (null, null);
            }

        }

        public static (bool status, string msg) Check_comcode(string comcode)
        {
            string database = GBLDB;
            string sqlconnectionstring = Mysqlconnectstring();

            bool is_exists = false;
            string msg = "";

            try
            {
                using (var con_get_setup = new MySqlConnection(sqlconnectionstring))
                {
                    con_get_setup.Open();
                    string sql_get_setup = "SELECT a.* FROM " + database + ".FNB4_USERS a WHERE a.ACTIVATION = @ACTIVATION LIMIT 1 ";
                    System.Diagnostics.Debug.WriteLine(sql_get_setup);
                    using (var cmd_get_setup = new MySqlCommand(sql_get_setup, con_get_setup))
                    {
                        cmd_get_setup.Parameters.AddWithValue("@ACTIVATION", comcode);
                        using (var reader_get_setup = cmd_get_setup.ExecuteReader())
                        {
                            if (reader_get_setup.HasRows)
                            {
                                is_exists = true;
                            }
                            else
                            {
                                is_exists = false;
                                msg = "Comcode not exists";
                            }
                        }//close reader
                        cmd_get_setup.Parameters.Clear();
                    }//close sql command
                    con_get_setup.Close();
                }//close connection

                return (is_exists, msg);
            }
            catch (Exception ex)
            {

                Error_log_general(ex.ToString(), "Check_comcode", "WebApiConfig", "");

                return (false, ex.Message);
            }

        }

    }
}
