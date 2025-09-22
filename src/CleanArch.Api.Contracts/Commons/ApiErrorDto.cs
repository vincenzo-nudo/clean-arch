namespace CleanArch.Api.Contracts.Commons;
public class ApiErrorDto
{
    public required string ErrorCode { get; set; }
    public int StatusCode { get; set; }
    public required string Message { get; set; }
}