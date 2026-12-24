using OpenAI;
using OpenAI.Assistants;

namespace Symplexy.Services
{
    public class OpenAIAssistantService
    {
        private readonly OpenAIClient _client;
        private readonly AssistantClient _assistantClient;
        private readonly string _assistantId;

        public OpenAIAssistantService(OpenAIClient client, IConfiguration configuration)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _assistantClient = _client.GetAssistantClient(); // official client accessor
            _assistantId = configuration["OpenAI:AssistantId"] ?? throw new ArgumentNullException("OpenAI:AssistantId");
        }

        public async Task<string> SendMessageAsync(string message, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(message))
                return string.Empty;

            // Create a thread and immediately start a run
            var threadOptions = new ThreadCreationOptions
                {
                    InitialMessages = { message }
                };

            var run = await _assistantClient.CreateThreadAndRunAsync(_assistantId, threadOptions,cancellationToken: cancellationToken);
            var runValue = run.Value;
            
            // Poll the run until it reaches a terminal state
            do
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
                run = await _assistantClient.GetRunAsync(runValue.ThreadId, runValue.Id, cancellationToken);
                runValue = run.Value;
            }
            while (!runValue.Status.IsTerminal);

            if (runValue.Status != RunStatus.Completed)
            {
                // You might want to log other terminal states like Cancelled/Failed/Expired
                return string.Empty;
            }

            // Fetch messages (newest first) and extract the assistant's latest text
            var messageOptions = new MessageCollectionOptions { Order = MessageCollectionOrder.Descending };
            var messages = _assistantClient.GetMessages(runValue.ThreadId, messageOptions, cancellationToken);

            var latestAssistant = messages
                .FirstOrDefault(m => m.Role == MessageRole.Assistant);

            if (latestAssistant == null)
                return string.Empty;

            // Content is a heterogeneous collection; pick the text items
            var text = latestAssistant.Content
                .FirstOrDefault()?.Text;

            return string.IsNullOrWhiteSpace(text) ? string.Empty : text;
        }
    }
}
