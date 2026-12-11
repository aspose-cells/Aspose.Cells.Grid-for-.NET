using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Aspose.Cells.GridJs;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GridJsExample.Chat
{
    public sealed class WorkbookChatSettings
    {
        public string ModelUrl { get; set; }
        public string Model { get; set; }
        public bool EnableImageUnderstanding { get; set; }
        public string VisionModel { get; set; }
        public string ApiKey { get; set; }
        public string Prompt { get; set; }
        public int ModelTimeoutMs { get; set; } = 30000;

        public string EffectiveVisionModel => string.IsNullOrEmpty(VisionModel) ? Model : VisionModel.Trim();

        public bool HasModel => !string.IsNullOrEmpty(ModelUrl) && !string.IsNullOrEmpty(Model);

        public Uri GetModelEndpoint()
        {
            if (!Uri.TryCreate(ModelUrl, UriKind.Absolute, out var url) ||
                (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
                throw new InvalidOperationException("GridJsChat:ModelUrl must be a full HTTP or HTTPS request URL.");
            return url;
        }
    }

    public sealed class WorkbookChatModel : IGridJsChatModel
    {
        private readonly HttpClient http;
        private readonly WorkbookChatSettings settings;
        private readonly bool isVision;

        public WorkbookChatModel(HttpClient http, IOptions<WorkbookChatSettings> settings)
            : this(http, settings.Value, false)
        {
        }

        private WorkbookChatModel(HttpClient http, WorkbookChatSettings settings, bool isVision)
        {
            this.http = http;
            this.settings = settings;
            this.isVision = isVision;
        }

        public IGridJsChatModel ForVision() => new WorkbookChatModel(http, settings, true);

        public async Task<string> CompleteAsync(
            string messagesJson, string toolsJson, CancellationToken cancellationToken)
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(settings.ModelTimeoutMs);
            var messages = JArray.Parse(messagesJson);
            if (!isVision && !string.IsNullOrEmpty(settings.Prompt))
                messages.Insert(0, new JObject { ["role"] = "system", ["content"] = settings.Prompt });
            var payload = new JObject
            {
                ["model"] = isVision ? settings.EffectiveVisionModel : settings.Model,
                ["messages"] = messages,
                ["stream"] = false
            };
            if (isVision) payload["max_tokens"] = 2048;
            var tools = JArray.Parse(toolsJson);
            if (tools.Count > 0) payload["tools"] = tools;
            var json = payload.ToString(Formatting.None);
            using var message = new HttpRequestMessage(HttpMethod.Post, settings.GetModelEndpoint())
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            if (!string.IsNullOrEmpty(settings.ApiKey))
                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);

            using var response = await http.SendAsync(message, deadline.Token);
            response.EnsureSuccessStatusCode();
            var reply = JObject.Parse(await response.Content.ReadAsStringAsync());
            return NormalizeAssistant(reply).ToString(Formatting.None);
        }

        private static JObject NormalizeAssistant(JObject reply)
        {
            var assistant = reply["choices"]?[0]?["message"] as JObject;
            if (assistant == null)
                throw new InvalidOperationException("Model response has no assistant message.");
            if (assistant["role"] == null || assistant["role"].Type == JTokenType.Null)
                assistant["role"] = "assistant";
            if (assistant["content"] is JArray parts)
            {
                var text = new StringBuilder();
                foreach (var part in parts)
                {
                    if (part is JObject item && item["text"]?.Type == JTokenType.String)
                        text.Append((string)item["text"]);
                }
                assistant["content"] = text.ToString();
            }
            if (assistant["tool_calls"] is JArray calls)
            {
                foreach (var call in calls)
                {
                    if (call is JObject item && item["function"] is JObject function)
                    {
                        var arguments = function["arguments"];
                        if (arguments != null && arguments.Type != JTokenType.String && arguments.Type != JTokenType.Null)
                            function["arguments"] = arguments.ToString(Formatting.None);
                    }
                }
            }
            return assistant;
        }
    }
}
