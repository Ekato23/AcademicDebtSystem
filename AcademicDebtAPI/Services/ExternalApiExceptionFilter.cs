using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AcademicDebtAPI.Services;

public sealed class ExternalApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = context.Exception switch
        {
            JsonException => 502,
            HttpRequestException => 503,
            OperationCanceledException when !context.HttpContext.RequestAborted.IsCancellationRequested => 503,
            _ => 0
        };
        if (status == 0) return;
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status,
            Title = status == 502 ? "Некорректный ответ внешнего API" : "Внешний API недоступен",
            Detail = "Проверьте адрес сервиса, его доступность и локальные настройки подключения."
        }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
