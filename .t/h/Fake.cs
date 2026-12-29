using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
namespace H;
// server finti sul pc: ia online (come openai), libretranslate, contatore
static class Fake
{
    public static readonly ConcurrentQueue<string> Log = new();
    public static void Start()
    {
        var l = new HttpListener();
        l.Prefixes.Add("http://localhost:9911/");
        l.Start();
        new Thread(() => { while (true) { var c = l.GetContext(); ThreadPool.QueueUserWorkItem(_ => { try { One(c); } catch (Exception ex) { Log.Enqueue("FAKE-ERR " + ex.Message); try { c.Response.Abort(); } catch { } } }); } }) { IsBackground = true }.Start();
    }
    static void One(HttpListenerContext c)
    {
        var p = c.Request.Url.AbsolutePath;
        var body = new StreamReader(c.Request.InputStream, Encoding.UTF8).ReadToEnd();
        void Out(string s, int code = 200) { c.Response.StatusCode = code; var b = Encoding.UTF8.GetBytes(s); c.Response.OutputStream.Write(b); c.Response.Close(); }
        if (p == "/persone")
        {
            var j = JsonNode.Parse(body);
            Log.Enqueue($"{c.Request.HttpMethod} len={c.Request.ContentLength64} codice={(j["codice"]?.ToString().Length)} type={c.Request.ContentType}");
            c.Response.StatusCode = 204; c.Response.Close(); return;
        }
        if (p == "/translate") { var j = JsonNode.Parse(body); Out(new JsonObject { ["translatedText"] = "[" + j["target"] + "] " + j["q"], ["detectedLanguage"] = new JsonObject { ["language"] = "it" } }.ToJsonString()); return; }
        if (p == "/v1/models") { Out("""{"data":[{"id":"zeta"},{"id":"alfa"}]}"""); return; }
        if (p == "/v1/chat/completions")
        {
            var j = JsonNode.Parse(body); var ms = j["messages"].AsArray(); var last = ms[^1];
            if (c.Request.Headers["Authorization"] != "Bearer chiave") { Out("""{"error":{"message":"bad key"}}""", 401); return; }
            if (j["stream"]?.GetValue<bool>() != true) { Out("""{"choices":[{"message":{"content":"ciao!"}}]}"""); return; }
            c.Response.ContentType = "text/event-stream"; c.Response.SendChunked = true;
            void Ev(string s) { c.Response.OutputStream.Write(Encoding.UTF8.GetBytes("data: " + s + "\n\n")); c.Response.OutputStream.Flush(); Thread.Sleep(30); }
            string Delta(string t) => new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["delta"] = new JsonObject { ["content"] = t } }) }.ToJsonString();
            var text = last["content"] is JsonArray ? "IMG" : last["content"]?.ToString() ?? "";
            Log.Enqueue($"chat role={last["role"]} text={(text.Length > 60 ? text[..60] : text)} tools={(j["tools"] as JsonArray)?.Count}");
            if (last["role"].ToString() == "user" && text.Contains("ricordami"))
            {
                Ev("""{"choices":[{"delta":{"tool_calls":[{"index":0,"function":{"name":"remind","arguments":"{\"what\":\"chiamare "}}]}}]}""");
                Ev("""{"choices":[{"delta":{"tool_calls":[{"index":0,"function":{"arguments":"mamma\",\"minutes\":45}"}}]}}]}""");
            }
            else { Ev(Delta("Ecco ")); Ev(Delta("la risposta: perché è così — ")); Ev(Delta(text == "IMG" ? "vedo l'immagine" : "fatto ✓ 🎉")); }
            Ev("[DONE]"); c.Response.Close(); return;
        }
        Out("no", 404);
    }
}
