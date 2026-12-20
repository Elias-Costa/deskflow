using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace DeskFlow.Api.Documentacao;

// O OpenAPI não lê o [Authorize]. Sem esta classe, o Scalar não teria onde informar o token.
public sealed class TokenNaDocumentacao : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
    private const string Esquema = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.AddComponent(Esquema, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "O token devolvido pelo login ou pelo cadastro. Vale por 2 horas.",
        });

        return Task.CompletedTask;
    }

    // Rota por rota, e não no documento inteiro, porque o login e o cadastro não pedem token.
    public Task TransformAsync(
        OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor.EndpointMetadata.OfType<IAuthorizeData>().Any())
        {
            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(Esquema, context.Document)] = [],
                },
            ];
        }

        return Task.CompletedTask;
    }
}
