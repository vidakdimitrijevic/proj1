using System.Net;
using System.Text;
using System.Text.Json;

class Program
{
    static Queue<TriviaRequest> requestQueue = new();
    static object queueLock = new();

    static SizeLimitedCache cache = new(5);

    static void Main(string[] args)
    {
        for (int i = 0; i < 5; i++)
        {
            ThreadPool.QueueUserWorkItem(ProcessRequests);
        }

        HttpListener listener = new();
        listener.Prefixes.Add("http://localhost:8080/");
        listener.Start();

        Console.WriteLine("Server pokrenut.");

        while (true)
        {
            HttpListenerContext context = listener.GetContext();

            if (!context.Request.Url!.AbsolutePath.Equals("/search"))
            {
                SendResponse(context, "Putanja nije dobra. Koristi /search?amount=15&type=multiple", "text/plain", 404);
                continue;
            }

            string amount = context.Request.QueryString["amount"] ?? "10";
            string type = context.Request.QueryString["type"] ?? "multiple";

            TriviaRequest request = new()
            {
                Amount = amount,
                Type = type,
                Context = context
            };

            lock (queueLock)
            {
                requestQueue.Enqueue(request);

                Console.WriteLine($"[QUEUE] Dodat zahtev: amount={amount}, type={type}");

                Monitor.Pulse(queueLock);
            }
        }
    }

    static void ProcessRequests(object? state)
    {
        while (true)
        {
            TriviaRequest request;

            lock (queueLock)
            {
                while (requestQueue.Count == 0)
                {
                    Monitor.Wait(queueLock);
                }

                request = requestQueue.Dequeue();
            }

            try
            {
                HandleRequest(request).Wait();
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] " + ex.Message);

                try
                {
                    SendResponse(request.Context, "Doslo je do greske na serveru.", "text/plain", 500);
                }
                catch
                {}
            }
        }
    }

    static async Task HandleRequest(TriviaRequest request)
    {
        string key = $"amount={request.Amount}&type={request.Type}";

        string? cachedData = cache.Get(key);

        if (cachedData != null)
        {
            Console.WriteLine($"[CACHE HIT] {key}");

            SendResponse(request.Context, cachedData, "application/json", 200);

            return;
        }

        Console.WriteLine($"[API CALL] {key}");

        using HttpClient client = new();

        string url = $"https://opentdb.com/api.php?amount={request.Amount}&type={request.Type}";

        string result = await client.GetStringAsync(url);

        TriviaApiResponse? apiResponse = JsonSerializer.Deserialize<TriviaApiResponse>(result);

        if (apiResponse == null || apiResponse.response_code != 0)
        {
            SendResponse(request.Context, "Ne postoje pitanja za zadati zahtev.", "text/plain", 400);

            return;
        }

        cache.Put(key, result);

        SendResponse(request.Context, result, "application/json", 200);
    }

    static void SendResponse(
        HttpListenerContext context,
        string text,
        string contentType,
        int statusCode
    )
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = contentType;
        context.Response.ContentEncoding = Encoding.UTF8;
        context.Response.ContentLength64 = bytes.Length;

        context.Response.OutputStream.Write(bytes, 0, bytes.Length);
        context.Response.OutputStream.Close();
        context.Response.Close();
    }
}