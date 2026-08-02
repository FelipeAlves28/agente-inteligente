using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.AI;

/// <summary>
/// Resultado da classificação de intenção (RF05), com o grau de confiança
/// usado para decidir por escalonamento humano em casos ambíguos.
/// </summary>
public sealed record IntentClassificationResult(IntentType Intent, double Confidence);
