using System.ClientModel;
using Microsoft.SemanticKernel;
using OpenAI;

// Semantic Kernel's embedding generator registrations are still marked experimental.
#pragma warning disable SKEXP0010

namespace TechSupportApi.Services.Ai;

public static class AiServiceCollectionExtensions
{
    /// <summary>
    /// Registers Semantic Kernel chat completion and embedding generation for the configured provider.
    /// Application code only depends on the provider-neutral abstractions, so switching providers is
    /// a configuration change.
    /// </summary>
    public static IServiceCollection AddAi(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(AiOptions.SectionName).Get<AiOptions>() ?? new AiOptions();
        services.AddSingleton(options);

        switch (options.Provider)
        {
            case AiProvider.Ollama:
                var ollama = options.Ollama;
                var client = new OpenAIClient(
                    new ApiKeyCredential("ollama"),
                    new OpenAIClientOptions
                    {
                        Endpoint = new Uri(ollama.Endpoint),
                        NetworkTimeout = TimeSpan.FromMinutes(5)
                    });
                services.AddOpenAIChatCompletion(ollama.ChatModel, client);
                services.AddOpenAIEmbeddingGenerator(ollama.EmbeddingModel, client);
                break;

            case AiProvider.AzureOpenAI:
                var azure = options.AzureOpenAI;
                if (string.IsNullOrWhiteSpace(azure.Endpoint) || string.IsNullOrWhiteSpace(azure.ApiKey) ||
                    string.IsNullOrWhiteSpace(azure.ChatDeployment) ||
                    string.IsNullOrWhiteSpace(azure.EmbeddingDeployment))
                {
                    throw new InvalidOperationException(
                        "Ai:AzureOpenAI requires Endpoint, ApiKey, ChatDeployment and EmbeddingDeployment.");
                }
                services.AddAzureOpenAIChatCompletion(azure.ChatDeployment, azure.Endpoint, azure.ApiKey);
                services.AddAzureOpenAIEmbeddingGenerator(
                    azure.EmbeddingDeployment, azure.Endpoint, azure.ApiKey,
                    dimensions: AiOptions.EmbeddingDimensions);
                break;

            default:
                throw new InvalidOperationException($"Unsupported Ai:Provider '{options.Provider}'.");
        }
        return services;
    }
}
