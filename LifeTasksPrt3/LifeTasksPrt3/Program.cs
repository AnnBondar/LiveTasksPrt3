using HtmlAgilityPack;

namespace LifeTasksPrt3;

class Program
{
    static async Task Main()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        Console.WriteLine("=== Задание 1 ===");
        await Task1(client);
        Console.WriteLine("=== Задание 2 ===");
        await Task2(client);
        Console.WriteLine("=== Задание 3 ===");
        await Task3(client);
        Console.WriteLine("=== Задание 4 ===");
        await Task4(client);
        // End Main
    }

    static async Task Task1(HttpClient client)
    {
        string url = "https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/overview";
        string html = await client.GetStringAsync(url);
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // 1.1) Sentence with "async and await"
        var text = doc.DocumentNode.InnerText;
        var sentences = text.Split('.', '!', '?');
        var sentence = sentences.FirstOrDefault(s => s.Contains("async and await", StringComparison.OrdinalIgnoreCase));
        Console.WriteLine("Sentence with 'async and await': " + sentence?.Trim());

        // 1.2) Paragraph with "equivalent format"
        var paragraph = doc.DocumentNode.SelectNodes("//p")
            ?.FirstOrDefault(p => p.InnerText.Contains("equivalent format"));
        Console.WriteLine("Paragraph with 'equivalent format': " + paragraph?.InnerText.Trim());

        // 1.3) Count of words with "program"
        int programCount = html.Split(new char[] { ' ', '\n', '\r', '.', ',', ';', '!', '?' },
                StringSplitOptions.RemoveEmptyEntries)
            .Count(w => w.ToLower().Contains("program"));
        Console.WriteLine("Count of words with 'program': " + programCount);
    }

    // Get all images
    static async Task Task2(HttpClient client)
    {
        string url = "https://unsplash.com/wallpapers";
        string html = await client.GetStringAsync(url);
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var images = doc.DocumentNode.SelectNodes("//img[@src]");
        Console.WriteLine("Amount of found images: " + images?.Count);
        if (images != null && images.Count > 0)
        {
            Console.WriteLine("Image links:");
            foreach (var img in images)
            {
                string src = img.GetAttributeValue("src", "");
                if (!string.IsNullOrEmpty(src))
                    Console.WriteLine(src);
            }
        }
    }

    // Find a link to semantic versioning article and get History section from it
    static async Task Task3(HttpClient client)
    {
        string mainUrl = "https://en.wikipedia.org/wiki/.NET";
        string baseUrl = "https://en.wikipedia.org";
        string mainHtml = await client.GetStringAsync(mainUrl);
        var mainDoc = new HtmlDocument();
        mainDoc.LoadHtml(mainHtml);

        var semVerLinkNode = mainDoc.DocumentNode
            .SelectNodes("//a[@href]")
            ?.FirstOrDefault(n => n.GetAttributeValue("href", "")
                .IndexOf("Semantic_versioning", StringComparison.OrdinalIgnoreCase) >= 0);

        if (semVerLinkNode == null)
        {
            Console.WriteLine("Link for Semantic Versioning is not found");
            return;
        }

        string semVerHref = semVerLinkNode.GetAttributeValue("href", "");
        string semVerUrl = semVerHref.StartsWith("http") ? semVerHref : baseUrl + semVerHref;

        Console.WriteLine("Link for Semantic Versioning: " + semVerUrl);

        string semHtml = await client.GetStringAsync(semVerUrl);
        var semDoc = new HtmlDocument();
        semDoc.LoadHtml(semHtml);

        var idNode = semDoc.DocumentNode.SelectSingleNode("//*[@id='History']");
        HtmlNode h2Node = null;

        if (idNode != null)
        {
            if (idNode.Name == "h2")
            {
                h2Node = idNode;
            }
            else
            {
                h2Node = idNode.Ancestors("h2").FirstOrDefault();
            }
        }

        if (h2Node == null)
        {
            h2Node = semDoc.DocumentNode
                .SelectSingleNode("//h2[normalize-space(string(.))='History' or " +
                                  "contains(translate(string(.),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'history')]");
        }

        if (h2Node == null)
        {
            Console.WriteLine("History section is not found");
            return;
        }

        HtmlNode startWrapper = h2Node.ParentNode ?? h2Node;
        HtmlNode node = startWrapper.NextSibling;

        var paragraphs = new List<string>();

        while (node != null)
        {
            if (node.NodeType == HtmlNodeType.Text || node.NodeType == HtmlNodeType.Comment)
            {
                node = node.NextSibling;
                continue;
            }

            if (node.Name == "h2" || node.SelectSingleNode(".//h2") != null)
            {
                break;
            }

            if (node.Name == "p")
            {
                var txt = HtmlEntity.DeEntitize(node.InnerText).Trim();
                if (!string.IsNullOrEmpty(txt))
                {
                    paragraphs.Add(txt);
                }
            }
            else
            {
                foreach (var p in node.Descendants("p"))
                {
                    var t = HtmlEntity.DeEntitize(p.InnerText).Trim();
                    if (!string.IsNullOrEmpty(t))
                    {
                        paragraphs.Add(t);
                    }
                }
            }

            node = node.NextSibling;
        }

        // Output
        Console.WriteLine("=== History ===");
        if (paragraphs.Count == 0)
        {
            Console.WriteLine("(Параграфы не найдены)");
        }
        else
        {
            foreach (var p in paragraphs)
            {
                Console.WriteLine(p);
            }
        }
    }

    static async Task Task4(HttpClient client)
    {
        string url = "https://www.foxtrot.com.ua/uk/shop/mobilnye_telefony_samsung_smartfon.html?filter=44959%3D137%3B";
        var html = await client.GetStringAsync(url);
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var pricesByConfig = new Dictionary<string, List<decimal>>();

        var cards = doc.DocumentNode.SelectNodes("//div[contains(@class,'card js-card')]");
        if (cards != null)
        {
            foreach (var card in cards)
            {
                var titleAttr = card.SelectSingleNode(".//div[contains(@class,'card__head')]")
                    ?.GetAttributeValue("data-title", null);
                var priceAttr = card.SelectSingleNode(".//div[contains(@class,'card__head')]")
                    ?.GetAttributeValue("data-price", null);

                if (!string.IsNullOrEmpty(titleAttr) && !string.IsNullOrEmpty(priceAttr))
                {
                    decimal price = decimal.Parse(priceAttr);
                    var configStart = titleAttr.IndexOf("Galaxy S25 Ultra", StringComparison.OrdinalIgnoreCase);
                    if (configStart >= 0)
                    {
                        var rest = titleAttr.Substring(configStart + "Galaxy S25 Ultra".Length).Trim();
                        var firstSpace = rest.IndexOf(' ');
                        string config = firstSpace > 0 ? rest.Substring(0, firstSpace) : rest;

                        if (!pricesByConfig.ContainsKey(config))
                        {
                            pricesByConfig[config] = new List<decimal>();
                        }

                        pricesByConfig[config].Add(price);
                    }
                }
            }

            // Output of avg price for each configuration
            foreach (var kvp in pricesByConfig)
            {
                var avgPrice = kvp.Value.Average();
                Console.WriteLine($"Configuration {kvp.Key}: Average price = {avgPrice:F2} грн.");
            }
        }
        else
        {
            Console.WriteLine("No product cards are found on this page.");
        }
    }

    //End Program
}