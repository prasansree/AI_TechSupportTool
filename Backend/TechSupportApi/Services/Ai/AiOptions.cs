using System.ComponentModel.DataAnnotations;

namespace TechSupportApi.Services.Ai;

public enum AiProvider
{
    Ollama,
    AzureOpenAI,
    AzureFoundry
}

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>Embeddings are stored in document_chunks.embedding, which is vector(1536).</summary>
    public const int EmbeddingDimensions = 1536;

    public AiProvider Provider { get; set; } = AiProvider.AzureFoundry;
    public OllamaOptions Ollama { get; set; } = new();
    public AzureOpenAIOptions AzureOpenAI { get; set; } = new();
    public AzureFoundryOptions AzureFoundry { get; set; } = new();

    /// <summary>Number of knowledge chunks added to each chat prompt.</summary>
    [Range(1, 20)]
    public int RetrievedChunks { get; set; } = 4;

    /// <summary>Chunks with a larger cosine distance (0 = identical, 2 = opposite) are not used.</summary>
    [Range(0.0, 2.0)]
    public double MaxDistance { get; set; } = 0.7;
}

/// <summary>Ollama is reached through its OpenAI-compatible endpoint (/v1).</summary>
public sealed class OllamaOptions
{
    public string Endpoint { get; set; } = "http://localhost:11434/v1";
    public string ChatModel { get; set; } = "llama3.2:3b";
    public string EmbeddingModel { get; set; } = "nomic-embed-text";
}

/// <summary>
/// Azure AI Foundry reached through its OpenAI-compatible endpoint (/openai/v1).
/// Authenticates with ApiKey when set, otherwise with DefaultAzureCredential (Entra ID).
/// </summary>
public sealed class AzureFoundryOptions
{
    public string Endpoint { get; set; } = "https://prsu9165-2325-resource.services.ai.azure.com/openai/v1";
    public string ApiKey { get; set; } = "";
    public string ChatDeployment { get; set; } = "Phi-4-mini-instruct";

    /// <summary>Phi-4-mini is chat only; this must be a separate 1536-dimension embedding deployment.</summary>
    public string EmbeddingDeployment { get; set; } = "text-embedding-3-small";
    public string TokenScope { get; set; } = "https://ai.azure.com/.default";
}

public sealed class AzureOpenAIOptions
{
    public string Endpoint { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string ChatDeployment { get; set; } = "";
    public string EmbeddingDeployment { get; set; } = "";
}
