namespace DeskFlow.Application.Painel;

// A lista traz sempre os cinco status, na ordem do fluxo (RN-03), com zero em quem não tem chamado (RF-09).
public sealed record PainelResponse(IReadOnlyList<QuantidadePorStatusResponse> PorStatus, int Atrasados);
