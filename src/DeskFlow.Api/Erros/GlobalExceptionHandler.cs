using DeskFlow.Application.Common;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace DeskFlow.Api.Erros;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, mensagem) = exception switch
        {
            LoginIncorretoException => (StatusCodes.Status401Unauthorized, exception.Message),
            AcessoNegadoException => (StatusCodes.Status403Forbidden, exception.Message),
            NaoEncontradoException => (StatusCodes.Status404NotFound, exception.Message),
            ConflitoException => (StatusCodes.Status409Conflict, exception.Message),
            DomainException => (StatusCodes.Status422UnprocessableEntity, exception.Message),
            // O erro é de quem enviou. Sem este caso, ele sairia como defeito do sistema e encheria o log de alarme falso.
            BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } =>
                (StatusCodes.Status413PayloadTooLarge, "Os dados enviados passam do tamanho máximo permitido."),
            // A mensagem da exceção fica fora da resposta porque pode revelar detalhes internos do sistema.
            _ => (StatusCodes.Status500InternalServerError, "Ocorreu um erro inesperado. Tente novamente mais tarde."),
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            // O ASP.NET Core não registra a exceção que um tratador assume: sem esta linha, o defeito passaria em silêncio.
            logger.LogError(exception, "Erro inesperado ao atender a requisição.");
        }

        httpContext.Response.StatusCode = status;

        await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Detail = mensagem },
        });

        // Verdadeiro mesmo sem corpo, que falta quando o cliente não aceita JSON: o status já foi decidido aqui.
        return true;
    }
}
