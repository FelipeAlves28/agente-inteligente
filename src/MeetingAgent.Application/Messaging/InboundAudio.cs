namespace MeetingAgent.Application.Messaging;

/// <summary>
/// Áudio recebido do cliente por um canal de entrada (WhatsApp), já baixado em memória
/// (RF51). É transcrito antes de entrar no fluxo do agente; os bytes não são persistidos
/// (RNF20). <see cref="IsEmpty"/> indica que o download falhou ou não trouxe conteúdo, o
/// que é tratado como falha de transcrição (RF60).
/// </summary>
public sealed record InboundAudio(byte[] Content, string MimeType)
{
    public bool IsEmpty => Content is null || Content.Length == 0;
}
