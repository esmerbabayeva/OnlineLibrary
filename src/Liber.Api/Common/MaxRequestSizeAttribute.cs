using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Liber.Api.Common;

/// <summary>Limits the request body and answers an oversized upload in the usual error format, before the body is read.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class MaxRequestSizeAttribute(long bytes) : Attribute, IResourceFilter, IRequestSizeLimitMetadata
{
    public long? MaxRequestBodySize => bytes;

    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (context.HttpContext.Request.ContentLength > bytes) context.Result = ProblemResults.RequestTooLarge();
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
