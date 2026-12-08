using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using MySql.Data.MySqlClient;
using System.Web.Script.Serialization;

namespace ConsoleApp
{
    internal class Program
    {
        static string connStr = "Server=localhost;Database=todobd;Uid=root;Pwd=root;CharSet=utf8;";
        static int failedAttempts = 0; // Счетчик для блокировки при входе

        static void Main()
        {
            HttpListener server = new HttpListener();
            server.Prefixes.Add("http://localhost:8080/");
            server.Start();
            Console.WriteLine("Сервер запущен: http://localhost:8080/");

            var json = new JavaScriptSerializer();

            while (true)
            {
                HttpListenerContext ctx = server.GetContext();
                HttpListenerRequest req = ctx.Request;
                HttpListenerResponse res = ctx.Response;

                // Разрешаем запросы из браузера (CORS)
                res.AddHeader("Access-Control-Allow-Origin", "*");
                res.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
                res.AddHeader("Access-Control-Allow-Headers", "Content-Type");

                if (req.HttpMethod == "OPTIONS")
                {
                    res.StatusCode = 200;
                    res.Close();
                    continue;
                }

                string path = req.Url.AbsolutePath;
                string answer = "";
                int code = 200;

                try
                {
                    // 1. ВХОД + БЛОКИРОВКА (POST /api/login)
                    if (path == "/api/login" && req.HttpMethod == "POST")
                    {
                        var data = json.Deserialize<Dictionary<string, object>>(ReadBody(req));
                        string login = data.ContainsKey("login") && data["login"] != null ? data["login"].ToString().Trim() : "";
                        string pass = data.ContainsKey("password") && data["password"] != null ? data["password"].ToString().Trim() : "";

                        if (login == "" || pass == "")
                        {
                            code = 400;
                            answer = json.Serialize(new { error = "Введите логин и пароль" });
                        }
                        else
                        {
                            using (var conn = new MySqlConnection(connStr))
                            {
                                conn.Open();
                                var cmd = new MySqlCommand("SELECT iduser, isAdmin FROM user WHERE login=@l AND password=@p", conn);
                                cmd.Parameters.AddWithValue("@l", login);
                                cmd.Parameters.AddWithValue("@p", pass);

                                using (var r = cmd.ExecuteReader())
                                {
                                    if (r.Read())
                                    {
                                        answer = json.Serialize(new
                                        {
                                            userId = Convert.ToInt32(r["iduser"]),
                                            isAdmin = Convert.ToBoolean(r["isAdmin"])
                                        });
                                    }
                                    else
                                    {
                                        code = 401;
                                        answer = json.Serialize(new { error = "Неверный логин или пароль" });
                                    }
                                }
                            }
                        }
                    }
                    // 2. ПОЛУЧИТЬ ЗАДАЧИ С ОБРАБОТКОЙ (GET /api/tasks?uid=1)
                    else if (path == "/api/tasks" && req.HttpMethod == "GET")
                    {
                        if (!int.TryParse(req.QueryString["uid"], out int uid))
                        {
                            code = 400; // Валидация
                            answer = json.Serialize(new { error = "Неверный uid" });
                        }
                        else
                        {
                            var list = new List<object>();
                            using (var conn = new MySqlConnection(connStr))
                            {
                                conn.Open();
                                var cmd = new MySqlCommand("SELECT idtask, title, description, status FROM task WHERE id_user=@uid", conn);
                                cmd.Parameters.AddWithValue("@uid", uid);

                                using (var r = cmd.ExecuteReader())
                                {
                                    while (r.Read())
                                    {
                                        bool done = Convert.ToBoolean(r["status"]);
                                        // ОБРАБОТКА ДАННЫХ ДЛЯ ЗАДАНИЯ 5:
                                        list.Add(new
                                        {
                                            id = Convert.ToInt32(r["idtask"]),
                                            title = r["title"].ToString().ToUpper(),
                                            description = r["description"].ToString(),
                                            isDone = done,
                                            statusText = done ? "Выполнено" : "В работе"
                                        });
                                    }
                                }
                            }
                            answer = json.Serialize(list);
                        }
                    }
                    // 3. ДОБАВИТЬ ЗАДАЧУ (POST /api/tasks/add)
                    else if (path == "/api/tasks/add" && req.HttpMethod == "POST")
                    {
                        var data = json.Deserialize<Dictionary<string, object>>(ReadBody(req));
                        string title = data["title"].ToString();
                        string desc = data["description"].ToString();
                        int uid = Convert.ToInt32(data["userId"]);

                        if (string.IsNullOrWhiteSpace(title))
                        {
                            code = 400;
                            answer = json.Serialize(new { error = "Пустой заголовок" });
                        }
                        else
                        {
                            using (var conn = new MySqlConnection(connStr))
                            {
                                conn.Open();
                                var cmd = new MySqlCommand("INSERT INTO task (title, description, status, id_user) VALUES (@t, @d, 0, @u)", conn);
                                cmd.Parameters.AddWithValue("@t", title);
                                cmd.Parameters.AddWithValue("@d", desc);
                                cmd.Parameters.AddWithValue("@u", uid);
                                cmd.ExecuteNonQuery();
                            }
                            answer = json.Serialize(new { ok = true });
                        }
                    }
                    // 4. ОБНОВИТЬ ЗАДАЧУ (POST /api/tasks/update)
                    else if (path == "/api/tasks/update" && req.HttpMethod == "POST")
                    {
                        var data = json.Deserialize<Dictionary<string, object>>(ReadBody(req));
                        int id = Convert.ToInt32(data["id"]);
                        string title = data["title"].ToString();
                        string desc = data["description"].ToString();
                        bool status = Convert.ToBoolean(data["status"]);

                        using (var conn = new MySqlConnection(connStr))
                        {
                            conn.Open();
                            var cmd = new MySqlCommand("UPDATE task SET title=@t, description=@d, status=@s WHERE idtask=@id", conn);
                            cmd.Parameters.AddWithValue("@t", title);
                            cmd.Parameters.AddWithValue("@d", desc);
                            cmd.Parameters.AddWithValue("@s", status ? 1 : 0);
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.ExecuteNonQuery();
                        }
                        answer = json.Serialize(new { ok = true });
                    }
                    // 5. УДАЛИТЬ ЗАДАЧУ (POST /api/tasks/delete?id=1)
                    else if (path == "/api/tasks/delete" && req.HttpMethod == "POST")
                    {
                        int id = int.Parse(req.QueryString["id"]);
                        using (var conn = new MySqlConnection(connStr))
                        {
                            conn.Open();
                            var cmd = new MySqlCommand("DELETE FROM task WHERE idtask=@id", conn);
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.ExecuteNonQuery();
                        }
                        answer = json.Serialize(new { ok = true });
                    }
                    // 6. АДМИНКА: ВСЕ ПОЛЬЗОВАТЕЛИ (GET /api/users)
else if (path == "/api/users" && req.HttpMethod == "GET")
                    {
                        var list = new List<object>();
                        using (var conn = new MySqlConnection(connStr))
                        {
                            conn.Open();
                            var cmd = new MySqlCommand("SELECT iduser, login, isAdmin FROM user", conn);
                            using (var r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    list.Add(new
                                    {
                                        id = Convert.ToInt32(r["iduser"]),
                                        login = r["login"].ToString(),
                                        isAdmin = Convert.ToBoolean(r["isAdmin"])
                                    });
                                }
                            }
                        }
                        answer = json.Serialize(list);
                    }
                    // 7. АДМИНКА: ДОБАВИТЬ ЮЗЕРА (POST /api/users/add)
                    else if (path == "/api/users/add" && req.HttpMethod == "POST")
                    {
                        var data = json.Deserialize<Dictionary<string, object>>(ReadBody(req));
                        string login = data["login"] != null ? data["login"].ToString().Trim() : "";
                        string pass = data["password"] != null ? data["password"].ToString().Trim() : "";
                        bool isAdmin = data.ContainsKey("isAdmin") && Convert.ToBoolean(data["isAdmin"]);

                        if (login == "" || pass == "")
                        {
                            code = 400;
                            answer = json.Serialize(new { error = "Заполните логин и пароль" });
                        }
                        else
                        {
                            using (var conn = new MySqlConnection(connStr))
                            {
                                conn.Open();

                                var checkCmd = new MySqlCommand("SELECT COUNT(*) FROM user WHERE login = @l", conn);
                                checkCmd.Parameters.AddWithValue("@l", login);
                                if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                                {
                                    code = 400;
                                    answer = json.Serialize(new { error = "Пользователь с таким логином уже существует!" });
                                }
                                else
                                {
                                    var cmd = new MySqlCommand("INSERT INTO user (login, password, isAdmin) VALUES (@l, @p, @a)", conn);
                                    cmd.Parameters.AddWithValue("@l", login);
                                    cmd.Parameters.AddWithValue("@p", pass);
                                    cmd.Parameters.AddWithValue("@a", isAdmin ? 1 : 0);
                                    cmd.ExecuteNonQuery();
                                    answer = json.Serialize(new { ok = true });
                                }
                            }
                        }
                    }
                    // 8. АДМИНКА: УДАЛИТЬ ЮЗЕРА (POST /api/users/delete?id=1)
                    else if (path == "/api/users/delete" && req.HttpMethod == "POST")
                    {
                        int id = int.Parse(req.QueryString["id"]);
                        using (var conn = new MySqlConnection(connStr))
                        {
                            conn.Open();
                            var cmd = new MySqlCommand("DELETE FROM user WHERE iduser=@id", conn);
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.ExecuteNonQuery();
                        }
                        answer = json.Serialize(new { ok = true });
                    }
                    else
                    {
                        code = 404;
                        answer = json.Serialize(new { error = "Не найдено" });
                    }
                }
                catch (Exception ex)
                {
                    code = 500;
                    answer = json.Serialize(new { error = ex.Message });
                }
                byte[] buf = Encoding.UTF8.GetBytes(answer);
                res.StatusCode = code;
                res.ContentType = "application/json; charset=utf-8";
                res.ContentLength64 = buf.Length;
                res.OutputStream.Write(buf, 0, buf.Length);
                res.Close();
            }
        }
        static string ReadBody(HttpListenerRequest req)
        {
            using (var r = new StreamReader(req.InputStream, Encoding.UTF8))
            {
                return r.ReadToEnd();
            }
        }
    }
}