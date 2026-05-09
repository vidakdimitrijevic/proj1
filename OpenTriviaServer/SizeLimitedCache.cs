public class SizeLimitedCache
{
    private readonly Dictionary<string, string> cache = new();

    private readonly Queue<string> order = new();

    private readonly object cacheLock = new();

    private readonly int maxSize;

    public SizeLimitedCache(int maxSize)
    {
        this.maxSize = maxSize;
    }

    public string? Get(string key)
    {
        lock (cacheLock)
        {
            if (cache.ContainsKey(key))
            {
                return cache[key];
            }

            return null;
        }
    }

    public void Put(string key, string value)
    {
        lock (cacheLock)
        {
            if (!cache.ContainsKey(key))
            {
                if (cache.Count >= maxSize)
                {
                    string oldest = order.Dequeue();

                    cache.Remove(oldest);

                    Console.WriteLine($"[CACHE REMOVE] {oldest}");
                }

                cache[key] = value;

                order.Enqueue(key);
            }
        }
    }
}
